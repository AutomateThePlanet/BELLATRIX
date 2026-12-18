// <copyright file="RankedCandidatesTests.cs" company="Automate The Planet Ltd.">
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
using System.Text.RegularExpressions;
using Bellatrix.LLM;
using Bellatrix.LLM.Cache;
using Bellatrix.LLM.Locators;
using Bellatrix.LLM.Snapshots.Lines;
using Bellatrix.Playwright.Components;
using Bellatrix.Playwright.LLM;
using Bellatrix.Playwright.LLM.Plugins;
using Bellatrix.Playwright.Locators;
using Bellatrix.Playwright.Services.Browser;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bellatrix.Playwright.Tests.Llm;

[TestClass]
[Browser(BrowserTypes.ChromeHeadless, Lifecycle.ReuseIfStarted)]
public class RankedCandidatesTests : MSTest.WebTest
{
    private const string Instruction = "the save button of the settings panel";

    private const string Page = @"<html><body>
<button class='action'>Save</button><button class='action'>Save</button>
<div id='orders'><button data-testid='save-order'>Save order</button></div>
<app-shell id='shell'></app-shell>
<script>
customElements.define('app-shell', class extends HTMLElement {
  constructor() { super(); this.attachShadow({ mode: 'open' }).innerHTML = ""<button aria-label='Settings save'>Settings save</button>""; }
});
</script></body></html>";

    private const string WrapTheButton = "() => { const b = document.querySelector(\"[data-testid='save-order']\"); const s = document.createElement('section'); b.replaceWith(s); s.appendChild(b); }";

    private string _databaseFile = null!;
    private ScriptedChat _chat = null!;

    public override void TestInit()
    {
        _databaseFile = Path.Combine(Path.GetTempPath(), $"bellatrix-llm-cache-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<LocatorCacheDbContext>().UseSqlite($"Data Source={_databaseFile}").Options;
        LocatorCacheDb.Configure(() => new LocatorCacheDbContext(options), "RankedCandidatesTests");

        // The model is a stub. For the prompt it answers with three candidates for the shadow button: one that matches two elements,
        // an XPath (not allowed in a shadow root) and a CSS selector below the shadow host. When a locator is broken, it answers with
        // the structural selector that broke (found nowhere any more) and the test id. The line reference is read from the prompt, like a model would.
        _chat = new ScriptedChat(prompt =>
        {
            if (prompt.Contains(Instruction))
            {
                var reference = Regex.Match(prompt, @"^(n\d+) .*Settings save", RegexOptions.Multiline).Groups[1].Value;
                return "{\"ref\":\"" + reference + "\",\"candidates\":["
                       + "{\"kind\":\"css\",\"value\":\"button.action\"},"
                       + "{\"kind\":\"xpath\",\"value\":\"//button[@aria-label='Settings save']\"},"
                       + "{\"kind\":\"css\",\"value\":\"button[aria-label='Settings save']\",\"shadowPath\":[\"app-shell\"]}]}";
            }

            var healed = Regex.Match(prompt, @"^(n\d+) .*Save order", RegexOptions.Multiline).Groups[1].Value;
            return "{\"ref\":\"" + healed + "\",\"candidates\":["
                   + "{\"kind\":\"css\",\"value\":\"#orders > button\"},"
                   + "{\"kind\":\"css\",\"value\":\"[data-testid='save-order']\"}]}";
        });
        SemanticKernelService.KernelFactory = () =>
        {
            var builder = Kernel.CreateBuilder();
            builder.Services.AddSingleton<IChatCompletionService>(_chat);
            var kernel = builder.Build();
            kernel.ImportPluginFromObject(new LocatorSkill(), nameof(LocatorSkill));
            return kernel;
        };

        base.TestInit();
        var page = ServicesCollection.Current.Resolve<WrappedBrowser>().CurrentPage;
        page.GoTo("data:text/html;charset=utf-8," + Uri.EscapeDataString(Page));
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
    public void ModelCandidatesAreValidatedAndCached_AndABrokenLocatorIsHealedFromThemWithoutTheModel()
    {
        var page = ServicesCollection.Current.Resolve<WrappedBrowser>().CurrentPage;

        // FindByPrompt: only the shadow candidate passes the live checks, it is cached and the second resolve needs no model call.
        var button = App.Components.CreateByPrompt<Button>(Instruction, tryResolveFromPages: false);

        Assert.AreEqual("Settings save", button.GetAttribute("aria-label"));
        Assert.AreEqual(1, _chat.Calls);
        var cached = LocatorCacheService.TryGetCandidates(page.Url, Instruction);
        Assert.AreEqual(1, cached.Count, "only the candidate that passed every check is cached");
        CollectionAssert.AreEqual(new[] { "app-shell" }, cached[0].ShadowPath.ToArray());
        Assert.AreEqual("Settings save", App.Components.CreateByPrompt<Button>(Instruction, tryResolveFromPages: false).GetAttribute("aria-label"));
        Assert.AreEqual(1, _chat.Calls);

        // Self-healing, the way the component does it: the working element is saved, the locator breaks (the page is restructured),
        // the model proposes candidates (the one that finds nothing is rejected), and the checked ones are saved with the element.
        var failed = new FindCssStrategy("#orders > button");
        var snapshots = App.Browser;
        var saved = failed.Resolve(page).First.Evaluate<string>(LocatorProbeScript.ElementRecordFunction);
        LocatorSelfHealingService.SaveElement(failed.ToString(), page.Url, LocatorSnapshotData.LineOf(RawElementRecord.ParseOne(saved)), saved);
        page.Evaluate(WrapTheButton);
        Assert.IsFalse(failed.Resolve(page).IsPresent, "the locator is broken");

        var healed = LocatorHealing.Heal(failed.ToString(), page.Url, snapshots.GetLocatorSnapshotData(), new PlaywrightLocatorProbe(page));

        Assert.AreEqual("[data-testid='save-order']", healed.Single().Value);
        Assert.AreEqual("Save order", FindShadowPathStrategy.From(healed[0]).Resolve(page).First.InnerText());
        Assert.AreEqual(2, _chat.Calls);

        // The page is restructured again: the saved candidates still find the element, so the model is not asked.
        page.Evaluate(WrapTheButton);
        Assert.IsFalse(failed.Resolve(page).IsPresent, "the locator is broken again");

        var healedAgain = LocatorHealing.Heal(failed.ToString(), page.Url, snapshots.GetLocatorSnapshotData(), new PlaywrightLocatorProbe(page));

        Assert.AreEqual("[data-testid='save-order']", healedAgain.Single().Value);
        Assert.AreEqual(2, _chat.Calls, "healed from the saved candidates");
    }

    // A chat completion service that answers from a function of the prompt and counts the calls; no model is called.
    private sealed class ScriptedChat : IChatCompletionService
    {
        private readonly Func<string, string> _reply;
        private int _calls;

        public ScriptedChat(Func<string, string> reply) => _reply = reply;

        public int Calls => _calls;

        public IReadOnlyDictionary<string, object?> Attributes { get; } = new Dictionary<string, object?>();

        public Task<IReadOnlyList<ChatMessageContent>> GetChatMessageContentsAsync(
            ChatHistory chatHistory, PromptExecutionSettings? executionSettings = null, Kernel? kernel = null, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _calls);
            var prompt = chatHistory[chatHistory.Count - 1].Content ?? string.Empty;
            return Task.FromResult<IReadOnlyList<ChatMessageContent>>(new List<ChatMessageContent> { new ChatMessageContent(AuthorRole.Assistant, _reply(prompt)) });
        }

        public IAsyncEnumerable<StreamingChatMessageContent> GetStreamingChatMessageContentsAsync(
            ChatHistory chatHistory, PromptExecutionSettings? executionSettings = null, Kernel? kernel = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
