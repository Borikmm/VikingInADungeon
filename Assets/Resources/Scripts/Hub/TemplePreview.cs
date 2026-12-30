using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class TemplePreview : MonoBehaviour
{
    private readonly List<GameObject> _targets = new();
    private Image _temple;
    private TMP_Text _caption;
    private string _message;
    private Action _restore;
    private RectTransform _hint;
    private int _selected;

    internal static TemplePreview Draw(RectTransform page)
    {
        var preview = page.gameObject.AddComponent<TemplePreview>();
        preview._temple = TempleMotion.Building(page, false);
        HubUi.Art(page, "Mist", TempleArt.Mist, 447, 869, 676, 216);
        int level = Temple.Level;
        for (int i = 1; i <= Temple.MaxLevel; i++) preview.Stone(page, i, i <= level);
        bool complete = level == Temple.MaxLevel;
        preview._message = complete ? DataBook.Text("Temple.Top", "Храм достиг пятого уровня")
            : DataBook.Text("Temple.Permanent", "Дары храма остаются с тобой навсегда.");
        preview._caption = HubBanners.Text(page, complete ? "Complete" : "Permanent", preview._message,
            26, 446, 921, 608, 63, new Color32(255, 236, 178, 255));
        preview._caption.textWrappingMode = TextWrappingModes.Normal;
        return preview;
    }

    private void Stone(RectTransform page, int level, bool open)
    {
        var target = HubUi.Box(page, "Stone-" + level, 182 + level * 88, 851, 86, 86);
        var glow = HubUi.Art(target, "Highlight", TempleArt.Highlight, 43, 43, 128, 128);
        glow.enabled = false;
        var stone = HubUi.Art(target, "Diamond", open ? TempleArt.Open : TempleArt.Closed, 43, 43, 84, 84);
        if (!open)
        {
            HubUi.Art(stone.transform, "Lock", TempleArt.Lock, 42, 42, 42, 50);
            return;
        }

        string roman = level switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", _ => "V" };
        HubUi.Art(stone.transform, "Shine", TempleArt.StoneShine, 32, 25, 18, 18);
        HubUi.Text(stone.transform, "Rank", roman, 24, 42, 42, 54, 35, new Color32(84, 39, 3, 255));
        Bind(target, level, show =>
        {
            glow.enabled = show;
            stone.transform.localScale = Vector3.one * (show ? 1.13f : 1);
            TempleMotion.SetStage(_temple, show ? level : Temple.Level);
            _caption.text = show ? DataBook.Format("Temple.Preview", $"Облик храма {roman} уровня") : _message;
        });
    }

    internal void Talent(RectTransform row)
    {
        var target = HubUi.Box(row, "TalentInfo", 72.5f, 81.5f, 121, 117);
        HubUi.Art(target, "Info", TempleArt.Info, 97, 24, 40, 40);
        HubBanners.Text(target, "Question", "?", 24, 97, 24, 30, 30, HubUi.Pale);
        Bind(target, -1, show =>
        {
            if (show && !_hint) _hint = Hint();
            if (_hint)
            {
                _hint.gameObject.SetActive(show);
                if (show) _hint.SetAsLastSibling();
            }
        });
    }

    private RectTransform Hint()
    {
        var card = Feats.Info(Feat.CheatDeath, 1);
        var rect = HubUi.Art(transform, "CheatDeath", TempleArt.Hint, 1354, 593, 810, 438).rectTransform;
        HubUi.Art(rect, "Talent", card.Icon(), 113, 77, 102, 102);
        HubBanners.Text(rect, "Title", card.Name + " I", 37, 452, 60, 542, 54, SagaMenu.Gold)
            .alignment = TextAlignmentOptions.MidlineLeft;
        HubBanners.Text(rect, "Rarity", DataBook.Text("Temple.Legendary", "Легендарный талант"),
            26, 452, 102, 542, 40, HubUi.Pale).alignment = TextAlignmentOptions.MidlineLeft;
        HubUi.Text(rect, "Description", card.Description, 30, 407, 239, 670, 159, HubUi.Pale, wrap: true)
            .alignment = TextAlignmentOptions.MidlineLeft;
        HubBanners.Text(rect, "Cooldown", card.Duration, 31, 409, 382, 660, 57, SagaMenu.Gold);
        return rect;
    }

    private void Bind(RectTransform target, int index, Action<bool> draw)
    {
        _targets.Add(target.gameObject);
        var surface = target.gameObject.AddComponent<Image>();
        surface.color = Color.clear;
        var handler = target.gameObject.AddComponent<TempleHover>();
        handler.Enter = () =>
        {
            if (_selected == index || Blocked()) return;
            ResetPreview();
            _selected = index;
            draw(true);
            _restore = () => draw(false);
        };
        handler.Exit = () => { if (_selected == index) ResetPreview(); };
    }

    private bool Blocked() => !isActiveAndEnabled || Time.timeScale <= 0 ||
        transform.GetSiblingIndex() != transform.parent.childCount - 1 ||
        transform.Find("ConfirmGift") || transform.Find("Alert") || transform.Find("Market");

    internal void ResetPreview()
    {
        _restore?.Invoke();
        _restore = null;
        _selected = 0;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ResetPreview();
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (_selected != 0 && (Blocked() || keys != null && keys.escapeKey.wasPressedThisFrame))
        {
            ResetPreview();
            if (EventSystem.current && _targets.Contains(EventSystem.current.currentSelectedGameObject))
                EventSystem.current.SetSelectedGameObject(null);
            return;
        }
        if (keys == null || !keys.tabKey.wasPressedThisFrame || !EventSystem.current || Blocked()) return;
        int previous = _targets.IndexOf(EventSystem.current.currentSelectedGameObject);
        int next = keys.shiftKey.isPressed ? (previous < 0 ? 0 : previous) - 1 : previous + 1;
        EventSystem.current.SetSelectedGameObject(_targets[(next + _targets.Count) % _targets.Count]);
    }
}

// Handle the pointer down and click here so the purchase button on the parent cannot receive either.
internal sealed class TempleHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, ISelectHandler, IDeselectHandler, ICancelHandler
{
    internal Action Enter, Exit;
    public void OnPointerEnter(PointerEventData data) => Enter();
    public void OnPointerExit(PointerEventData data) => Exit();
    public void OnPointerDown(PointerEventData data) => Enter();
    public void OnPointerUp(PointerEventData data) => Exit();
    public void OnPointerClick(PointerEventData data) { }
    public void OnSelect(BaseEventData data) => Enter();
    public void OnDeselect(BaseEventData data) => Exit();
    public void OnCancel(BaseEventData data) => Exit();
}

internal sealed class TempleFocus : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private SagaFocus _frame;

    private void Awake()
    {
        _frame = SagaFocus.Create(transform);
        _frame.enabled = false;
    }

    public void OnPointerEnter(PointerEventData data) => _frame.enabled = true;
    public void OnPointerExit(PointerEventData data) => _frame.enabled = false;
}
