// <copyright file="LocatorHealingTests.cs" company="Automate The Planet Ltd.">
// Copyright 2025 Automate The Planet Ltd.
// Licensed under the Apache License, Version 2.0 (the "License");
// You may not use this file except in compliance with the License.
// You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// </copyright>
// <author>Anton Angelov</author>
// <site>https://bellatrix.solutions/</site>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Bellatrix.LLM;
using Bellatrix.LLM.Cache;
using Bellatrix.LLM.Locators;
using Bellatrix.LLM.Snapshots.Lines;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
public class LocatorHealingTests
{
    private const string Location = "https://app.test/orders";
    private const string FailedLocator = "CSS = #save";

    private string _databaseFile;
    private ScriptedChatCompletion _chat;

    [TestInitialize]
    public void Setup()
    {
        _databaseFile = Path.Combine(Path.GetTempPath(), $"bellatrix-llm-cache-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<LocatorCacheDbContext>().UseSqlite($"Data Source={_databaseFile}").Options;
        LocatorCacheDb.Configure(() => new LocatorCacheDbContext(options), "LocatorHealingTests");
    }

    [TestCleanup]
    public void Cleanup()
    {
        SemanticKernelService.KernelFactory = null;
        SqliteConnection.ClearAllPools();
        try
        {
            File.Delete(_databaseFile);
        }
        catch (IOException)
        {
            // A leftover temp file is harmless.
        }
    }

    private void UseModel(Func<string, string> reply)
    {
        _chat = new ScriptedChatCompletion(reply);
        SemanticKernelService.KernelFactory = () =>
        {
            var builder = Kernel.CreateBuilder();
            builder.Services.AddSingleton<IChatCompletionService>(_chat);
            return builder.Build();
        };
    }

    private static RawElementRecord Element(string tag, string text, string testId = null) => new RawElementRecord
    {
        Tag = tag,
        Parent = 0,
        Visible = true,
        OwnText = text,
        TextContent = text,
        Attrs = testId == null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["data-testid"] = testId },
    };

    // The page as the collector would report it, formatted like the locator snapshot.
    private static LocatorSnapshotData Snapshot(params RawElementRecord[] elements)
    {
        var records = new[] { new RawElementRecord { Tag = "main", Parent = -1, Visible = true } }.Concat(elements).ToList();
        var result = SnapshotLinesFormatter.Format(records);
        return new LocatorSnapshotData { Text = result.Text, Records = records, Entries = result.Entries };
    }

    private static string RefOf(LocatorSnapshotData data, string text) => "n" + data.Entries.Single(e => e.Line.Contains(text, StringComparison.Ordinal)).Ref;

    private static void SaveOldElement(RawElementRecord old, params LocatorCandidate[] candidates)
        => LocatorSelfHealingService.SaveElement(FailedLocator, Location, LocatorSnapshotData.LineOf(old), JsonSerializer.Serialize(old), candidates.Length == 0 ? null : candidates);

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Heal_TriesTheSavedCandidatesFirst_AndAsksNoModelWhenOneStillWorks()
    {
        UseModel(prompt => throw new InvalidOperationException("no model call expected"));
        var old = Element("button", "Save order", "save-order");
        SaveOldElement(old, new LocatorCandidate { Kind = "css", Value = "[data-testid='save-order']" });
        var probe = new FakeProbe((hosts, kind, value) => value == "[data-testid='save-order']" ? new ProbeResult { Matches = 1, Only = old } : new ProbeResult());

        var healed = LocatorHealing.Heal(FailedLocator, Location, Snapshot(Element("button", "Save order", "save-order")), probe);

        Assert.AreEqual("[data-testid='save-order']", healed.Single().Value);
        Assert.AreEqual(0, _chat.Calls);
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Heal_SendsTheOldLineAndOnlyTheClosestLines_ValidatesTheAnswer_AndSavesItForNextTime()
    {
        var old = Element("button", "Save order", "save-order");
        SaveOldElement(old);
        var renamed = Element("button", "Save order", "save-order-v2");
        var current = Snapshot(
            Element("a", "Unrelated footer link"),
            renamed,
            Element("button", "Cancel", "cancel"),
            Element("p", "Copyright notice"));
        var renamedRef = RefOf(current, "Save order");
        UseModel(prompt => "{\"ref\":\"" + renamedRef + "\",\"candidates\":[{\"kind\":\"css\",\"value\":\"[data-testid='save-order-v2']\"}]}");
        var probe = new FakeProbe((hosts, kind, value) => value == "[data-testid='save-order-v2']" ? new ProbeResult { Matches = 1, Only = renamed } : new ProbeResult());

        var healed = LocatorHealing.Heal(FailedLocator, Location, current, probe);

        Assert.AreEqual("[data-testid='save-order-v2']", healed.Single().Value);
        Assert.AreEqual(1, _chat.Calls);
        var prompt = _chat.Prompts.Single();
        StringAssert.Contains(prompt, LocatorSnapshotData.LineOf(old), "the old element line is sent");
        StringAssert.Contains(prompt, "save-order-v2", "the matching line of the new page is sent");
        Assert.IsFalse(prompt.Contains("Unrelated footer link", StringComparison.Ordinal), "lines that do not look like the element are not sent");
        Assert.IsFalse(prompt.Contains("Copyright notice", StringComparison.Ordinal), "the whole snapshot is not sent");

        // The next break of the same element is healed from what was saved.
        var again = LocatorHealing.Heal(FailedLocator, Location, current, probe);
        Assert.AreEqual("[data-testid='save-order-v2']", again.Single().Value);
        Assert.AreEqual(1, _chat.Calls, "no second model call");
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void Heal_IgnoresAnAnswerThatPicksALineThatWasNotOffered()
    {
        var old = Element("button", "Save order", "save-order");
        SaveOldElement(old);
        var current = Snapshot(Element("button", "Save order", "save-order-v2"), Element("a", "Unrelated footer link"));
        var notOffered = RefOf(current, "Unrelated footer link");
        UseModel(prompt => "{\"ref\":\"" + notOffered + "\",\"candidates\":[{\"kind\":\"css\",\"value\":\"footer a\"}]}");
        var probe = new FakeProbe((hosts, kind, value) => new ProbeResult { Matches = 1, Only = current.Records[2] });

        var healed = LocatorHealing.Heal(FailedLocator, Location, current, probe);

        Assert.AreEqual(0, healed.Count);
        Assert.AreEqual(1, _chat.Calls);
    }
}
