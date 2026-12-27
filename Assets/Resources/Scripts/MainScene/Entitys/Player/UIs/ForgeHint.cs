using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI-03. Coordinates follow the top-left origin in Planes/Concepts/Tooltips/Forge.
// All pieces are separate sprites. The TMP labels determine the final size of the frame.
internal sealed class ForgeHint : MonoBehaviour
{
    internal static readonly Color Ink = new Color32(255, 248, 233, 255);
    internal static readonly Color Gold = new Color32(255, 207, 86, 255);
    internal static readonly Color Bonus = new Color32(121, 248, 207, 255);
    internal static readonly Color Muted = new Color32(237, 220, 201, 255);
    private static readonly Dictionary<string, Sprite> Sprites = new();
    private static ForgeHint _open;

    private RectTransform _source;
    private RectTransform _root;
    private RectTransform _sheet;
    private RectTransform _frame;
    private RectTransform _pointer;
    private Image _focus;
    private bool _damage;
    private TMP_Text _gems;

    internal static Sprite Art(string key)
    {
        if (!Sprites.TryGetValue(key, out var sprite) || !sprite)
        {
            foreach (var piece in Resources.LoadAll<Sprite>("Saga/ForgeTips"))
            {
                Sprites[piece.name] = piece;
            }
        }
        return Sprites[key];
    }

    internal static ForgeHint Open(Transform source, string id)
    {
        if (_open) _open.Hide();
        var root = (RectTransform)source.GetComponentInParent<Canvas>().rootCanvas.transform;
        var sheet = SagaMenu.Create(root, id);
        sheet.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        var window = sheet.gameObject.AddComponent<ForgeHint>();
        window._source = (RectTransform)source;
        window._root = root;
        window._sheet = sheet;
        window._frame = SagaMenu.Place(SagaMenu.Create(sheet, "Frame"));
        _open = window;
        return window;
    }

    internal void Hide()
    {
        if (_focus)
        {
            _focus.gameObject.SetActive(false);
            Destroy(_focus.gameObject);
        }
        if (_open == this) _open = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // LateUpdate keeps the pointer aligned when the HUD or available screen area changes.
    private void LateUpdate()
    {
        if (!_source || !_source.gameObject.activeInHierarchy)
        {
            Hide();
            return;
        }
        Position();
    }

    private void Position()
    {
        Rect bounds = _root.rect;
        Vector2 centre = _root.InverseTransformPoint(_source.position);
        float y = bounds.yMax - centre.y;
        float w = _sheet.rect.width;
        float h = _sheet.rect.height;
        float x = _gems ? 343 : 352;
        Rect safe = Screen.safeArea;
        float top = bounds.height * (1 - safe.yMax / Screen.height);
        float bottom = bounds.height * (1 - safe.yMin / Screen.height);
        float right = bounds.width * safe.xMax / Screen.width;
        if (_gems)
        {
            // Share the wallet's bottom anchor, even if the camera changes resolution mid-frame.
            float center = Mathf.Clamp(centre.y - bounds.yMin, bounds.height - bottom + 62, bounds.height - top - 62);
            _sheet.anchoredPosition = new Vector2(x, center);
            return;
        }
        float min = Mathf.Max(top + 10, h <= 564 ? 124 : 148);
        float max = Mathf.Min(bottom - 170, h <= 564 ? 688 : 910);
        float scale = Mathf.Min(1, (right - x - 12) / w, (max - min) / h);
        scale = Mathf.Max(.1f, scale);
        _sheet.localScale = new Vector3(scale, scale, 1);
        float start = Mathf.Clamp(y - (_damage ? 112 : h / 2) * scale, min, max - h * scale);
        _sheet.anchoredPosition = new Vector2(x, -start);
        float inset = Mathf.Min(54, h / 2);
        _pointer.anchoredPosition = new Vector2(-4, -Mathf.Clamp((y - start) / scale, inset, h - inset));
    }

    private void Size(float width, float height)
    {
        _sheet.anchorMin = _sheet.anchorMax = _sheet.pivot = Vector2.up;
        _sheet.sizeDelta = new Vector2(width, height);
    }

    private static Image Piece(Transform parent, string key, float x, float y, float width, float height)
    {
        var image = SagaHud.Image(parent, key, Art(key));
        SagaHud.Place(image.transform, 0, 1, width, height, x + width / 2, -y - height / 2);
        return image;
    }

    internal Image Piece(string key, float x, float y, float width, float height) =>
        Piece(_sheet, key, x, y, width, height);

    internal static void Icon(Transform parent, Sprite sprite, string id, float cx, float cy, float side)
    {
        var icon = SagaHud.Image(parent, id, sprite);
        icon.preserveAspect = true;
        if (sprite.name.StartsWith("talents_") || sprite.name is "combat_axe" or "combat_blade" or "combat_helm"
            || sprite.texture.name == "Talents")
        {
            side /= .91f;
        }
        SagaHud.Place(icon.transform, 0, 1, side, side, cx, -cy);
    }

    internal TMP_Text Text(string id, string value, float size, Color ink,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var label = HubBanners.Text(_sheet, id, value, size, 0, 0, 1, 1, ink);
        label.enableAutoSizing = false;
        label.alignment = align;
        return label;
    }

    internal static void Put(TMP_Text label, float x, float cy, float width, float height)
    {
        SagaHud.Place(label.transform, 0, 1, width, height, x + width * .5f, -cy);
    }

    internal static float Width(TMP_Text label) => Mathf.Ceil(label.GetPreferredValues(
        label.text, Mathf.Infinity, Mathf.Infinity).x);

    internal static int Wrap(TMP_Text label, float width, int pitch)
    {
        label.textWrappingMode = TextWrappingModes.Normal;
        var face = label.font.faceInfo;
        label.lineSpacing = 100 * (pitch / label.fontSize - face.lineHeight * face.scale / face.pointSize);
        label.rectTransform.sizeDelta = new Vector2(width, 1200);
        label.ForceMeshUpdate();
        return Mathf.Max(label.textInfo.lineCount, 1);
    }

    private void Corners(string key, float height, float w, float h)
    {
        for (int row = 0; row <= 1; row++)
        {
            for (int col = 0; col <= 1; col++)
            {
                var corner = SagaHud.Image(_frame, key, Art(key));
                SagaHud.Place(corner.transform, col, 1, w, h, (1 - 2 * col) * w / 2, -row * (height - h) - h / 2);
                corner.transform.localScale = new Vector3(1 - 2 * col, 1 - 2 * row, 1);
            }
        }
    }

    internal void Frame(float w, float h, string title, Sprite icon, bool damage = false)
    {
        _damage = damage;
        Size(w, h);
        Piece(_frame, "frame_shadow", -4, 2, w + 8, h + 8);
        Piece(_frame, "frame_rim", -4, -4, w + 8, h + 8);
        Piece(_frame, "frame_body", -4, -4, w + 8, h + 8);
        Piece(_frame, "frame_keyline", -4, -4, w + 8, h + 8);
        var head = Piece(_frame, "frame_head", 13, 13, w - 26, 80);
        head.gameObject.AddComponent<Mask>();
        Piece(head.transform, "frame_hatch", 0, 0, w - 26, 80).type = Image.Type.Tiled;
        Piece(_frame, "frame_rule", 20, 88, w - 40, 8);
        Corners("frame_corner", h, 60, 54);
        Piece(_frame, "frame_socket", 21, 10, 76, 82);
        Icon(_frame, icon, "Symbol", 59, 51, 53.9f);
        Piece(_frame, "frame_star", 28, 13.8f, 12, 14.4f);
        Piece(_frame, "frame_knot", w - 74, 40, 40, 24);
        _pointer = Piece(_frame, "frame_pointer", -24, 0, 40, 50).rectTransform;
        var nameLabel = Text(damage ? "Action" : "Name", title, 37, new Color32(255, 255, 240, 255));
        nameLabel.fontSizeMin = 14;
        nameLabel.enableAutoSizing = true;
        Put(nameLabel, 110, 52, w - 197, 64);
        Position();

        if (damage)
        {
            // DamageValue moves two units when its value becomes two digits. The gold field stays fixed.
            _focus = SagaHud.Image(_source, "DamageFocus", Art("focus_damage"));
            SagaHud.Place(_focus.transform, .5f, .5f, 122, 94, 265 - (_root.InverseTransformPoint(_source.position).x - _root.rect.xMin));
            Piece(_focus.transform, "frame_star", 86, -6.6f, 16, 19.2f);
        }
    }

    internal void Talent(TalentLesson lesson)
    {
        float w = 564;
        var effect = string.IsNullOrEmpty(lesson.Effect) ? null : Text("Effect", lesson.Effect, 32, Gold);
        var details = Text("Details", lesson.Card.Description, 29, Ink);
        var state = lesson.Usage;
        bool disabled = state is TalentLesson.State.Stored or TalentLesson.State.Spent;
        var status = Text("Status", lesson.Status, 25, disabled ? Muted : Bonus, TextAlignmentOptions.Midline);
        float effectHeight, detailHeight, statusHeight, height;
        while (true)
        {
            effectHeight = effect ? Wrap(effect, w - 78, 45) * 45 : 0;
            detailHeight = Wrap(details, w - 78, 37) * 37;
            statusHeight = 24 + 30 * Wrap(status, w - 134, 30);
            height = 115 + effectHeight + detailHeight + 16 + statusHeight + 26;
            if (height <= 760 || w >= 760) break;
            w = Mathf.Min(w + 64, 760);
        }
        Frame(w, height, lesson.Card.Name, lesson.Card.Icon());
        float y = 115;
        if (effect)
        {
            Put(effect, 39, y + effectHeight / 2 - 7, w - 78, effectHeight);
            y += effectHeight;
        }
        Put(details, 39, y + detailHeight / 2 - 2, w - 78, detailHeight);
        y += detailHeight + 16;
        Piece(_frame, disabled ? "status_off" : "status_on", 27, y - 1, w - 54, statusHeight + 2);
        string mark = state switch
        {
            TalentLesson.State.Limited => "status_count",
            TalentLesson.State.Periodic => "status_cycle",
            _ => disabled ? "status_spent" : "status_ready"
        };
        float cx = (w - Mathf.Min(w - 134, status.renderedWidth)) / 2;
        Piece(mark, cx - 32, y + statusHeight / 2 - 14, 28, 28);
        Put(status, 86, y + statusHeight / 2 - 1, w - 134, statusHeight);

        float side = _source.rect.width;
        _focus = SagaHud.Image(_source, "TalentFocus", Art("focus_talent"));
        SagaHud.Place(_focus.transform, .5f, .5f, side, side);
        Piece(_focus.transform, "frame_star", side * .08f, side * .06f, side * .22f, side * .27f);
    }

    internal void Wallet(int value)
    {
        _gems = Text("Label", "", 41, new Color32(133, 234, 255, 255), TextAlignmentOptions.Midline);
        _sheet.anchorMin = _sheet.anchorMax = Vector2.zero;
        _sheet.pivot = new Vector2(0, .5f);
        UpdateWallet(value);
        foreach (var key in new[] { "wallet_shadow", "wallet_rim", "wallet_body", "wallet_keyline" })
        {
            SagaMenu.Place(SagaHud.Image(_frame, key, Art(key)).rectTransform);
        }
        Corners("wallet_corner", 84, 40, 34);
        _pointer = Piece(_frame, "frame_pointer", -24, 19, 40, 50).rectTransform;
        Piece("wallet_socket", 20, 7, 66, 70);
        Piece("wallet_gem", 32, 17.5f, 42, 49).name = "Gem";
        Piece("frame_star", 29, 13, 12, 14.4f);
        Piece("wallet_divider", 91, 15, 14, 54);
        Position();
    }

    internal void UpdateWallet(int value)
    {
        _gems.text = value.ToString();
        _gems.fontSize = 41;
        _gems.fontSize = Mathf.Clamp(Mathf.Floor(41 * 96 / Width(_gems)), 33, 41);
        float extra = Mathf.Max(0, Width(_gems) - 96);
        _sheet.sizeDelta = new Vector2(233 + extra, 88);
        Put(_gems, 113, 43, 96 + extra, 58);
    }
}
