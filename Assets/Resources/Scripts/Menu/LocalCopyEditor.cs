#if VIKING_COPY_EDITOR && UNITY_WEBGL && !UNITY_EDITOR
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Scripting;
using UnityEngine.UI;

// Temporary WebGL-only picker. The local browser page handles keyboard focus and the workbook.
internal sealed class LocalCopyEditor : MonoBehaviour
{
    [DllImport("__Internal")] private static extern string VikingCopyValues();
    [DllImport("__Internal")] private static extern bool VikingCopyBegin(string receiver);
    [DllImport("__Internal")] private static extern void VikingCopyPicked(string key, string text, float size, string color);

    private static Dictionary<string, string> _data;
    private static readonly ConditionalWeakTable<string, string> _replaced = new();
    private Graphic _target;
    private string _original;
    private bool _editing;
    private bool _capture;

    internal static void Load(Dictionary<string, string> data)
    {
        if (!DeveloperMode.Available) return;
        var source = VikingCopyValues();
        if (string.IsNullOrEmpty(source)) return;
        _data = data;
        foreach (var row in JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(source))
        {
            if (data.ContainsKey(row.Key)) UpdateRow(row.Key, row.Value);
        }
        DontDestroyOnLoad(new GameObject("LocalCopyEditor", typeof(LocalCopyEditor)));
    }

    private static void UpdateRow(string key, Dictionary<string, string> row)
    {
        if (_data[key] != row["text"]) _data[key] = row["text"];
        if (row["size"] == "0") _data.Remove("size." + key);
        else _data["size." + key] = row["size"];
        if (row["color"] == "авто") _data.Remove("color." + key);
        else _data["color." + key] = row["color"];
        GameTextStyle.Register(_data, key);
    }

    // Open lessons retain the original string. Follow only that exact reference,
    // leaving formatted strings and equal captions from other rows alone.
    internal static string Latest(string text) =>
        text != null && _replaced.TryGetValue(text, out string key) ? _data[key] : text;

    private void Update()
    {
        if (!DeveloperMode.Enabled || _editing || !Input.GetKeyDown(KeyCode.F)) return;
        var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (selected && (selected.GetComponentInParent<TMP_InputField>() || selected.GetComponentInParent<InputField>())) return;
        if (!VikingCopyBegin(gameObject.name)) return;
        _capture = WebGLInput.captureAllKeyboardInput;
        WebGLInput.captureAllKeyboardInput = false;
        _editing = true;
    }

    // Labels on buttons are normally not raycast targets. Test actual glyphs, then the label bounds.
    [Preserve]
    public void PickCopy(string point)
    {
        if (!_editing || !DeveloperMode.Enabled) return;
        var coordinates = JsonConvert.DeserializeObject<float[]>(point);
        var position = new Vector2(coordinates[0] * Screen.width, coordinates[1] * Screen.height);
        _target = null;
        _original = null;
        bool onGlyph = false;
        foreach (var graphic in FindObjectsByType<Graphic>(FindObjectsSortMode.None))
        {
            if (graphic is not TMP_Text && graphic is not Text) continue;
            var canvas = graphic.canvas;
            if (!canvas || !graphic.isActiveAndEnabled || graphic.depth < 0 ||
                graphic.canvasRenderer.cull || graphic.canvasRenderer.GetInheritedAlpha() < .05f ||
                graphic.GetComponentInParent<TMP_InputField>() || graphic.GetComponentInParent<InputField>()) continue;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform, position, camera)) continue;
            var text = graphic is TMP_Text label ? label.text : ((Text)graphic).text;
            if (string.IsNullOrWhiteSpace(text)) continue;
            bool glyph = graphic is TMP_Text tmp && TMP_TextUtilities.FindIntersectingCharacter(tmp, position, camera, true) >= 0;
            if (_target && (onGlyph && !glyph || glyph == onGlyph && _target.depth >= graphic.depth)) continue;
            _original = text;
            onGlyph = glyph;
            _target = graphic;
        }
        var key = GameTextStyle.Key(_original);
        var size = _target is TMP_Text picked ? picked.fontSize : _target is Text older ? older.fontSize : 0;
        var color = _target ? _target.color : Color.white;
        VikingCopyPicked(key ?? "", Latest(_original) ?? "", size, "#" + ColorUtility.ToHtmlStringRGB(color));
    }

    [Preserve]
    public void FinishCopy(string message)
    {
        if (!_editing) return;
        WebGLInput.captureAllKeyboardInput = _capture;
        _editing = false;
        if (DeveloperMode.Enabled && !string.IsNullOrEmpty(message))
        {
            var change = JsonConvert.DeserializeObject<Dictionary<string, string>>(message);
            var key = change["key"];
            if (_data.ContainsKey(key))
            {
                if (_data[key] != change["text"] && !string.IsNullOrEmpty(_data[key]))
                    _replaced.GetValue(_data[key], _ => key);
                UpdateRow(key, change);
                var display = change["display"];
                if (_original.Contains("<nobr>") && !display.Contains("<nobr>") && !display.Contains("<"))
                    display = TalentText.Emphasize(display);
                if (_target is TMP_Text label && label && label.text == _original)
                {
                    GameTextStyle.Attach(label);
                    // Assign a fresh reference even for a style-only edit. TMP otherwise
                    // skips parsing when the visible text compares equal.
                    label.text = "";
                    label.text = GameTextStyle.Derive(_data[key], display);
                    label.ForceMeshUpdate(false, true);
                }
                if (_target is Text legacy && legacy && legacy.text == _original) legacy.text = display;
            }
        }
        _target = null;
        _original = null;
    }
}
#endif
