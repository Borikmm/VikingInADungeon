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
    private static DataBook _translations;
    private static readonly List<string> Languages = new();
    public static string Language { get; private set; } = "ru";
    internal static bool IsSingular(int n) =>
        Language == "ru" ? n % 10 == 1 && n % 100 != 11 : n == 1;
    internal static bool IsFew(int n) =>
        Language == "ru" && n % 10 is >= 2 and <= 4 && n % 100 is not (>= 12 and <= 14);
    public int Count => _keys.Length;

#if UNITY_EDITOR
    public bool Matches(Dictionary<string, string> expected)
    {
        if (Count != expected.Count) return false;
        for (int i = 0; i < Count; i++)
        {
            if (!expected.TryGetValue(_keys[i], out string value) || _values[i] != value) return false;
        }
        return true;
    }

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
#if UNITY_WEBGL && !UNITY_EDITOR
        SetLanguage(VikingLanguage());
#else
        SetLanguage(PlayerPrefs.GetString("Viking.Language", "ru"));
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern string VikingLanguage();
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void VikingSwitchLanguage(string code);
#endif

    // Called before creating the first scene. A locale overlays only text keys, never stats.
    public static void SetLanguage(string code)
    {
        var next = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var book in Resources.LoadAll<DataBook>("Баланс"))
        {
            for (int i = 0; i < book.Count; i++)
            {
                next.Add(book._keys[i], book._values[i]);
            }
        }
        _translations = Resources.Load<DataBook>("Localization/Translations");
        Languages.Clear();
        if (_translations)
        {
            foreach (string key in _translations._keys)
            {
                if (key.EndsWith(":LocaleName", StringComparison.Ordinal))
                    Languages.Add(key.Substring(0, key.IndexOf(':')));
            }
        }
        Language = Languages.Contains(code) ? code : "ru";
        if (_translations && Language != "ru")
        {
            string prefix = Language + ":";
            for (int i = 0; i < _translations.Count; i++)
            {
                string key = _translations._keys[i];
                if (!key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string id = key.Substring(prefix.Length);
                if (next.ContainsKey(id)) next[id] = _translations._values[i];
            }
        }
        _data = next;
        GameTextStyle.Load(_data);
        Expedition.Reload();
    }

    internal static bool NextLanguage(out string code, out string name)
    {
        code = name = null;
        if (Languages.Count < 2) return false;
        code = Languages[(Languages.IndexOf(Language) + 1) % Languages.Count];
        name = _translations._values[Array.IndexOf(_translations._keys, code + ":LocaleName")];
        return true;
    }

    internal static void RestartIn(string code)
    {
        if (!Languages.Contains(code) || Language == code) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        VikingSwitchLanguage(code);
#else
        PlayerPrefs.SetString("Viking.Language", code);
        PlayerPrefs.Save();
        SetLanguage(code);
        // A regular transition preserves quest views with labels in the old language.
        BootStrap.ClearEventBus();
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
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
