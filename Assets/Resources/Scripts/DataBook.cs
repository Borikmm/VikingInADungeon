using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The original workbooks are imported by Unity. Only the editable keys and values ship in WebGL.
public sealed class DataBook : ScriptableObject
{
    [SerializeField] private string[] _keys;
    [SerializeField] private string[] _values;
    private static Dictionary<string, string> _data;
    public int Count => _keys.Length;

#if UNITY_EDITOR
    public void Fill(Dictionary<string, string> rows)
    {
        _keys = new string[rows.Count];
        _values = new string[rows.Count];
        int i = 0;
        foreach (var row in rows)
        {
            _keys[i] = row.Key;
            _values[i++] = row.Value;
        }
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Reload()
    {
        var next = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var book in Resources.LoadAll<DataBook>("Баланс"))
        {
            for (int i = 0; i < book.Count; i++)
            {
                next.Add(book._keys[i], book._values[i]);
            }
        }
        _data = next;
        GameTextStyle.Load(_data);
#if VIKING_COPY_EDITOR && UNITY_WEBGL && !UNITY_EDITOR
        LocalCopyEditor.Load(_data);
#endif
    }

    private static bool TryRead(string key, out string value)
    {
#if UNITY_EDITOR
        if (_data == null)
        {
            Reload();
        }
#endif
        value = null;
        return _data != null && _data.TryGetValue(key, out value);
    }

    public static int Int(string key, int fallback)
    {
        return TryRead(key, out string raw) && int.TryParse(raw, out int value) ? value : fallback;
    }

    public static string Text(string key, string fallback)
    {
        return TryRead(key, out string value) ? value : fallback;
    }

    public static string Format(string key, FormattableString original)
    {
        string format = Text(key, original.Format);
        try
        {
            return GameTextStyle.Derive(format, string.Format(CultureInfo.CurrentCulture, format, original.GetArguments()));
        }
        catch (FormatException)
        {
            return original.ToString();
        }
    }
}
