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

    internal enum Anchor
    {
        Sidebar, Status, Ground, ShieldRune, Marker, Choice, Backpack, Lock, Health
    }

    private Anchor _anchor;
    private Transform _source;
    private Camera _worldCamera;
    private RectTransform _root;
    private Vector2 _measured;
    private RectTransform _sheet;
    private RectTransform _frame;
    private RectTransform _pointer;
    private Image _focus;
    private bool _damage;
    private TMP_Text _gems;
    internal event System.Action Closed;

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

    internal static ForgeHint Open(Transform source, string id, Anchor anchor = Anchor.Sidebar)
    {
        if (_open) _open.Hide();
        var root = anchor is Anchor.Ground or Anchor.ShieldRune ? (RectTransform)GameObject.Find("Canvas").transform
            : (RectTransform)source.GetComponentInParent<Canvas>().rootCanvas.transform;
        var sheet = SagaMenu.Create(root, id);
        sheet.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        var window = sheet.gameObject.AddComponent<ForgeHint>();
        window._source = source;
        if (anchor is Anchor.Ground or Anchor.ShieldRune) window._worldCamera = Camera.main;
        window._anchor = anchor;
        window._root = root;
        window._sheet = sheet;
        window._frame = SagaMenu.Place(SagaMenu.Create(sheet, "Frame"));
        _open = window;
        return window;
    }

    internal void Hide()
    {
        if (!gameObject.activeSelf) return;
        if (_focus)
        {
            _focus.gameObject.SetActive(false);
            Destroy(_focus.gameObject);
        }
        if (_open == this) _open = null;
        Closed?.Invoke();
        Closed = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnEnable() => Canvas.willRenderCanvases += MatchCanvas;
    private void OnDisable() => Canvas.willRenderCanvases -= MatchCanvas;

    // As in SkillFX, the camera can change aspect and resize Canvas after LateUpdate.
    private void MatchCanvas()
    {
        if (_root && _pointer && _source && _root.rect.size != _measured) Position();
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
        _measured = bounds.size;
        Vector2 centre = _worldCamera
            ? bounds.min + Vector2.Scale(_worldCamera.WorldToViewportPoint(_source.position), bounds.size)
            : (Vector2)_root.InverseTransformPoint(_source.position);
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
        if (_anchor != Anchor.Sidebar)
        {
            PlaceDescription(centre.x - bounds.xMin, y, bounds.width * safe.xMin / Screen.width, right, top, bottom);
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

    private void PlaceDescription(float cx, float cy, float left, float right, float top, float bottom)
    {
        float w = _sheet.rect.width;
        float h = _sheet.rect.height;
        float lower = bottom - 172;
        float upper = top + 124;
        float start = left + 352;
        float end = right - 16;
        bool mirrored = false;
        bool vertical = false;
        switch (_anchor)
        {
            case Anchor.Ground:
                // Keep all seven hexes around a pickup visible. Its root is a world transform.
                start = left + 17;
                end = start + 309;
                mirrored = true;
                upper = top + Mathf.Clamp(bottom - top - 727, 185, 353);
                lower = bottom - Mathf.Clamp(bottom - top - 812, 172, 268);
                break;
            case Anchor.ShieldRune:
                // Position in canvas space, keeping the hovered world cell clear on either side.
                mirrored = cx > (start + end) * .5f;
                if (mirrored) end = cx - 83;
                else start = cx + 83;
                break;
            case Anchor.Marker:
                mirrored = cx > (left + right) * .5f;
                if (mirrored) end = cx - 52;
                else start = cx + 52;
                break;
            case Anchor.Choice:
                // In the rune exchange and remote pickup windows leave Cancel unobstructed.
                upper = _root.rect.height / 2 + 304;
                lower = bottom - 17;
                start = left + 20;
                vertical = true;
                _pointer.gameObject.SetActive(false);
                break;
            case Anchor.Backpack:
                start = left + 18;
                lower = cy - 172;
                vertical = true;
                break;
            case Anchor.Lock:
                upper = cy + 128;
                lower = bottom - 20;
                vertical = true;
                break;
            case Anchor.Health:
                upper = top + 178;
                vertical = true;
                break;
        }

        float scale = Mathf.Max(.1f, Mathf.Min(1, (end - start) / w, (lower - upper) / h));
        _sheet.localScale = new Vector3(scale, scale, 1);
        float x = mirrored ? end - w * scale : start;
        float y = Mathf.Clamp(cy - h * scale / 2, upper, lower - h * scale);
        if (vertical)
        {
            x = Mathf.Clamp(cx - w * scale / 2, start, end - w * scale);
            if (_anchor == Anchor.Backpack) y = lower - h * scale;
            bool above = _anchor == Anchor.Backpack;
            _pointer.localRotation = Quaternion.Euler(0, 0, above ? 90 : -90);
            _pointer.anchoredPosition = new Vector2(Mathf.Clamp((cx - x) / scale, 55, w - 55), above ? -h - 4 : 4);
        }
        else
        {
            _pointer.localScale = new Vector3(mirrored ? -1 : 1, 1, 1);
            _pointer.anchoredPosition = new Vector2(mirrored ? w + 4 : -4, -Mathf.Clamp((cy - y) / scale, 54, h - 54));
        }
        _sheet.anchoredPosition = new Vector2(x, -y);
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
        if (GuardianShield.IsIcon(sprite)) icon.useSpriteMesh = true;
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

    private static float WrappedHeight(TMP_Text label, float width, int pitch)
    {
        int lines = Wrap(label, width, pitch);
        // Accents and inline 106% magnitudes extend beyond the baseline grid in Nunito.
        return Mathf.Max(lines * pitch, Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y) + 6);
    }

    private static void Corners(Transform frame, string key, float height, float w, float h)
    {
        for (int row = 0; row <= 1; row++)
        {
            for (int col = 0; col <= 1; col++)
            {
                var corner = SagaHud.Image(frame, key, Art(key));
                SagaHud.Place(corner.transform, col, 1, w, h, (1 - 2 * col) * w / 2, -row * (height - h) - h / 2);
                corner.transform.localScale = new Vector3(1 - 2 * col, 1 - 2 * row, 1);
            }
        }
    }

    // Also used by explicit help dialogs. They keep their own backdrop and close buttons.
    internal static void Decorate(Transform frame, float w, float h, Sprite icon, bool knot)
    {
        Piece(frame, "frame_shadow", -4, 2, w + 8, h + 8);
        Piece(frame, "frame_rim", -4, -4, w + 8, h + 8);
        Piece(frame, "frame_body", -4, -4, w + 8, h + 8);
        Piece(frame, "frame_keyline", -4, -4, w + 8, h + 8);
        var head = Piece(frame, "frame_head", 13, 13, w - 26, 80);
        head.gameObject.AddComponent<Mask>();
        Piece(head.transform, "frame_hatch", 0, 0, w - 26, 80).type = Image.Type.Tiled;
        Piece(frame, "frame_rule", 20, 88, w - 40, 8);
        Corners(frame, "frame_corner", h, 60, 54);
        Piece(frame, "frame_socket", 21, 10, 76, 82);
        Icon(frame, icon, "Symbol", 59, 51, 53.9f);
        Piece(frame, "frame_star", 28, 13.8f, 12, 14.4f);
        if (knot) Piece(frame, "frame_knot", w - 74, 40, 40, 24);
    }

    internal void Frame(float w, float h, string title, Sprite icon, bool damage = false, string titleId = "Name")
    {
        _damage = damage;
        Size(w, h);
        bool narrow = w < 400;
        Decorate(_frame, w, h, icon, !narrow);
        _pointer = Piece(_frame, "frame_pointer", -24, 0, 40, 50).rectTransform;
        var nameLabel = Text(damage ? "Action" : titleId, title, 37, new Color32(255, 255, 240, 255));
        nameLabel.fontSizeMin = 14;
        nameLabel.enableAutoSizing = true;
        Put(nameLabel, 110, 52, w - (narrow ? 141 : 197), 64);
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
        bool disabled = lesson.Usage is TalentLesson.State.Stored or TalentLesson.State.Spent;
        string mark = lesson.Usage switch
        {
            TalentLesson.State.Limited => "status_count",
            TalentLesson.State.Periodic => "status_cycle",
            _ => disabled ? "status_spent" : "status_ready"
        };
        Describe(lesson.Card.Name, lesson.Card.Icon(), lesson.Card.Description, lesson.Status,
            effectText: lesson.Effect, disabled: disabled, mark: mark, titleId: "Name");
    }

    internal void Describe(string title, Sprite icon, string description, string statusText = null,
        string effectText = null, bool disabled = false, string mark = "status_count",
        string titleId = "Label", string bodyId = "Details")
    {
        bool narrow = _anchor == Anchor.Ground;
        bool choice = _anchor == Anchor.Choice;
        float w = narrow ? 309 : choice ? 880 : 564;
        float margin = narrow ? 23 : 39;
        float textWidth = w - margin * 2;
        float side = narrow ? 16 : 27;
        float statusWidth = w - side * 2 - 80;
        int pitch = narrow ? 30 : choice ? 32 : 37;
        var effect = string.IsNullOrEmpty(effectText) ? null : Text("Effect", effectText, 32, Gold);
        var details = Text(bodyId, description, narrow ? 24 : choice ? 27 : 29, Ink);
        var status = string.IsNullOrEmpty(statusText) ? null : Text("Status", statusText, narrow ? 22 : 25,
            disabled ? Muted : Bonus, TextAlignmentOptions.Midline);
        float start = choice ? 103 : 115;
        float effectHeight, detailHeight, statusHeight, height;
        while (true)
        {
            effectHeight = effect ? WrappedHeight(effect, textWidth, 45) : 0;
            detailHeight = WrappedHeight(details, textWidth, pitch);
            statusHeight = status ? 24 + WrappedHeight(status, statusWidth, 30) : 0;
            height = start + effectHeight + detailHeight + (status ? 16 : 0) + statusHeight + (choice ? 15 : 26);
            if (narrow || height <= 760 || w >= 760) break;
            w = Mathf.Min(w + 64, 760);
            textWidth = w - margin * 2;
            statusWidth = w - side * 2 - 80;
        }
        Frame(w, height, title, icon, titleId: titleId);
        float y = start;
        if (effect)
        {
            Put(effect, margin, y + effectHeight / 2 - 7, textWidth, effectHeight);
            y += effectHeight;
        }
        Put(details, margin, y + detailHeight / 2 - 2, textWidth, detailHeight);
        if (!status) return;
        y += detailHeight + 16;
        Piece(_frame, disabled ? "status_off" : "status_on", side, y - 1, w - 2 * side, statusHeight + 2);
        float cx = (w - Mathf.Min(statusWidth, status.renderedWidth)) / 2;
        Piece(disabled ? "status_spent" : mark, cx - 32, y + statusHeight / 2 - 14, 28, 28);
        Put(status, side + 59, y + statusHeight / 2 - 1, statusWidth, statusHeight);
    }

    internal void Pin()
    {
        // Only a pinned marker accepts a close tap. Hover previews stay transparent to the board.
        GetComponent<CanvasGroup>().blocksRaycasts = true;
        var surface = _frame.Find("frame_body").GetComponent<Image>();
        surface.raycastTarget = true;
        var button = surface.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(Hide);
        _frame.Find("frame_knot").gameObject.SetActive(false);
        var cross = Text("Close", "×", 49, Gold, TextAlignmentOptions.Midline);
        Put(cross, _sheet.rect.width - 92, 54, 68, 76);
    }

    // Attack and health use the same measured source rows and the same gold total.
    internal void Breakdown(string action, Sprite icon, List<(string Id, string Name, int Amount, Sprite Icon)> sources,
        string totalTitle, string amountText, string footnote, bool damage)
    {
        var rows = new List<(TMP_Text Label, TMP_Text Number, Sprite Icon, float ValueWidth)>(sources.Count);
        foreach (var (id, name, amount, symbol) in sources)
        {
            bool bonus = id != "Base";
            if (bonus && amount == 0) continue;
            var label = Text(id, name, 28, Ink);
            string number = bonus && amount > 0 ? "+" + amount : amount.ToString();
            var value = Text(id + "Value", number, 30, bonus ? Bonus : Ink, TextAlignmentOptions.MidlineRight);
            rows.Add((label, value, symbol, Width(value) + 2));
        }
        var note = string.IsNullOrEmpty(footnote) ? null : Text("Note", footnote, 22, Muted, TextAlignmentOptions.Midline);
        var total = Text("TotalValue", amountText, 44, new Color32(23, 14, 10, 255), TextAlignmentOptions.Midline);
        // Long endless-mode values must fit next to the total caption even on a ten-digit floor.
        total.fontSize = Mathf.Clamp(Mathf.Floor(44 * 412 / Width(total)), 22, 44);
        float w = Mathf.Max(488, Width(total) + 295);
        int pitch, height, lines;
        while (true)
        {
            int count = 0;
            foreach (var row in rows)
            {
                count += Wrap(row.Label, w - 132 - row.ValueWidth, 38);
            }
            lines = note ? Wrap(note, w - 65, 26) : 0;
            int fixedHeight = 214 + 26 * lines;
            pitch = Mathf.Clamp((760 - fixedHeight) / count, 38, 43);
            height = fixedHeight + count * pitch;
            if (height <= 760 || w >= 760) break;
            w = Mathf.Min(w + 68, 760);
        }

        Frame(w, height, action, icon, damage);
        float y = 106;
        foreach (var row in rows)
        {
            float block = row.Label.textInfo.lineCount * pitch;
            float center = y + Mathf.Floor(block / 2);
            Icon(transform, row.Icon, row.Label.name + "Icon", 51, center, 36);
            Put(row.Label, 80, center, w - 132 - row.ValueWidth, block);
            Put(row.Number, w - 38 - row.ValueWidth, center, row.ValueWidth, 43);
            float start = Mathf.Ceil(92 + row.Label.renderedWidth);
            float end = Mathf.Min(w - 98, w - 52 - row.ValueWidth);
            if (end - start >= 5)
            {
                Piece("damage_dots", start, center + 3, end - start, 4).type = Image.Type.Tiled;
            }
            y += block;
        }

        y += 9;
        float extra = Mathf.Max(0, Width(total) - 78);
        Piece("damage_total", 24, y - 2, w - 48, 65);
        Piece("damage_value", w - 155 - extra, y - 1, 130 + extra, 63);
        var caption = Text("Total", totalTitle, 32, Gold);
        caption.enableAutoSizing = true;
        Put(caption, 48, y + 31, w - 215 - extra, 58);
        total.transform.SetAsLastSibling();
        Put(total, w - 129 - extra, y + 31, 86 + extra, 62);
        if (note) Put(note, 32.5f, y + 87 + (lines - 1) * 13, w - 65, lines * 26 + 6);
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
        Corners(_frame, "wallet_corner", 84, 40, 34);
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
