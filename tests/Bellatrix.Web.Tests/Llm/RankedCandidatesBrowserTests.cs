// <copyright file="RankedCandidatesBrowserTests.cs" company="Automate The Planet Ltd.">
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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bellatrix.LLM;
using Bellatrix.LLM.Cache;
using Bellatrix.Web.LLM;
using Bellatrix.Web.LLM.Plugins;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;

namespace Bellatrix.Web.Tests.Llm;

[TestClass]
[Browser(BrowserType.EdgeHeadless, Lifecycle.ReuseIfStarted)]
[AllureSuite("LLM")]
public class RankedCandidatesBrowserTests : MSTest.WebTest
{
    private const string Instruction = "the save button of the settings panel";

    private const string Page = @"<html><body>
<button class='action'>Save</button><button class='action'>Save</button>
<app-shell id='shell'></app-shell>
<script>
customElements.define('app-shell', class extends HTMLElement {
  constructor() { super(); this.attachShadow({ mode: 'open' }).innerHTML = ""<button aria-label='Settings save'>Settings save</button>""; }
});
</script></body></html>";

    private string _databaseFile;
    private ScriptedChatCompletion _chat;

    public override void TestInit()
    {
        _databaseFile = Path.Combine(Path.GetTempPath(), $"bellatrix-llm-cache-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<LocatorCacheDbContext>().UseSqlite($"Data Source={_databaseFile}").Options;
        LocatorCacheDb.Configure(() => new LocatorCacheDbContext(options), "RankedCandidatesBrowserTests");

        // The model answers with three candidates for the shadow button: one that matches two elements, an XPath (not allowed in a
        // shadow root) and a CSS selector below the shadow host. The reference is read from the prompt, like a model would.
        _chat = new ScriptedChatCompletion(prompt =>
        {
            var reference = Regex.Match(prompt, @"^(n\d+) .*Settings save", RegexOptions.Multiline).Groups[1].Value;
            return "{\"ref\":\"" + reference + "\",\"candidates\":["
                   + "{\"kind\":\"css\",\"value\":\"button.action\"},"
                   + "{\"kind\":\"xpath\",\"value\":\"//button[@aria-label='Settings save']\"},"
                   + "{\"kind\":\"css\",\"value\":\"button[aria-label='Settings save']\",\"shadowPath\":[\"app-shell\"]}]}";
        });
        SemanticKernelService.KernelFactory = () =>
        {
            var builder = Kernel.CreateBuilder();
            builder.Services.AddSingleton<IChatCompletionService>(_chat);
            var kernel = builder.Build();
            kernel.ImportPluginFromObject(new LocatorSkill(), nameof(LocatorSkill));
            return kernel;
        };

        var driver = ServicesCollection.Current.Resolve<IWebDriver>();
        driver.Navigate().GoToUrl("data:text/html;charset=utf-8," + Uri.EscapeDataString(Page));
    }

    public override void TestCleanup()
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

        base.TestCleanup();
    }

    [TestMethod]
    [TestCategory(Categories.CI)]
    public void FindByPrompt_KeepsOnlyTheCandidateThatPassesTheLiveChecks_AndReusesItFromTheCache()
    {
        var driver = ServicesCollection.Current.Resolve<IWebDriver>();

        var by = new FindByPrompt(Instruction, tryResolveFromPages: false).Convert();
        var element = driver.FindElement(by);

        Assert.AreEqual("Settings save", element.GetAttribute("aria-label"));
        Assert.AreEqual(0, driver.FindElements(By.CssSelector("button[aria-label='Settings save']")).Count, "the button is inside the shadow root");
        Assert.AreEqual(1, _chat.Calls);
        var cached = LocatorCacheService.TryGetCandidates(driver.Url, Instruction);
        Assert.AreEqual(1, cached.Count, "only the candidate that passed every check is cached");
        CollectionAssert.AreEqual(new[] { "app-shell" }, cached[0].ShadowPath);

        // The second resolve is checked on the page against the cached candidate: no model call.
        var again = driver.FindElement(new FindByPrompt(Instruction, tryResolveFromPages: false).Convert());

        Assert.AreEqual("Settings save", again.GetAttribute("aria-label"));
        Assert.AreEqual(1, _chat.Calls);
    }
}
