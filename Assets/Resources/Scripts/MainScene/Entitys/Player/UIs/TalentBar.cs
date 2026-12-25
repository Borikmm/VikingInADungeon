using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class TalentBar
{
    private readonly RectTransform _plate;
    private readonly Player _hero;
    private readonly TMP_Text _heading;
    private readonly List<TalentBadge> _buttons = new();
    private readonly List<TalentLesson> _entries = new();

    internal TalentBar(Transform parent, Player hero)
    {
        _hero = hero;
        var back = SagaHud.Image(parent, "TalentBar", null);
        back.color = new Color32(2, 20, 23, 235);
        _plate = back.rectTransform;
        foreach (var edge in new[] { 0, 1 })
        {
            var line = SagaHud.Image(_plate, "Edge", null);
            line.color = new Color32(199, 144, 59, 255);
            SagaHud.Place(line.transform, .5f, edge, 292, 3);
            var knot = SagaHud.Image(_plate, "Knot", SagaArt.Insignia(0));
            SagaHud.Place(knot.transform, edge, 1, 25, 25, edge == 0 ? 21 : -21, -22);
        }
        _heading = SagaHud.Text(_plate, TalentLesson.Title, 29);
        LessonCard.Readable(_heading, 29);
        _heading.color = SagaMenu.Gold;
        SagaHud.Place(_heading.transform, .5f, 1, 230, 41, 0, -22);
    }

    // Keep the entire shelf in the space above the backpack, including when many buffs coexist.
    internal float Refresh(float maxHeight)
    {
        TalentLesson.Collect(_entries, _hero, false);
        int count = _entries.Count;
        _plate.gameObject.SetActive(count > 0);
        if (count == 0)
        {
            return 0;
        }
        const float header = 46;
        float usable = maxHeight - header - 9;
        float pitch = 0;
        int columns = 1;
        for (int n = 1; n <= count; n++)
        {
            float candidate = Mathf.Min(92, 293f / n, usable / Mathf.CeilToInt((float)count / n));
            if (candidate > pitch)
            {
                columns = n;
                pitch = candidate;
            }
        }
        float height = header + Mathf.CeilToInt((float)count / columns) * pitch + 4;
        SagaHud.Place(_plate, 0, 1, 302, height, 171, -350 - height / 2);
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
                int row = i / columns;
                int width = Mathf.Min(columns, count - row * columns);
                float x = pitch * (i % columns - (width - 1) * .5f);
                SagaHud.Place(badge.transform, .5f, 1, pitch - 2, pitch - 2, x, -header - pitch * (row + .5f));
                badge.Display(_entries[i], pitch);
            }
        }
        return height + 5;
    }
}

internal sealed class TalentBadge : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Player _hero;
    private Image _icon;
    private Image _ring;
    private Image _counter;
    private Image _note;
    private TMP_Text _count;
    private TalentLesson _lesson;

    internal static TalentBadge Create(Transform parent, Player hero)
    {
        var ring = SagaHud.Image(parent, "Badge", null);
        ring.raycastTarget = true;
        var slot = ring.gameObject.AddComponent<TalentBadge>();
        slot._hero = hero;
        slot._ring = ring;
        slot._icon = SagaHud.Image(ring.transform, "Symbol", null);
        slot._icon.preserveAspect = true;
        slot._counter = SagaHud.Image(ring.transform, "Remaining", TreeArt.Ring(false, false));
        slot._count = SagaHud.Text(slot._counter.transform, "", 25);
        LessonCard.Readable(slot._count, 25);
        var button = ring.gameObject.AddComponent<Button>();
        button.targetGraphic = ring;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(slot.Read);
        return slot;
    }

    internal void Display(TalentLesson lesson, float pitch)
    {
        bool spent = !lesson.Armed && lesson.Left <= 0;
        bool changed = _lesson.Card.Id == lesson.Card.Id &&
            (lesson.Left != _lesson.Left || lesson.Armed != _lesson.Armed || lesson.Rank != _lesson.Rank);
        _lesson = lesson;
        name = "Learned-" + lesson.Card.Id;
        _ring.sprite = TreeArt.Ring(!spent, lesson.Armed);
        _icon.sprite = lesson.Card.Icon();
        _icon.color = spent ? new Color32(132, 145, 153, 165) : Color.white;
        SagaHud.Place(_icon.transform, .5f, .5f, pitch * .68f, pitch * .68f);
        bool showCount = lesson.Left != int.MaxValue || lesson.Armed;
        _counter.gameObject.SetActive(showCount);
        if (showCount)
        {
            float width = pitch * .47f;
            SagaHud.Place(_counter.transform, .5f, .5f, width, width, pitch * .257f, -pitch * .257f);
            SagaHud.Place(_count.transform, .5f, .5f, width * .85f, width);
            _counter.sprite = TreeArt.Ring(!spent, lesson.Armed);
            _count.fontSizeMax = width * .66f;
            _count.fontSizeMin = width * .4f;
            _count.color = spent ? new Color32(203, 202, 195, 255) : Color.white;
            _count.text = lesson.Armed ? "+" : lesson.Left.ToString();
        }
        if (changed)
        {
            Hide();
            _icon.transform.DOKill();
            _icon.transform.DOPunchScale(Vector3.one * .25f, .3f, 1).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (_note || !_hero.Map || !_hero.Map.TryGetComponent<RunGuidance>(out var guide) || !guide.CanReadTalent)
        {
            return;
        }
        var canvas = _ring.canvas;
        _note = SagaHud.Image(canvas.transform, "TalentPreview", null);
        _note.color = new Color32(4, 22, 26, 250);
        float y = canvas.transform.InverseTransformPoint(transform.position).y;
        SagaHud.Place(_note.transform, 0, .5f, 596, 244, 640, y);
        var stripe = SagaHud.Image(_note.transform, "Edge", null);
        stripe.color = SagaMenu.Gold;
        SagaHud.Place(stripe.transform, 0, .5f, 5, 244);
        Write("Name", _lesson.Card.Name, 33, 82, 57, SagaMenu.Gold);
        Write("Details", _lesson.Details, 29, 0, 114, Color.white);
        Write("Status", _lesson.Status, 26, -83, 52, new Color32(127, 243, 217, 255));
    }

    private void Write(string id, string text, float size, float y, float height, Color ink)
    {
        var label = SagaHud.Text(_note.transform, text, size);
        label.name = id;
        LessonCard.Readable(label, size);
        label.textWrappingMode = TextWrappingModes.Normal;
        label.color = ink;
        SagaHud.Place(label.transform, .5f, .5f, 566, height, 0, y);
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

    private void OnDisable() => Hide();

    private void Hide()
    {
        if (_note)
        {
            _note.gameObject.SetActive(false);
            Destroy(_note.gameObject);
            _note = null;
        }
    }
}
