// Copied from BELLATRIX-Agent src/Bellatrix.Execution/Snapshots/Lines/RawElementRecord.cs at 541e93cae232a552837c0dfb289e3f4d50432738. Do not edit here; change the Agent copy and re-copy.
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bellatrix.LLM.Snapshots.Lines;

/// <summary>
/// One element exactly as the in-page collector (<c>snapshot-lines-collector.js</c>) reports it: raw attribute
/// values and raw text, no decisions. <see cref="SnapshotLinesFormatter"/> turns a list of these (in document
/// order) into lines. Plain data with no Selenium dependency, so the formatter can run on records from any source.
/// </summary>
public sealed class RawElementRecord
{
    private static readonly HashSet<string> InteractiveTags = new(StringComparer.Ordinal)
    {
        "button", "a", "input", "select", "textarea", "label", "option", "summary",
    };

    private static readonly HashSet<string> InteractiveRoles = new(StringComparer.Ordinal)
    {
        "button", "link", "tab", "menuitem", "checkbox", "radio", "option", "switch",
    };

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Lower-case tag name.</summary>
    [JsonPropertyName("tag")] public string Tag { get; set; } = string.Empty;

    /// <summary>Index (in the record list) of the record this one was reached from; -1 for the root.</summary>
    [JsonPropertyName("parent")] public int Parent { get; set; } = -1;

    /// <summary>Raw values of the collected attributes that are present and not empty, by attribute name.</summary>
    [JsonPropertyName("attrs")] public Dictionary<string, string> Attrs { get; set; } = new();

    /// <summary>The element's own text nodes, raw; null when blank.</summary>
    [JsonPropertyName("ownText")] public string? OwnText { get; set; }

    /// <summary>
    /// The element's <c>textContent</c> (DOM text, so CSS such as <c>text-transform</c> never changes it); only collected
    /// for interactive elements (null for the others).
    /// </summary>
    [JsonPropertyName("textContent")] public string? TextContent { get; set; }

    /// <summary>True when the element has a rendered, non-empty box (or <c>display: contents</c>).</summary>
    [JsonPropertyName("visible")] public bool Visible { get; set; }

    /// <summary>Tag names of the enclosing shadow hosts, outermost first; empty outside shadow DOM.</summary>
    [JsonPropertyName("hostChain")] public List<string> HostChain { get; set; } = new();

    /// <summary>
    /// True for button, a, input, select, textarea, label, option, summary, or an element whose role is button, link,
    /// tab, menuitem, checkbox, radio, option or switch. Mirrors the collector's own list.
    /// </summary>
    [JsonIgnore]
    public bool IsInteractive
        => InteractiveTags.Contains(Tag) || InteractiveRoles.Contains(FirstRole());

    /// <summary>The raw value of an attribute, or null when absent.</summary>
    public string? Attr(string name) => Attrs.TryGetValue(name, out var value) ? value : null;

    /// <summary>Parses the JSON array the collector returns.</summary>
    public static IReadOnlyList<RawElementRecord> ParseArray(string json)
        => JsonSerializer.Deserialize<List<RawElementRecord>>(string.IsNullOrWhiteSpace(json) ? "[]" : json, Json)
           ?? new List<RawElementRecord>();

    private string FirstRole()
    {
        var role = Attr("role");
        if (string.IsNullOrWhiteSpace(role))
        {
            return string.Empty;
        }

        var first = role.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
        return first.ToLowerInvariant();
    }
}
