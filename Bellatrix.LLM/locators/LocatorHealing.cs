// <copyright file="LocatorHealing.cs" company="Automate The Planet Ltd.">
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

using System.Text;
using System.Text.RegularExpressions;
using Bellatrix.LLM.Snapshots.Lines;
using Microsoft.SemanticKernel;

namespace Bellatrix.LLM.Locators;

/// <summary>
/// Heals a locator that no longer finds its element. The locators saved for the element come first and are checked on the live page
/// without the model; when none of them works, the model gets the old element line and only the few lines of the new snapshot that
/// look most like it (not two whole snapshots), and the answer is checked like any other candidate list. The candidates that work
/// are saved for the next time.
/// </summary>
public static class LocatorHealing
{
    /// <summary>The most lines of the new snapshot that are offered to the model.</summary>
    public const int MaxOfferedLines = 12;

    private static readonly Regex Words = new(@"[\p{L}\p{N}]{3,}", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly string[] IdentityAttributes = { "data-testid", "data-test", "data-qa", "aria-label", "name", "placeholder", "for", "href", "id" };

    /// <summary>Returns the candidates (best first) that find the element on the live page, or an empty list.</summary>
    /// <param name="failedLocator">The locator that failed (the key the element was saved under).</param>
    /// <param name="appLocation">The page the locator belongs to.</param>
    /// <param name="current">The current locator snapshot with its element records.</param>
    /// <param name="probe">The live page.</param>
    public static IReadOnlyList<LocatorCandidate> Heal(string failedLocator, string appLocation, LocatorSnapshotData current, ILocatorProbe probe)
    {
        var saved = LocatorSelfHealingService.TryGetRecord(failedLocator, appLocation);
        if (saved?.Element == null)
        {
            Logger.LogError("❌ No known element found for: {0}", failedLocator);
            return Array.Empty<LocatorCandidate>();
        }

        if (saved.Candidates.Count > 0)
        {
            var known = LocatorCandidateValidator.Validate(saved.Candidates, saved.Element, probe);
            if (known.Accepted.Count > 0)
            {
                Logger.LogInformation("🧠 Healed {0} from the saved locator candidates.", failedLocator);
                return known.Accepted;
            }
        }

        if (current.Entries.Count == 0)
        {
            return Array.Empty<LocatorCandidate>();
        }

        var offered = ClosestEntries(saved.Element, current);
        if (offered.Count == 0)
        {
            return Array.Empty<LocatorCandidate>();
        }

        var prompt = BuildPrompt(failedLocator, saved.ElementLine, offered);
        var reply = SemanticKernelService.Kernel.InvokePromptAsync(prompt).Result.GetValue<string>();
        var parsed = LocatorCandidateParser.Parse(reply);

        Logger.LogWarning("🧠 AI Healing Suggestion for {0}: {1} candidate(s)", failedLocator, parsed.Candidates.Count);

        // The chosen line has to be one of the lines that were offered; no line means the match cannot be compared (onTarget not checked).
        RawElementRecord? target = null;
        if (parsed.Ref != null)
        {
            var chosen = offered.FirstOrDefault(e => $"n{e.Ref}" == parsed.Ref);
            if (chosen == null)
            {
                Logger.LogWarning("⚠️ The model chose {0}, which was not one of the offered lines. The suggestion is ignored.", parsed.Ref);
                return Array.Empty<LocatorCandidate>();
            }

            target = current.FindByRef(parsed.Ref);
        }

        var result = LocatorCandidateValidator.Validate(parsed.Candidates, target, probe);
        if (result.Accepted.Count > 0)
        {
            // Remember what the element looks like now and how to find it, so the next break of the same element needs no model call.
            var element = target ?? FirstMatchRecord(result.Accepted, probe);
            if (element != null)
            {
                LocatorSelfHealingService.SaveElement(
                    failedLocator,
                    appLocation,
                    LocatorSnapshotData.LineOf(element),
                    System.Text.Json.JsonSerializer.Serialize(element),
                    result.Accepted);
            }
        }

        return result.Accepted;
    }

    /// <summary>The lines of the snapshot that look most like the saved element, in snapshot order.</summary>
    public static IReadOnlyList<SnapshotLinesEntry> ClosestEntries(RawElementRecord saved, LocatorSnapshotData current)
    {
        var savedWords = WordsOf(saved);
        var scored = new List<(SnapshotLinesEntry Entry, int Score)>();
        foreach (var entry in current.Entries)
        {
            if (entry.RecordIndex < 0 || entry.RecordIndex >= current.Records.Count)
            {
                continue;
            }

            var score = Score(saved, savedWords, current.Records[entry.RecordIndex]);
            if (score > 0)
            {
                scored.Add((entry, score));
            }
        }

        return scored
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Entry.Ref)
            .Take(MaxOfferedLines)
            .Select(s => s.Entry)
            .OrderBy(e => e.Ref)
            .ToList();
    }

    private static int Score(RawElementRecord saved, HashSet<string> savedWords, RawElementRecord other)
    {
        var score = 0;
        if (string.Equals(saved.Tag, other.Tag, StringComparison.OrdinalIgnoreCase))
        {
            score += 3;
        }

        foreach (var name in IdentityAttributes)
        {
            var value = saved.Attr(name);
            if (!string.IsNullOrEmpty(value) && string.Equals(value, other.Attr(name), StringComparison.Ordinal))
            {
                score += name == "id" ? 2 : 4;
            }
        }

        var role = saved.Attr("role");
        if (!string.IsNullOrEmpty(role) && role == other.Attr("role"))
        {
            score += 1;
        }

        score += Math.Min(WordsOf(other).Count(savedWords.Contains), 4);

        if (saved.HostChain.Count > 0 && saved.HostChain.SequenceEqual(other.HostChain))
        {
            score += 1;
        }

        return score;
    }

    private static HashSet<string> WordsOf(RawElementRecord record)
    {
        var text = $"{record.OwnText} {record.TextContent} {record.Attr("aria-label")} {record.Attr("placeholder")} {record.Attr("name")}";
        return Words.Matches(text.ToLowerInvariant()).Select(m => m.Value).ToHashSet();
    }

    // Only called when the model gave no ref: the element the first accepted candidate finds.
    private static RawElementRecord? FirstMatchRecord(IReadOnlyList<LocatorCandidate> accepted, ILocatorProbe probe)
    {
        var first = accepted[0];
        return probe.Probe(first.ShadowPath, first.Kind, first.Value).Only;
    }

    /// <summary>The prompt that asks for the new locators of one element: the old line and the closest lines of the new page.</summary>
    public static string BuildPrompt(string failedLocator, string oldElementLine, IReadOnlyList<SnapshotLinesEntry> offered)
    {
        var sb = new StringBuilder();
        sb.AppendLine("A locator no longer finds its element after the page changed. Find the same element in the lines below.");
        sb.AppendLine();
        sb.AppendLine("The failed locator:");
        sb.AppendLine(failedLocator);
        sb.AppendLine();
        sb.AppendLine("How the element looked before:");
        sb.AppendLine(oldElementLine);
        sb.AppendLine();
        sb.AppendLine("Lines of the page now (one element per line, each with a reference such as n12):");
        foreach (var entry in offered)
        {
            sb.AppendLine(entry.Line);
        }

        sb.AppendLine();
        sb.AppendLine("Reply with JSON only: {\"ref\":\"n12\",\"candidates\":[{\"kind\":\"css\",\"value\":\"...\",\"shadowPath\":[\"host\"]}]}.");
        sb.AppendLine("- ref is the reference of the line that is the same element. Reply {\"ref\":null,\"candidates\":[]} when none of the lines is it.");
        sb.AppendLine("- Give at most 3 candidates, best first. Prefer CSS on data-testid, data-test, data-qa, then role or aria-label, then other attributes; XPath last.");
        sb.AppendLine("- Each candidate must match exactly this one element on the page. Do not use positions (nth-child, [2], last()), state (checked, disabled, active, selected, value) or generated ids and classes.");
        sb.AppendLine("- For an element inside shadow DOM use CSS only and list the selectors of the shadow hosts, outermost first, in shadowPath; the value is relative to the innermost shadow root. Never use XPath inside a shadow root.");
        return sb.ToString();
    }
}
