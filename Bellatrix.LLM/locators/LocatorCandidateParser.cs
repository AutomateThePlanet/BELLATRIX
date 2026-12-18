// <copyright file="LocatorCandidateParser.cs" company="Automate The Planet Ltd.">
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

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bellatrix.LLM.Locators;

/// <summary>What the model answered: the snapshot line it picked (when it said so) and up to three ranked candidates.</summary>
public sealed class ParsedLocatorReply
{
    /// <summary>The line reference (<c>n12</c>) of the element the model picked, or null.</summary>
    public string? Ref { get; init; }

    /// <summary>At most <see cref="LocatorCandidateParser.MaxCandidates"/> candidates, best first.</summary>
    public IReadOnlyList<LocatorCandidate> Candidates { get; init; } = Array.Empty<LocatorCandidate>();
}

/// <summary>
/// Reads the model's answer: <c>{"ref":"n12","candidates":[{"kind":"css","value":"...","shadowPath":["host"]}]}</c>.
/// Tolerant of code fences, text around the JSON, a bare array, a single object and a missing <c>kind</c>. When the answer
/// is not JSON, a single line holding an XPath (<c>//...</c>, <c>xpath=...</c>) or <c>css=...</c> is one candidate without a ref.
/// </summary>
public static class LocatorCandidateParser
{
    /// <summary>The most candidates that are kept.</summary>
    public const int MaxCandidates = 3;

    private static readonly Regex Fence = new(@"```[A-Za-z]*", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex RefPattern = new(@"^\s*n?(\d+)\s*$", RegexOptions.CultureInvariant | RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Parses an answer; garbage or "Unknown" gives no candidates.</summary>
    public static ParsedLocatorReply Parse(string? reply)
    {
        if (string.IsNullOrWhiteSpace(reply))
        {
            return new ParsedLocatorReply();
        }

        var text = Fence.Replace(reply, string.Empty).Trim();
        if (text.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
        {
            return new ParsedLocatorReply();
        }

        if (!LooksLikePlainLocator(text))
        {
            var fromJson = ParseJson(text);
            if (fromJson != null)
            {
                return fromJson;
            }
        }

        var single = FromPlainLine(text);
        return single == null ? new ParsedLocatorReply() : new ParsedLocatorReply { Candidates = new[] { single } };
    }

    private static bool LooksLikePlainLocator(string text)
        => text.StartsWith('/') || text.StartsWith("(/") || text.StartsWith("xpath=", StringComparison.OrdinalIgnoreCase) || text.StartsWith("css=", StringComparison.OrdinalIgnoreCase);

    private static ParsedLocatorReply? ParseJson(string text)
    {
        foreach (var json in JsonCandidates(text))
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                var parsed = FromElement(document.RootElement);
                if (parsed != null)
                {
                    return parsed;
                }
            }
            catch (JsonException)
            {
                // try the next slice
            }
        }

        return null;
    }

    // The whole text, then the span from the first { or [ to the last matching } or ].
    private static IEnumerable<string> JsonCandidates(string text)
    {
        yield return text;
        var open = text.IndexOfAny(new[] { '{', '[' });
        if (open < 0)
        {
            yield break;
        }

        var close = text[open] == '{' ? text.LastIndexOf('}') : text.LastIndexOf(']');
        if (close > open)
        {
            yield return text.Substring(open, close - open + 1);
        }
    }

    private static ParsedLocatorReply? FromElement(JsonElement root)
    {
        string? reference = null;
        var items = new List<JsonElement>();
        var hasList = false;

        if (root.ValueKind == JsonValueKind.Object)
        {
            reference = NormalizeRef(Text(root, "ref"));
            if (TryGet(root, "candidates", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                hasList = true;
                items.AddRange(list.EnumerateArray());
            }
            else if (TryGet(root, "value", out _) || TryGet(root, "selector", out _))
            {
                items.Add(root);
            }
        }
        else if (root.ValueKind == JsonValueKind.Array)
        {
            items.AddRange(root.EnumerateArray());
        }

        var candidates = new List<LocatorCandidate>();
        foreach (var item in items)
        {
            var candidate = FromItem(item);
            if (candidate != null && candidates.All(c => c.Key != candidate.Key))
            {
                candidates.Add(candidate);
            }

            if (candidates.Count == MaxCandidates)
            {
                break;
            }
        }

        // JSON that is not an answer (for example the array in //li[1]) is not an answer: let the plain-line reading try.
        return candidates.Count > 0 || hasList ? new ParsedLocatorReply { Ref = reference, Candidates = candidates } : null;
    }

    private static LocatorCandidate? FromItem(JsonElement item)
    {
        if (item.ValueKind == JsonValueKind.String)
        {
            return Build(null, item.GetString(), null);
        }

        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var hosts = new List<string>();
        if (TryGet(item, "shadowPath", out var path) && path.ValueKind == JsonValueKind.Array)
        {
            hosts.AddRange(path.EnumerateArray().Where(p => p.ValueKind == JsonValueKind.String).Select(p => p.GetString() ?? string.Empty));
        }

        return Build(Text(item, "kind") ?? Text(item, "type"), Text(item, "value") ?? Text(item, "selector") ?? Text(item, "locator"), hosts);
    }

    private static LocatorCandidate? Build(string? kind, string? value, IEnumerable<string>? hosts)
    {
        value = value?.Trim().Trim('`').Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        var normalizedKind = kind?.Trim().ToLowerInvariant().Replace(" ", string.Empty);
        if (value.StartsWith("xpath=", StringComparison.OrdinalIgnoreCase))
        {
            value = value["xpath=".Length..].Trim();
            normalizedKind = LocatorKinds.XPath;
        }
        else if (value.StartsWith("css=", StringComparison.OrdinalIgnoreCase))
        {
            value = value["css=".Length..].Trim();
            normalizedKind = LocatorKinds.Css;
        }

        if (value.Length == 0)
        {
            return null;
        }

        // A CSS selector never starts with / or (/, so the shape decides when the kind is missing or wrong.
        var xpathShape = value.StartsWith('/') || value.StartsWith("(/");
        var resolvedKind = normalizedKind switch
        {
            "xpath" => LocatorKinds.XPath,
            "css" or "cssselector" => xpathShape ? LocatorKinds.XPath : LocatorKinds.Css,
            _ => xpathShape ? LocatorKinds.XPath : LocatorKinds.Css,
        };

        return new LocatorCandidate
        {
            Kind = resolvedKind,
            Value = value,
            ShadowPath = hosts?.Select(h => h.Trim()).Where(h => h.Length > 0).ToList() ?? new List<string>(),
        };
    }

    private static LocatorCandidate? FromPlainLine(string text)
    {
        var line = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        return line != null && LooksLikePlainLocator(line.Trim('`', '"', '\'')) ? Build(null, line.Trim('`', '"', '\''), null) : null;
    }

    private static string? NormalizeRef(string? reference)
    {
        var match = reference == null ? null : RefPattern.Match(reference);
        return match is { Success: true } ? "n" + match.Groups[1].Value : null;
    }

    private static bool TryGet(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? Text(JsonElement element, string name)
        => TryGet(element, name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
