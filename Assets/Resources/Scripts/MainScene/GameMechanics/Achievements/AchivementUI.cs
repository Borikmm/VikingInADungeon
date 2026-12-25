using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static SagaMenu;

public class AchivementUI
{
    private const int Columns = 3;
    private const float RowHeight = .847f;

    private readonly Dictionary<string, AchievementUIItem> _cards = new();
    private Dictionary<string, AchievementDataHelper> _achievements;
    private Dictionary<string, bool> _isOpen;
    private AchievementTypeInfoHolder _category;
    private RectTransform _content;
    private ScrollRect _scroll;
    private GameObject _empty;
    private RectTransform _page;

    public void Init(Dictionary<string, AchievementDataHelper> achievements, Transform contentGrid,
        Dictionary<string, bool> isOpen, AchTypeButtonsManager buttons)
    {
        _achievements = achievements;
        _isOpen = isOpen;
        _content = (RectTransform)contentGrid;
        _content.GetComponent<GridLayoutGroup>().enabled = false;
        _scroll = _content.parent.parent.GetComponent<ScrollRect>();

        var page = _page = Place(buttons.transform.parent);
        Art(page, SagaArt.Background(false), true);
        Label(Place(Create(page, "Title"), .25f, .853f, .75f, .993f), DataBook.Text("AchivementUI.01", "Квесты"), 92, Gold);
        var back = Place(page.Find("Close"), .785f, .866f, .985f, .978f);
        back.Find("Image").gameObject.SetActive(false);
        back.Find("Image (1)").gameObject.SetActive(false);
        Action(Place(back.Find("Button")), DataBook.Text("AchivementUI.02", "Назад"), 1);

        Art(Place(_scroll.transform, .147f, .034f, .867f, .713f), null, true).color = Color.clear;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 100;
        _scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        // The viewport's Mask clips both TMP labels and graphics. Keep its full rectangle raycastable for dragging.
        Art(Place(_scroll.viewport, 0, 0, .98f, 1), null, true);
        var bar = _scroll.verticalScrollbar;
        Art(Place(bar.transform, .987f, .005f, 1, .995f), null, true).color = new Color32(38, 68, 61, 255);
        Place(bar.handleRect.parent);
        Art(Place(bar.handleRect), null, true).color = Gold;

        _empty = Label(Place(Create(page, "Empty"), .15f, .32f, .85f, .54f),
            DataBook.Text("AchivementUI.03", "Новые цели откроются в бою"), 56, Cream).gameObject;
    }

    public void ChangeTypeAch(AchievementTypeInfoHolder newType)
    {
        _category = newType;
    }

    public void RefreshUI(Dictionary<string, float> progress)
    {
        var visible = _achievements.Values
            .Where(item => !item.isHidden && _isOpen[item.value.id] && item.value.type.ToString() == _category.name)
            .Select(item => item.value)
            .OrderBy(item => progress[item.id] >= item.maxProgress)
            .ThenBy(item => item.Path)
            .ThenBy(item => item.id switch { "Training" => 0, "FirstBlood" => 1, "Stage4" => 2, "RewardScroll" => 3, _ => 4 })
            .ThenByDescending(item => item.Priority)
            .ThenBy(item => item.maxProgress)
            .ToList();

        foreach (var card in _cards.Values)
        {
            card.gameObject.SetActive(false);
        }

        _empty.SetActive(visible.Count == 0);
        _scroll.StopMovement();
        int rows = Mathf.Max(1, Mathf.CeilToInt((float)visible.Count / Columns));
        Place(_content, 0, 1 - rows * RowHeight, 1, 1);
        _content.pivot = new Vector2(.5f, 1);
        for (int i = 0; i < visible.Count; i++)
        {
            var item = visible[i];
            if (!_cards.TryGetValue(item.id, out var card))
            {
                var view = Object.Instantiate(_category.AchivementWithBarPrefub, _content);
                view.name = item.id;
                card = view.GetComponent<AchievementUIItem>();
                card.Bind(_page);
                _cards.Add(item.id, card);
            }

            card.gameObject.SetActive(true);
            int row = i / Columns;
            int countInRow = Mathf.Min(Columns, visible.Count - row * Columns);
            float column = i % Columns + (Columns - countInRow) * .5f;
            Place(card.transform, (column + .022f) / Columns, 1 - (row + .975f) / rows,
                (column + .978f) / Columns, 1 - (row + .012f) / rows);
            card.Setup(item, progress[item.id]);
        }
    }
}
