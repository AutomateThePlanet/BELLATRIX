// <copyright file="LocatorSnapshotData.cs" company="Automate The Planet Ltd.">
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

using System.Text.RegularExpressions;
using Bellatrix.KeyVault;
using Bellatrix.LLM.Settings;
using Bellatrix.LLM.Snapshots.Lines;

namespace Bellatrix.LLM.Locators;

/// <summary>
/// The "lines v1" locator snapshot together with what it was built from, so a line reference (<c>n12</c>) the model
/// answers with can be turned back into the element record. <see cref="Text"/> is what the model sees.
/// </summary>
public sealed class LocatorSnapshotData
{
    private static readonly Regex RefPattern = new(@"^n?(\d+)$", RegexOptions.CultureInvariant | RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex LinePrefix = new(@"^n\d+\s+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>The text for the model: one line per element, truncated like the plain locator snapshot.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>All element records in document order; empty for a text-only snapshot.</summary>
    public IReadOnlyList<RawElementRecord> Records { get; init; } = Array.Empty<RawElementRecord>();

    /// <summary>One entry per line that is part of <see cref="Text"/>, in line order.</summary>
    public IReadOnlyList<SnapshotLinesEntry> Entries { get; init; } = Array.Empty<SnapshotLinesEntry>();

    /// <summary>A snapshot that only has text (no references can be resolved).</summary>
    public static LocatorSnapshotData FromText(string? text) => new() { Text = text ?? string.Empty };

    /// <summary>
    /// Formats the records the collector returned, with the same line cap as the plain locator snapshot (LocatorSnapshotMaxLines).
    /// Returns null when the page produced no records.
    /// </summary>
    public static LocatorSnapshotData? FromCollectorJson(string? collectorJson)
    {
        var records = RawElementRecord.ParseArray(collectorJson ?? string.Empty);
        if (records.Count == 0)
        {
            return null;
        }

        var maxLines = ConfigurationService.GetSection<LargeLanguageModelsSettings>()?.LocatorSnapshotMaxLines ?? 1500;
        var result = SnapshotLinesFormatter.Format(records, new SnapshotLinesOptions { MaxLines = maxLines > 0 ? maxLines : 1500 });
        return new LocatorSnapshotData
        {
            Text = result.Truncated ? $"{result.Text}\n... truncated: {result.Lines.Count} of {result.TotalLines} lines" : result.Text,
            Records = records,
            Entries = result.Entries.Take(result.Lines.Count).ToList(),
        };
    }

    /// <summary>The entry a reference such as <c>n12</c> points to, or null (also when the line was cut off).</summary>
    public SnapshotLinesEntry? EntryByRef(string? reference)
    {
        var match = reference == null ? null : RefPattern.Match(reference.Trim());
        if (match is not { Success: true } || !int.TryParse(match.Groups[1].Value, out var number))
        {
            return null;
        }

        return Entries.FirstOrDefault(e => e.Ref == number);
    }

    /// <summary>The record of the element a reference such as <c>n12</c> points to, or null.</summary>
    public RawElementRecord? FindByRef(string? reference)
    {
        var entry = EntryByRef(reference);
        return entry != null && entry.RecordIndex >= 0 && entry.RecordIndex < Records.Count ? Records[entry.RecordIndex] : null;
    }

    /// <summary>The line of one element as the model reads it, without the <c>n12</c> reference; the tag when the line prints nothing.</summary>
    public static string LineOf(RawElementRecord record)
    {
        var line = SnapshotLinesFormatter.Format(new[] { record }).Lines.FirstOrDefault();
        return string.IsNullOrWhiteSpace(line) ? record.Tag : LinePrefix.Replace(line, string.Empty);
    }
}
