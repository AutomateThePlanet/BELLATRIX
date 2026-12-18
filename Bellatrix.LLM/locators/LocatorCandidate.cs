// <copyright file="LocatorCandidate.cs" company="Automate The Planet Ltd.">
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
using System.Text.Json.Serialization;

namespace Bellatrix.LLM.Locators;

/// <summary>Where a locator is looked up: a CSS selector or an XPath.</summary>
public static class LocatorKinds
{
    /// <summary>CSS selector (works in the document and inside shadow roots).</summary>
    public const string Css = "css";

    /// <summary>XPath (document level only; never inside a shadow root).</summary>
    public const string XPath = "xpath";
}

/// <summary>The outcome of the static checks on a candidate's text (no browser involved).</summary>
public sealed record CandidateStaticChecks(bool NonVolatile, bool NonPositional, bool NoState, bool FreeTextHasDigits);

/// <summary>One locator proposed for an element: a CSS selector or an XPath, optionally inside shadow roots.</summary>
public sealed class LocatorCandidate
{
    private static readonly JsonSerializerOptions Json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary><c>css</c> or <c>xpath</c>.</summary>
    [JsonPropertyName("kind")] public string Kind { get; set; } = LocatorKinds.Css;

    /// <summary>The selector text, relative to the innermost shadow root for a shadow target.</summary>
    [JsonPropertyName("value")] public string Value { get; set; } = string.Empty;

    /// <summary>Selectors of the shadow hosts to go through, outermost first; empty outside shadow DOM. Only CSS works inside a shadow root.</summary>
    [JsonPropertyName("shadowPath")] public List<string> ShadowPath { get; set; } = new();

    /// <summary>True for an XPath candidate.</summary>
    [JsonIgnore] public bool IsXPath => string.Equals(Kind, LocatorKinds.XPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>The candidate as one string key, used to compare and de-duplicate.</summary>
    [JsonIgnore] public string Key => $"{Kind}|{Value}|{string.Join(">", ShadowPath)}";

    /// <inheritdoc />
    public override string ToString() => ShadowPath.Count == 0 ? $"{Kind} {Value}" : $"{Kind} {Value} (in {string.Join(" > ", ShadowPath)})";

    /// <summary>Serialises an ordered candidate list (what the cache stores).</summary>
    public static string ToJson(IReadOnlyList<LocatorCandidate> candidates) => JsonSerializer.Serialize(candidates, Json);

    /// <summary>Reads a list written by <see cref="ToJson"/>; an empty or invalid text gives an empty list.</summary>
    public static List<LocatorCandidate> FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<LocatorCandidate>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<LocatorCandidate>>(json, Json) ?? new List<LocatorCandidate>();
        }
        catch (JsonException)
        {
            return new List<LocatorCandidate>();
        }
    }
}
