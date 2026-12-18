// <copyright file="FindByPrompt.cs" company="Automate The Planet Ltd.">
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
// <note>This file is part of an academic research project exploring autonomous test agents using LLMs and Semantic Kernel.
// The architecture and agent logic are original contributions by Anton Angelov, forming the foundation for a PhD dissertation.
// Please cite or credit appropriately if reusing in academic or commercial work.</note>
using Bellatrix.LLM;
using Bellatrix.LLM.Locators;
using Bellatrix.LLM.Plugins;
using Bellatrix.LLM.Snapshots.Lines;
using Bellatrix.Playwright.LLM.Plugins;
using Bellatrix.Playwright.Services;
using Microsoft.SemanticKernel;
using System.Text.RegularExpressions;
using System.Threading;

namespace Bellatrix.Playwright.LLM;

public class FindByPrompt : FindStrategy
{
    private readonly bool _tryResolveFromPages;
    /// <summary>
    /// Initializes a new instance of the <see cref="FindByPrompt"/> class with the specified prompt value.
    /// </summary>
    /// <param name="value">The natural language prompt used to locate the element.</param>
    public FindByPrompt(string value, bool tryResolveFromPages = true) : base(value)
    {
        _tryResolveFromPages = tryResolveFromPages;
    }

    public override WebElement Resolve(BrowserPage searchContext)
    {
        var snapshotProvider = GetSnapshotProvider();
        var location = searchContext.Url;
        var resolved = TryResolveLocator(location, snapshotProvider);
        return resolved.Resolve(searchContext);
    }

    public override WebElement Resolve(WebElement searchContext)
    {
        var snapshotProvider = GetSnapshotProvider();
        var location = ServicesCollection.Current.Resolve<BrowserPage>().Url;
        var resolved = TryResolveLocator(location, snapshotProvider);
        return resolved.Resolve(searchContext);
    }

    // The provider registered by App is not set when App is created before the browser exists; the browser service is the provider then.
    private static IViewSnapshotProvider GetSnapshotProvider()
        => ServicesCollection.Current.Resolve<IViewSnapshotProvider>() ?? ServicesCollection.Current.Resolve<BrowserService>();

    private FindStrategy TryResolveLocator(string location, IViewSnapshotProvider snapshotProvider)
    {
        if (_tryResolveFromPages)
        {
            var ragLocator = TryResolveFromPageObjectMemory(Value);
            if (ragLocator != null && ragLocator.Resolve(WrappedBrowser.CurrentPage).IsPresent)
            {
                Logger.LogInformation("✅ Using RAG-located element '{0}' For '${1}'", ragLocator, Value);
                return ragLocator;
            }
        }

        // Step 2: Try local persistent cache
        Logger.LogInformation("⚠️ RAG-located element not present. Trying cached selectors...");
        // The saved candidates are checked on the live page again, no model is asked.
        var cached = LocatorCacheService.TryGetCandidates(WrappedBrowser.CurrentPage.Url, Value);
        if (cached.Count > 0)
        {
            var valid = LocatorCandidateValidator.Validate(cached, null, new PlaywrightLocatorProbe(WrappedBrowser.CurrentPage));
            if (valid.Accepted.Count > 0)
            {
                Logger.LogInformation("✅ Using cached selector {0}.", valid.Accepted[0].ToString());
                return FindShadowPathStrategy.From(valid.Accepted[0]);
            }
        }

        // Step 3: Fall back to AI + prompt regeneration
        Logger.LogInformation("⚠️ Cached selector failed or not found. Re-querying AI...");
        LocatorCacheService.Remove(WrappedBrowser.CurrentPage.Url, Value);

        return ResolveViaPromptFallback(location, snapshotProvider);
    }

    private static FindXpathStrategy TryResolveFromPageObjectMemory(string instruction)
    {
        var match = SemanticKernelService.Memory
            .SearchAsync(instruction, index: "PageObjects", limit: 1)
            .Result.Results.FirstOrDefault();

        if (match == null) return null;

        var pageSummary = match.Partitions.FirstOrDefault()?.Text ?? string.Empty;
        var mappedPrompt = SemanticKernelService.Kernel
            .InvokeAsync(nameof(LocatorMapperSkill), nameof(LocatorMapperSkill.MatchPromptToKnownLocator),
                new()
                {
                    ["pageSummary"] = pageSummary,
                    ["instruction"] = instruction
                }).Result.GetValue<string>();

        var locatorResult = SemanticKernelService.Kernel
            .InvokePromptAsync(mappedPrompt).Result.GetValue<string>();

        return ParsePromptLocatorToStrategy(locatorResult);
    }

    private static FindXpathStrategy ParsePromptLocatorToStrategy(string promptResult)
    {
        if (promptResult == "Unknown")
        {
            return null;
        }

        var parts = Regex.Match(promptResult, @"^\s*xpath\s*=\s*(//.+)$", RegexOptions.IgnoreCase);
        if (!parts.Success)
        {
            throw new ArgumentException($"❌ Invalid format. Expected: xpath=//... but received '{promptResult}'");
        }

        var xpath = parts.Groups[1].Value.Trim();

        return new FindXpathStrategy(xpath);
    }

    private FindStrategy ResolveViaPromptFallback(string location, IViewSnapshotProvider snapshotProvider, int maxAttempts = 3)
    {
        var failedSelectors = new List<string>();
        var probe = new PlaywrightLocatorProbe(WrappedBrowser.CurrentPage);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var snapshot = snapshotProvider.GetLocatorSnapshotData();
            var summaryJson = snapshot?.Text ?? snapshotProvider.GetLocatorSnapshot();
            var prompt = SemanticKernelService.Kernel
                .InvokeAsync(nameof(LocatorSkill), nameof(LocatorSkill.BuildLocatorPrompt),
                new()
                {
                    ["htmlSummary"] = summaryJson,
                    ["instruction"] = Value,
                    ["failedSelectors"] = failedSelectors
                }).Result.GetValue<string>();

            var result = SemanticKernelService.Kernel.InvokePromptAsync(prompt).Result;
            var parsed = LocatorCandidateParser.Parse(result?.GetValue<string>());

            if (parsed.Candidates.Count == 0)
            {
                Logger.LogInformation("[Attempt {0}] The model gave no locator.", attempt);
                continue;
            }

            // The line the model picked tells which element the candidates must find; without a line that is not checked.
            RawElementRecord target = null;
            if (parsed.Ref != null && snapshot != null)
            {
                target = snapshot.FindByRef(parsed.Ref);
                if (target == null)
                {
                    failedSelectors.Add($"reference {parsed.Ref} is not a line of the page elements");
                    Logger.LogInformation("[Attempt {0}] The reference {1} is not a line of the snapshot.", attempt, parsed.Ref);
                    continue;
                }
            }

            var validated = LocatorCandidateValidator.Validate(parsed.Candidates, target, probe);
            if (validated.Accepted.Count > 0)
            {
                LocatorCacheService.UpdateCandidates(location, Value, validated.Accepted);
                Logger.LogInformation("🧠 Caching {0} new selector(s) for '{1}', first: {2}", validated.Accepted.Count, Value, validated.Accepted[0].ToString());
                return FindShadowPathStrategy.From(validated.Accepted[0]);
            }

            failedSelectors.AddRange(validated.Rejected.Select(r => $"{r.Candidate} ({r.Reason})"));
            Logger.LogInformation("[Attempt {0}] No candidate passed the checks.", attempt);
            Thread.Sleep(300);
        }

        throw new ArgumentException($"❌ No valid locator found for: {Value}");
    }

    public override string ToString() => $"Prompt = {Value}";
}