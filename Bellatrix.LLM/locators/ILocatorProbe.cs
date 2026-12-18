// <copyright file="ILocatorProbe.cs" company="Automate The Planet Ltd.">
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
using Bellatrix.LLM.Snapshots.Lines;

namespace Bellatrix.LLM.Locators;

/// <summary>What one live lookup found.</summary>
public sealed class ProbeResult
{
    /// <summary>How many elements matched.</summary>
    public int Matches { get; init; }

    /// <summary>The collector's record of the matched element, when exactly one matched.</summary>
    public RawElementRecord? Only { get; init; }

    /// <summary>Why the lookup could not run (invalid selector, host not found, no open shadow root), or null.</summary>
    public string? Error { get; init; }
}

/// <summary>The browser side of the locator checks, kept behind an interface so the rules run without a browser in tests.</summary>
public interface ILocatorProbe
{
    /// <summary>
    /// Looks <paramref name="value"/> up inside the search context reached through <paramref name="hostPath"/> (empty = the
    /// document) and reports the match count and, for exactly one match, the collector's record of that element.
    /// </summary>
    ProbeResult Probe(IReadOnlyList<string> hostPath, string kind, string value);
}

/// <summary>
/// The in-page half of the probe, shared by the Selenium and the Playwright probe so both look a locator up the same way:
/// the host selectors are followed through open shadow roots (each must match once), the selector is looked up in the innermost
/// root (XPath only in the document), and the collector (single-element mode) describes a single match.
/// </summary>
public static class LocatorProbeScript
{
    private const string Template = """
function (args) {
    function fail(message) { return JSON.stringify({ error: String(message) }); }
    try {
        var root = document;
        for (var i = 0; i < args.hostPath.length; i++) {
            var hosts = root.querySelectorAll(args.hostPath[i]);
            if (hosts.length !== 1) return fail('The shadow host ' + args.hostPath[i] + ' matched ' + hosts.length + ' elements.');
            if (!hosts[0].shadowRoot) return fail('The shadow host ' + args.hostPath[i] + ' has no open shadow root.');
            root = hosts[0].shadowRoot;
        }
        var found = [];
        if (args.kind === 'xpath') {
            if (root !== document) return fail('XPath is not supported inside a shadow root.');
            var snapshot = document.evaluate(args.value, document, null, XPathResult.ORDERED_NODE_SNAPSHOT_TYPE, null);
            for (var k = 0; k < snapshot.snapshotLength; k++) {
                var node = snapshot.snapshotItem(k);
                if (node && node.nodeType === 1) found.push(node);
            }
        } else {
            found = Array.prototype.slice.call(root.querySelectorAll(args.value));
        }
        var record = null;
        if (found.length === 1) {
            record = (function () {
__COLLECTOR__
            }).apply(null, [found[0]]);
        }
        return JSON.stringify({ matches: found.length, record: record });
    } catch (e) {
        return fail(e && e.message ? e.message : e);
    }
}
""";

    /// <summary>A JavaScript function expression taking <c>{hostPath, kind, value}</c> and returning the JSON read by <see cref="Parse"/>.</summary>
    public static string Function { get; } = Template.Replace("__COLLECTOR__", SnapshotLinesCollector.Script);

    /// <summary>
    /// A JavaScript function expression that takes an element and returns the collector's JSON record of it (single-element mode);
    /// for engines that call a function with the element (Playwright's element evaluate).
    /// </summary>
    public static string ElementRecordFunction { get; } = "function (element) { return (function () {\n" + SnapshotLinesCollector.Script + "\n}).apply(null, [element]); }";

    /// <summary>The argument object of <see cref="Function"/>.</summary>
    public static Dictionary<string, object> Arguments(IReadOnlyList<string> hostPath, string kind, string value)
        => new() { ["hostPath"] = hostPath.ToArray(), ["kind"] = kind, ["value"] = value };

    /// <summary>Reads what <see cref="Function"/> returned.</summary>
    public static ProbeResult Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new ProbeResult { Error = "The page returned nothing." };
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.TryGetProperty("error", out var error))
            {
                return new ProbeResult { Error = error.GetString() };
            }

            var matches = root.TryGetProperty("matches", out var count) ? count.GetInt32() : 0;
            RawElementRecord? only = null;
            if (matches == 1 && root.TryGetProperty("record", out var record) && record.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(record.GetString()))
            {
                only = RawElementRecord.ParseOne(record.GetString()!);
            }

            return new ProbeResult { Matches = matches, Only = only };
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or InvalidOperationException)
        {
            return new ProbeResult { Error = ex.Message };
        }
    }
}
