// Copied from BELLATRIX-Agent src/Bellatrix.Execution/Snapshots/Lines/SnapshotLinesFormatter.cs at bd3bc35b2b27754171540447bbfebf44808d15b4. Do not edit here; change the Agent copy and re-copy.
using System.Text;
using System.Text.RegularExpressions;

namespace Bellatrix.LLM.Snapshots.Lines;

/// <summary>Options for <see cref="SnapshotLinesFormatter.Format"/>.</summary>
public sealed class SnapshotLinesOptions
{
    /// <summary>
    /// When true, an interactive element that would otherwise be dropped because its only identity is a generated
    /// class gets one <c>~class=&lt;token&gt;</c> instead. Default false.
    /// </summary>
    public bool IncludeBrittle { get; init; }

    /// <summary>Emit at most this many lines (the result is then <see cref="SnapshotLinesResult.Truncated"/>); null for no cap.</summary>
    public int? MaxLines { get; init; }
}

/// <summary>The formatted snapshot plus the size guard numbers.</summary>
public sealed class SnapshotLinesResult
{
    /// <summary>The emitted lines (at most <see cref="SnapshotLinesOptions.MaxLines"/>).</summary>
    public IReadOnlyList<string> Lines { get; init; } = Array.Empty<string>();

    /// <summary>The emitted lines joined with LF, without a trailing newline.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>How many lines the page produced before any cap.</summary>
    public int TotalLines { get; init; }

    /// <summary>Approximate tokens of <see cref="Text"/>: characters / 4, rounded up.</summary>
    public int ApproxTokens { get; init; }

    /// <summary>True when <see cref="SnapshotLinesOptions.MaxLines"/> cut lines off.</summary>
    public bool Truncated { get; init; }

    /// <summary>One entry per line the page produced, in the same order, never capped by <see cref="SnapshotLinesOptions.MaxLines"/>.</summary>
    public IReadOnlyList<SnapshotLinesEntry> Entries { get; init; } = Array.Empty<SnapshotLinesEntry>();
}

/// <summary>What one printed line shows, structured, so a query can match the printed fields instead of re-parsing text.</summary>
public sealed class SnapshotLinesEntry
{
    /// <summary>The line's ordinal: <c>n&lt;Ref&gt;</c>, starting at 1.</summary>
    public int Ref { get; init; }

    /// <summary>Index of the element's record in the list given to <see cref="SnapshotLinesFormatter.Format"/>.</summary>
    public int RecordIndex { get; init; }

    /// <summary>The printed line, including the <c>n&lt;Ref&gt;</c> prefix.</summary>
    public string Line { get; init; } = string.Empty;

    /// <summary>Tag name.</summary>
    public string Tag { get; init; } = string.Empty;

    /// <summary>Enclosing shadow hosts as printed in <c>[S:...]</c>, outermost first: <c>tag#id</c> for a host with a non-generated id, else <c>tag</c>.</summary>
    public IReadOnlyList<string> HostChain { get; init; } = Array.Empty<string>();

    /// <summary>The printed keys in order (unquoted values); <c>class</c> holds only the printed (non-generated) tokens.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Keys { get; init; } = Array.Empty<KeyValuePair<string, string>>();

    /// <summary>The element's text, collapsed but not cut; empty when the line prints none.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>True for an interactive element (see <see cref="RawElementRecord.IsInteractive"/>).</summary>
    public bool IsInteractive { get; init; }

    /// <summary>The printed value of a key, or null.</summary>
    public string? Key(string name) => Keys.FirstOrDefault(k => k.Key == name).Value;
}

/// <summary>
/// The formatting half of "lines v1" (docs/snapshot-lines-v1.md): raw element records in document order in, one line
/// per element out. Pure C# with no browser and no Selenium types, so it can be copied unchanged into another layer.
/// </summary>
public static class SnapshotLinesFormatter
{
    /// <summary>Text is cut after this many characters (then <c>...</c>).</summary>
    public const int MaxTextLength = 80;

    /// <summary>An <c>href</c> is cut after this many characters (then <c>...</c>).</summary>
    public const int MaxHrefLength = 60;

    /// <summary>At most this many non-generated class tokens are printed.</summary>
    public const int MaxClassTokens = 3;

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // Key order of the format. id and class are special-cased (generated-token rules); type is input/button only.
    private static readonly string[] PlainKeys =
        { "data-testid", "data-test", "data-qa", "aria-label", "role", "name", "placeholder" };

    /// <summary>Formats the records (document order) into lines.</summary>
    public static SnapshotLinesResult Format(IReadOnlyList<RawElementRecord> records, SnapshotLinesOptions? options = null)
    {
        options ??= new SnapshotLinesOptions();
        if (options.MaxLines is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxLines must be positive.");
        }

        var lines = new List<string>();
        var entries = new List<SnapshotLinesEntry>();
        for (var i = 0; i < records.Count; i++)
        {
            var record = records[i];
            if (!record.Visible)
            {
                continue;
            }

            var keys = BuildKeys(record);
            var (text, fullText) = BuildText(record);

            if (keys.Count == 0)
            {
                if (text.Length == 0)
                {
                    // Nothing identifies it. A control whose only handle is a generated class is shown on request.
                    var brittle = options.IncludeBrittle && record.IsInteractive ? FirstGeneratedClass(record) : null;
                    if (brittle is null)
                    {
                        continue;
                    }

                    keys.Add(("~class", brittle));
                }
                else if (!record.IsInteractive && IsCoveredByInteractiveAncestor(records, i, fullText))
                {
                    continue; // its text is already on the control that contains it
                }
            }

            var line = BuildLine(lines.Count + 1, record, keys, text);
            lines.Add(line);
            entries.Add(new SnapshotLinesEntry
            {
                Ref = lines.Count,
                RecordIndex = i,
                Line = line,
                Tag = record.Tag,
                HostChain = PrintedHostChain(record),
                Keys = keys.Select(k => new KeyValuePair<string, string>(k.Key, k.Value)).ToArray(),
                Text = fullText,
                IsInteractive = record.IsInteractive,
            });
        }

        var emitted = options.MaxLines is { } cap && lines.Count > cap ? lines.GetRange(0, cap) : lines;
        var textOut = string.Join("\n", emitted);
        return new SnapshotLinesResult
        {
            Lines = emitted,
            Text = textOut,
            TotalLines = lines.Count,
            ApproxTokens = (textOut.Length + 3) / 4,
            Truncated = emitted.Count < lines.Count,
            Entries = entries,
        };
    }

    private static List<(string Key, string Value)> BuildKeys(RawElementRecord record)
    {
        var keys = new List<(string, string)>();

        var id = Normalize(record.Attr("id"));
        if (id.Length > 0 && !VolatilityRules.IsGeneratedId(id))
        {
            keys.Add(("id", id));
        }

        foreach (var key in PlainKeys)
        {
            var value = Normalize(record.Attr(key));
            if (value.Length > 0)
            {
                keys.Add((key, value));
            }
        }

        if (record.Tag is "input" or "button")
        {
            var type = Normalize(record.Attr("type"));
            if (type.Length > 0)
            {
                keys.Add(("type", type));
            }
        }

        var href = Normalize(record.Attr("href"));
        if (href.Length > 0)
        {
            keys.Add(("href", Cut(href, MaxHrefLength)));
        }

        var forId = Normalize(record.Attr("for"));
        if (forId.Length > 0 && !VolatilityRules.IsGeneratedId(forId))
        {
            keys.Add(("for", forId));
        }

        var classes = ClassTokens(record).Where(t => !VolatilityRules.IsGeneratedClass(t)).Take(MaxClassTokens).ToList();
        if (classes.Count > 0)
        {
            keys.Add(("class", string.Join(' ', classes)));
        }

        return keys;
    }

    // text: what is printed (cut); fullText: the whole collapsed text, used to match descendants.
    private static (string Text, string FullText) BuildText(RawElementRecord record)
    {
        // A textarea's text is its content (state) and a select's is its option list (the options are lines of their own).
        if (record.Tag is "textarea" or "select")
        {
            return (string.Empty, string.Empty);
        }

        var own = Normalize(record.OwnText);
        var full = own.Length > 0 ? own : record.IsInteractive ? Normalize(record.TextContent) : string.Empty;
        return (Cut(full, MaxTextLength), full);
    }

    // A keyless, non-interactive element whose text sits inside an interactive element that already carries it
    // (button > span > span "Buy") adds nothing; the control's own line shows the text.
    private static bool IsCoveredByInteractiveAncestor(IReadOnlyList<RawElementRecord> records, int index, string text)
    {
        var parent = records[index].Parent;
        while (parent >= 0 && parent < index)
        {
            var ancestor = records[parent];
            if (ancestor.IsInteractive && Normalize(ancestor.TextContent).Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            index = parent;
            parent = ancestor.Parent;
        }

        return false;
    }

    /// <summary>
    /// A host is printed as <c>tag#id</c> when its id is stable (not generated, and free of characters that would make
    /// the chain ambiguous), else as <c>tag</c>.
    /// </summary>
    public static string[] PrintedHostChain(RawElementRecord record)
    {
        var printed = new string[record.HostChain.Count];
        for (var i = 0; i < printed.Length; i++)
        {
            var id = record.HostId(i);
            printed[i] = id is not null && IsPrintableHostId(id) ? record.HostChain[i] + "#" + id : record.HostChain[i];
        }

        return printed;
    }

    private static bool IsPrintableHostId(string id)
        => !VolatilityRules.IsGeneratedId(id) && id.IndexOfAny(new[] { ' ', '\t', '\r', '\n', '>', '#', ']', '[' }) < 0;

    private static string? FirstGeneratedClass(RawElementRecord record)
        => ClassTokens(record).FirstOrDefault(VolatilityRules.IsGeneratedClass);

    private static IEnumerable<string> ClassTokens(RawElementRecord record)
        => Normalize(record.Attr("class")).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal);

    private static string BuildLine(int ordinal, RawElementRecord record, List<(string Key, string Value)> keys, string text)
    {
        var line = new StringBuilder();
        line.Append('n').Append(ordinal);
        if (record.HostChain.Count > 0)
        {
            line.Append(" [S:").Append(string.Join('>', PrintedHostChain(record))).Append(']');
        }

        line.Append(' ').Append(record.Tag);
        foreach (var (key, value) in keys)
        {
            line.Append(' ').Append(key).Append('=').Append(Quote(value));
        }

        if (text.Length > 0)
        {
            line.Append(" {").Append(text).Append('}');
        }

        return line.ToString();
    }

    private static string Quote(string value)
        => value.IndexOfAny(new[] { ' ', '"', '\\' }) < 0
            ? value
            : "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static string Normalize(string? value)
        => string.IsNullOrEmpty(value) ? string.Empty : Whitespace.Replace(value, " ").Trim();

    private static string Cut(string value, int max)
    {
        if (value.Length <= max)
        {
            return value;
        }

        var end = char.IsHighSurrogate(value[max - 1]) ? max - 1 : max;
        return value[..end] + "...";
    }
}
