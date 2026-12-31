using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class TalentBar
{
    private static readonly Dictionary<string, Sprite> Sprites = new();
    private readonly RectTransform _plate;
    private readonly Player _hero;
    private readonly TMP_Text _heading;
    private readonly List<TalentBadge> _buttons = new();
    private readonly List<TalentLesson> _entries = new();

    internal TalentBar(Transform parent, Player hero)
    {
        _hero = hero;
        _plate = SagaMenu.Create(parent, "TalentBar");
        // UI-04 uses the same fixed header and corners regardless of the free space below the attack badge.
        foreach (var key in new[] { "frame_shadow", "frame_rim", "frame_body", "frame_keyline" })
        {
            var frame = SagaMenu.Place(SagaHud.Image(_plate, key, Art(key)).transform);
            frame.sizeDelta = new Vector2(6, 6);
            frame.anchoredPosition = new Vector2(0, key == "frame_shadow" ? -5 : 0);
        }
        var head = HubUi.Art(_plate, "Head", Art("frame_head"), 156, 33.5f, 288, 43, false);
        head.gameObject.AddComponent<Mask>();
        var hatch = SagaHud.Image(head.transform, "Hatch", Art("frame_hatch"));
        SagaMenu.Place(hatch.transform);
        hatch.type = Image.Type.Tiled;
        for (int i = 0; i < 4; i++)
        {
            int right = i % 2, bottom = i / 2;
            int x = 1 - 2 * right, y = 1 - 2 * bottom;
            var corner = SagaHud.Image(_plate, "Corner", Art("frame_corner"));
            SagaHud.Place(corner.transform, right, 1 - bottom, 58, 50, x * 29, -y * 25);
            corner.transform.localScale = new Vector3(x, y, 1);
        }
        HubUi.Art(_plate, "Rule", Art("frame_rule"), 156, 57, 286, 8, false);
        HubUi.Art(_plate, "Knot", Art("frame_knot"), 43, 34, 36, 24);
        HubUi.Art(_plate, "Knot", Art("frame_knot"), 269, 34, 36, 24);
        var foot = SagaHud.Image(_plate, "Foot", Art("frame_foot"));
        SagaHud.Place(foot.transform, .5f, 0, 60, 16, 0, 11);
        _heading = HubBanners.Text(_plate, "Label", TalentLesson.Title, 34, 156, 33, 180, 43,
            new Color32(255, 255, 237, 255));
        _heading.fontSizeMin = 11;
        _heading.outlineColor = new Color32(8, 19, 35, 255);
        _heading.outlineWidth = .24f;
    }

    internal static Sprite Art(string key)
    {
        if (!Sprites.TryGetValue(key, out var sprite) || !sprite)
        {
            foreach (var part in Resources.LoadAll<Sprite>("Saga/TalentBar"))
            {
                Sprites[part.name] = part;
            }
        }
        return Sprites[key];
    }

    internal float Refresh(float maxHeight, float top)
    {
        TalentLesson.Collect(_entries, _hero, false);
        int count = _entries.Count;
        _plate.gameObject.SetActive(count > 0);
        if (count == 0)
        {
            return 0;
        }
        var grid = new TalentGrid(count, maxHeight);
        SagaHud.Place(_plate, 0, 1, 312, grid.Height, 171, 5 - top - grid.Height / 2);
        _heading.text = count == 1 ? _entries[0].Card.Name : TalentLesson.Title;
        for (int i = 0; i < Mathf.Max(_buttons.Count, count); i++)
        {
            if (i == _buttons.Count)
            {
                _buttons.Add(TalentBadge.Create(_plate, _hero));
            }
            var badge = _buttons[i];
            badge.gameObject.SetActive(i < count);
            if (i < count)
            {
                Vector2 center = grid.Center(i);
                // Keep the entire cell clickable even when effects force a smaller icon.
                SagaHud.Place(badge.transform, 0, 1, grid.Width / grid.Scale, grid.Step / grid.Scale, center.x, -center.y);
                badge.transform.localScale = new Vector3(grid.Scale, grid.Scale, 1);
                badge.Display(_entries[i]);
            }
        }
        return grid.Height + 9;
    }
}

internal readonly struct TalentGrid
{
    private readonly int _count;
    private readonly int _columns;
    internal readonly float Width;
    internal readonly float Step;
    internal readonly float Scale;
    internal readonly float Height;

    internal TalentGrid(int count, float available)
    {
        _count = count;
        _columns = Mathf.CeilToInt(Mathf.Sqrt(count));
        int rows = Mathf.CeilToInt((float)count / _columns);
        Width = Mathf.Min(92, 280f / _columns);
        Step = Mathf.Min(_columns == 5 ? 60 : Width, (Mathf.Floor(available) - 87) / rows);
        Scale = Mathf.Min(Width, Step) / 92;
        Height = Mathf.Ceil(78 + rows * Step);
    }

    // The original list grows down the right edge, then across the bottom.
    // Read it row by row, retaining the original lesson index for every button.
    internal Vector2 Center(int index)
    {
        int side = Mathf.FloorToInt(Mathf.Sqrt(index));
        int offset = index - side * side;
        int originalRow = Mathf.Min(offset, side);
        int originalColumn = offset < side ? side : offset - side;
        int square = _columns - 1;
        int preceding = originalRow * square + Mathf.Min(originalRow, _count - square * square);
        int order = preceding + originalColumn;
        int row = order / _columns;
        int inRow = Mathf.Min(_columns, _count - _columns * row);
        float x = 156 + (order % _columns - (inRow - 1) * .5f) * Width;
        return new Vector2(x, 62 + (row + .5f) * Step);
    }
}

internal sealed class TalentBadge : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Player _hero;
    private Image _icon;
    private Image _rim;
    private Image _well;
    private Image _line;
    private Image _shine;
    private Image _star;
    private RectTransform _counter;
    private Image _counterRim;
    private Image _face;
    private Image _plus;
    private ForgeHint _note;
    private TMP_Text _count;
    private TMP_Text _kills;
    private TalentLesson _lesson;
    private Sprite _idleRim;

    private static Image Layer(Transform parent, string name, string key, float w = 84, float h = 88)
    {
        var image = SagaHud.Image(parent, name, key == null ? null : TalentBar.Art(key));
        SagaHud.Place(image.transform, .5f, .5f, w, h, 0, (w - h) / 2);
        return image;
    }

    internal static TalentBadge Create(Transform parent, Player hero)
    {
        var area = SagaHud.Image(parent, "Badge", null);
        area.color = Color.clear;
        area.raycastTarget = true;
        var slot = area.gameObject.AddComponent<TalentBadge>();
        slot._hero = hero;
        var root = area.transform;
        Layer(root, "Shadow", "slot_shadow");
        slot._rim = Layer(root, "Rim", null);
        slot._well = Layer(root, "Well", null);
        slot._line = Layer(root, "Line", null);
        slot._shine = Layer(root, "Shine", null);
        slot._icon = SagaHud.Image(root, "Symbol", null);
        slot._icon.preserveAspect = true;

        var counter = SagaMenu.Create(root, "Remaining");
        slot._counter = counter;
        SagaHud.Place(counter, .5f, .5f, 42, 42, 26, -25);
        counter.localScale = Vector3.one * (17.8f / 18);
        Layer(counter, "Shadow", "counter_shadow", 42, 44);
        slot._counterRim = Layer(counter, "Rim", null, 42, 44);
        slot._face = Layer(counter, "Face", null, 42, 44);
        slot._plus = Layer(counter, "Plus", "counter_plus", 22, 22);
        slot._count = HubBanners.Text(counter, "Label", "", 26.5f, 21, 21, 34, 34, Color.white);
        slot._count.fontSizeMin = 12;
        slot._star = SagaHud.Image(root, "Star", TalentBar.Art("slot_star"));

        var button = area.gameObject.AddComponent<Button>();
        button.targetGraphic = area;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(slot.Read);
        return slot;
    }

    internal void Display(TalentLesson lesson)
    {
        bool replaced = _lesson.Card.Id != lesson.Card.Id;
        if (!replaced && lesson.Left == _lesson.Left && lesson.Armed == _lesson.Armed &&
            lesson.Rank == _lesson.Rank && lesson.KillsLeft == _lesson.KillsLeft && lesson.RunUses == _lesson.RunUses)
        {
            return;
        }

        bool pulse = _lesson.Card.Id != null && (!replaced || lesson.Card.Icon() == _lesson.Card.Icon());
        _lesson = lesson;
        name = "Learned-" + lesson.Card.Id;
        bool spent = !lesson.Armed && lesson.Left <= 0;
        string state = lesson.Armed ? "ready" : spent ? "spent" : "normal";
        _idleRim = TalentBar.Art("slot_rim_" + state);
        _well.sprite = TalentBar.Art("slot_well_" + state);
        _line.sprite = TalentBar.Art("slot_line_" + state);
        _shine.sprite = TalentBar.Art(spent ? "slot_shine_spent" : "slot_shine");
        SagaSampling.SetIcon(_icon, lesson.Card.Icon());
        _icon.color = new Color(1, 1, 1, spent ? .54f : 1);
        bool showCount = lesson.Left != int.MaxValue || lesson.Armed;
        bool growth = lesson.KillsLeft > 0;
        float side = (growth ? 48 : showCount ? 54 : 58) / .91f;
        SagaHud.Place(_icon.transform, .5f, .5f, side, side, showCount ? -3 : 0, growth ? 10 : showCount ? 3 : 0);
        if (growth && !_kills)
        {
            var plaque = Layer(transform, "Growth", "frame_head", 78, 29);
            SagaHud.Place(plaque.transform, .5f, .5f, 78, 29, 0, -27);
            _kills = HubBanners.Text(plaque.transform, "Kills", "", 27, 39, 14, 70, 32, SagaMenu.Gold);
            _kills.outlineColor = new Color32(31, 12, 4, 255);
            _kills.outlineWidth = .23f;
        }
        if (_kills)
        {
            _kills.transform.parent.gameObject.SetActive(growth);
            if (growth) _kills.text = lesson.KillsLeft.ToString();
        }
        _counter.gameObject.SetActive(showCount);
        if (showCount)
        {
            _counterRim.sprite = TalentBar.Art("counter_rim_" + state);
            _face.sprite = TalentBar.Art("counter_face_" + state);
            _plus.gameObject.SetActive(lesson.Armed);
            _count.gameObject.SetActive(!lesson.Armed);
            int count = lesson.RunUses >= 0 ? lesson.RunUses : lesson.Left;
            _count.fontSizeMax = count >= 10 ? 19.5f : 26.5f;
            _count.color = spent ? new Color32(8, 19, 35, 255) : new Color32(62, 22, 9, 255);
            _count.text = lesson.Armed ? "" : Mathf.Max(0, count).ToString();
        }
        Hide();
        _icon.transform.DOKill();
        if (pulse)
        {
            _icon.transform.DOPunchScale(Vector3.one * .25f, .3f, 1).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }

    private void Highlight(bool hovering)
    {
        _rim.sprite = hovering ? TalentBar.Art("slot_rim_hover") : _idleRim;
        _star.gameObject.SetActive(hovering || _lesson.Armed);
        SagaHud.Place(_star.transform, .5f, .5f, hovering ? 20 : 11, hovering ? 24 : 14, -26, 32);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (_note || !_hero.Map || !_hero.Map.TryGetComponent<RunGuidance>(out var guide) || !guide.CanReadTalent)
        {
            return;
        }
        Highlight(true);
        _note = ForgeHint.Open(transform, "TalentPreview");
        _note.Closed += OnHintClosed;
        _note.Talent(_lesson);
    }

    private void Read()
    {
        Hide();
        if (_hero.Map && _hero.Map.TryGetComponent<RunGuidance>(out var guide))
        {
            guide.OpenTalent(_lesson);
        }
    }

    public void OnPointerExit(PointerEventData data) => Hide();

    private void OnDisable()
    {
        Hide();
        _icon.transform.localScale = Vector3.one;
    }

    private void Hide()
    {
        if (_note) _note.Hide();
        else Highlight(false);
    }

    private void OnHintClosed()
    {
        // A second pointer can open another tooltip before this one leaves the cell.
        _note = null;
        Highlight(false);
    }
}
