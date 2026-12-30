using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TMPro;

// Keep markup out of the workbook values, saves, comparisons and format arguments.
// The same caption can occur under several keys with entirely different styles.
internal sealed class GameTextStyle : ITextPreprocessor
{
    private sealed class Source
    {
        internal string Key;
        internal string Prefix;
        internal string Suffix;
    }

    // Key by object identity. Releasing a generated label also releases its mapping.
    private static ConditionalWeakTable<string, Source> _sources;
    private readonly TMP_Text _label;

    private GameTextStyle(TMP_Text label) => _label = label;

    internal static void Attach(TMP_Text label)
    {
        if (_sources != null && label.textPreprocessor == null) label.textPreprocessor = new GameTextStyle(label);
    }

    internal static void Load(Dictionary<string, string> data)
    {
        _sources = null;
        foreach (var key in data.Keys)
        {
            if (key.StartsWith("size.", System.StringComparison.Ordinal)) Register(data, key.Substring(5));
            else if (key.StartsWith("color.", System.StringComparison.Ordinal)) Register(data, key.Substring(6));
        }
    }

    internal static void Register(Dictionary<string, string> data, string key)
    {
        if (!data.TryGetValue(key, out string text) || string.IsNullOrEmpty(text)) return;
        _sources ??= new ConditionalWeakTable<string, Source>();
        if (!_sources.TryGetValue(text, out var source))
        {
            source = new Source { Key = key };
            _sources.Add(text, source);
        }
        bool sized = data.TryGetValue("size." + key, out string size);
        bool tinted = data.TryGetValue("color." + key, out string color);
        source.Prefix = (sized ? "<size=" + size + ">" : "") + (tinted ? "<color=" + color + ">" : "");
        source.Suffix = (tinted ? "</color>" : "") + (sized ? "</size>" : "");
    }

    internal static string Key(string value) =>
        value != null && _sources != null && _sources.TryGetValue(value, out var source) ? source.Key : null;

    // Propagate the original key through numeric substitutions and decorative tags.
    internal static string Derive(string original, string display)
    {
        if (_sources != null && original != null && !string.IsNullOrEmpty(display) &&
            !ReferenceEquals(original, display) && _sources.TryGetValue(original, out var source) &&
            !_sources.TryGetValue(display, out _))
        {
            _sources.Add(display, source);
        }
        return display;
    }

    public string PreprocessText(string text)
    {
#if VIKING_COPY_EDITOR && UNITY_WEBGL && !UNITY_EDITOR
        text = LocalCopyEditor.Latest(text);
#endif
        if (!_label.richText || text == null || _sources == null ||
            !_sources.TryGetValue(text, out var source) || source.Prefix.Length == 0) return text;
        return source.Prefix + text + source.Suffix;
    }
}
