using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

internal sealed class TreeView : MonoBehaviour
{
    private const float Width = 1920;
    private const float Height = 1080;
    private const float MapWidth = 1200;
    private const float Center = MapWidth / 2;
    private const float Page = 765;
    private static readonly Vector2 Root = new(Center, 98);

    private static readonly Color Gold = new Color32(255, 206, 117, 255);
    private static readonly Color Cream = new Color32(255, 242, 208, 255);
    private static readonly Color Mint = new Color32(116, 255, 208, 255);

    private RectTransform _layout;
    private RectTransform _map;
    private TreeLinks _links;
    private TreeScroll _scroll;
    private readonly List<(Image Button, float Position)> _sections = new();
    private float _commonY;
    private float _baseY;
    private RectTransform _thumb;
    private RectTransform _details;
    private RectTransform _focus;
    private Action _close;
    private bool _closing;

    public static void Show(Transform canvas, Player player, Action close)
    {
        var window = SagaMenu.Place(SagaMenu.Create(canvas, "TreeWindow"));
        SagaMenu.Art(window, null, true).color = new Color32(1, 13, 16, 255);
        var view = window.gameObject.AddComponent<TreeView>();
        view._close = close;
        view.Build(player);
    }

    private void Build(Player player)
    {
        var nodes = TalentTree.For(player);
        _layout = HubUi.Box(transform, "TreeLayout", 0, 0, Width, Height);
        _layout.anchorMin = _layout.anchorMax = Vector2.one * .5f;
        OnRectTransformDimensionsChange();

        HubUi.Art(_layout, "Hall", SagaArt.Background(false), 960, 540, Width, Height, false)
            .color = new Color32(123, 142, 151, 255);
        var title = HubUi.Art(_layout, "Title", SagaArt.Trim(1), 960, 78, 890, 139);
        HubUi.Text(title.transform, "Caption", DataBook.Text("TreeView.01", "Древо умений"),
            65, 445, 67, 510, 93, Cream, true);
        Control("TreeClose", DataBook.Text("TreeView.02", "Назад"), 188, 79, 300, Close);
        var progress = HubUi.Plate(_layout, "TreeProgress", 4, 1660, 79, 443, 102);
        HubUi.Art(progress, "Tree", TreeArt.Icon, 63, 51, 74, 74);
        int discovered = nodes.Count(n => n.Known && n.ParentId != null);
        HubUi.Text(progress, "Counter", DataBook.Format("TreeView.03", $"Открыто {discovered} / {nodes.Count - 1}"),
            35, 253, 51, 308, 67, Gold);
        CreateMap(nodes);
        var card = HubUi.Art(_layout, "TreeCard", SagaArt.Card(true), 1573, 597, 613, 873, false);
        _details = card.rectTransform;

        var root = nodes[0];
        var paths = nodes.Where(n => n.ParentId == root.Id && n.Path != HeroPath.None).ToArray();
        var hero = AddNode(root, Root, 146);
        var selected = root;
        for (int i = 0; i < paths.Length; i++)
        {
            var path = paths[i];
            float offset = (i - (paths.Length - 1) * .5f) * (paths.Length == 3 ? 389 : 560);
            var position = new Vector2(Center + offset, 287);
            Connect(Root, position, path);
            var seal = AddNode(path, position, 136);
            if (path.Active)
            {
                selected = path;
                hero = seal;
            }
            AddTalents(nodes, path, position);
        }
        AddCommon(nodes, root);
        Select(selected, hero);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_layout)
        {
            var size = ((RectTransform)transform).rect.size;
            _layout.localScale = Vector3.one * Mathf.Min(size.x / Width, size.y / Height);
        }
    }

    private void CreateMap(IReadOnlyList<TalentNode> nodes)
    {
        int extra = nodes.Where(n => n.Path != HeroPath.None && (n.MaxRank > 0 || n.Rank > 2))
            .GroupBy(n => n.Path).Select(g => (g.Count() + 1) / 2).DefaultIfEmpty(0).Max();
        int shared = (nodes.Count(n => n.MaxRank > 0 && n.Path == HeroPath.None) + 3) / 4;
        _commonY = Page + 111 + extra * 180;
        _baseY = _commonY + 242 + shared * 183;
        float height = _baseY + 380;
        var viewport = HubUi.Box(_layout, "TreeScroll", 647, 538, MapWidth, Page);
        SagaMenu.Art(viewport, null, true).color = new Color32(0, 17, 23, 190);
        viewport.gameObject.AddComponent<RectMask2D>();
        _map = HubUi.Box(viewport, "Branches", Center, 0, MapWidth, height);
        _map.pivot = new Vector2(.5f, 1);
        _links = SagaMenu.Place(SagaMenu.Create(_map, "Links")).gameObject.AddComponent<TreeLinks>();
        _links.raycastTarget = false;
        _scroll = viewport.gameObject.AddComponent<TreeScroll>();
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 68;
        _scroll.decelerationRate = .075f;
        _scroll.viewport = viewport;
        _scroll.content = _map;

        var track = HubUi.Art(_layout, "Track", null, 1253, 538, 6, Page);
        track.color = new Color32(135, 101, 51, 255);
        var thumb = HubUi.Art(track.transform, "ScrollPosition", null, 3, 0, 12, 208);
        thumb.color = Gold;
        _thumb = thumb.rectTransform;
        HubUi.Art(_thumb, "Knot", SagaArt.Insignia(0), 6, 104, 35, 35);
        float step = 921f / (extra > 0 ? 4 : 3);
        void Section(string key, string title, float offset)
        {
            float position = 1 - offset / (height - Page);
            float x = 47 + step * (_sections.Count + .5f);
            var button = Control(key, title, x, 993, step - 6, () => _scroll.Jump(position));
            _sections.Add((button, position));
        }
        Section("TreePaths", DataBook.Text("TreeView.18", "Пути"), 0);
        if (extra > 0)
        {
            Section("TreeTalents", DataBook.Text("TreeView.19", "Таланты"), 560);
        }
        Section("TreeShared", DataBook.Text("TreeView.20", "Общие"), _commonY + 112);
        Section("TreeCommon", DataBook.Text("TreeView.21", "Усиления"), height - Page);
        HubUi.Art(_layout, "Chosen", SagaArt.Insignia(3), 1007, 994, 60, 60);
        HubUi.Text(_layout, "Legend", DataBook.Text("TreeView.06", "В этой вылазке"), 27, 1138, 993, 193, 81, Mint, false, true);
        _scroll.onValueChanged.AddListener(value => SetScroll(value.y));
        SetScroll(1);
    }

    private void SetScroll(float position)
    {
        _thumb.anchoredPosition = new Vector2(3, -Mathf.Lerp(Page - 104, 104, position));
        int index = 0;
        while (index + 1 < _sections.Count && position < (_sections[index].Position + _sections[index + 1].Position) / 2)
        {
            index++;
        }
        for (int i = 0; i < _sections.Count; i++)
        {
            _sections[i].Button.sprite = SagaArt.Plate(i == index ? 0 : 4);
        }
    }

    private Image Control(string key, string caption, float x, float y, float width, UnityEngine.Events.UnityAction click)
    {
        var plate = HubUi.Plate(_layout, key, 4, x, y, width, 107);
        HubUi.Text(plate, "Caption", caption, 37, width / 2, 53, width * .85f, 67, Cream);
        return HubUi.Bind(plate, click).image;
    }

    private void AddTalents(IReadOnlyList<TalentNode> nodes, TalentNode path, Vector2 start)
    {
        // Two vertical chains of path upgrades. Keep the shorter column available
        // for independent abilities beside Agility III and IV.
        float[] nextRow = { 483, 483 };
        int column = 0;
        foreach (var first in nodes.Where(n => n.ParentId == path.Id && n.MaxRank == 0))
        {
            var previous = start;
            var rank = first;
            while (rank != null)
            {
                var position = new Vector2(start.x + (column == 0 ? -94 : 94), nextRow[column]);
                Connect(previous, position, rank);
                AddNode(rank, position, 104);
                previous = position;
                nextRow[column] += rank.Rank == 1 ? 176 : 180;
                rank = nodes.FirstOrDefault(n => n.ParentId == rank.Id);
            }
            column++;
        }
        foreach (var node in nodes.Where(n => n.ParentId == path.Id && n.MaxRank > 0))
        {
            column = nextRow[0] <= nextRow[1] ? 0 : 1;
            var position = new Vector2(start.x + (column == 0 ? -94 : 94), nextRow[column]);
            _links.Add(node.Known, node.Active, start, new Vector2(start.x, position.y - 39), position);
            AddNode(node, position, 104);
            nextRow[column] += 180;
        }
    }

    private void AddCommon(IReadOnlyList<TalentNode> nodes, TalentNode root)
    {
        // Bring the common branch down the margin instead of sharing the line
        // through the centre path. It can light up before choosing a class.
        var common = nodes.Where(n => n.ParentId == root.Id && n.Path == HeroPath.None).ToArray();
        var start = new Vector2(Center, _commonY);
        _links.Add(common.Any(n => n.Known), common.Any(n => n.Active),
            Root, new Vector2(1148, Root.y), new Vector2(1179, Root.y + 31),
            new Vector2(1179, start.y - 31), new Vector2(1148, start.y), start);
        var crest = HubUi.Art(_map, "Shared", TreeArt.Medallion, Center, start.y, 147, 147);
        Caption(crest.rectTransform, DataBook.Text("TreeView.05", "Общие умения"), 320, 38, Gold);
        int index = 0;
        foreach (var node in common.Where(n => n.MaxRank > 0))
        {
            var position = new Vector2(Center + (index % 4 - 1.5f) * 285, _commonY + 222 + index / 4 * 183);
            var fork = new Vector2(Center, position.y - 72);
            _links.Add(node.Known, node.Active, start, fork, new Vector2(position.x, fork.y), position);
            AddNode(node, position, 114);
            index++;
        }
        var bonuses = common.Where(n => n.MaxRank == 0).ToArray();
        var split = new Vector2(Center, _baseY - 146);
        _links.Add(bonuses.Any(n => n.Known), bonuses.Any(n => n.Active), start, split);
        for (int i = 0; i < bonuses.Length; i++)
        {
            var first = bonuses[i];
            var position = new Vector2(Center + (i - (bonuses.Length - 1) * .5f) * 230, _baseY);
            Connect(split, position, first);
            AddNode(first, position, 141);
            var second = nodes.FirstOrDefault(n => n.ParentId == first.Id);
            if (second != null)
            {
                var end = new Vector2(position.x, _baseY + 248);
                Connect(position, end, second);
                AddNode(second, end, 141);
            }
        }
    }

    private void Connect(Vector2 from, Vector2 to, TalentNode node)
    {
        float distance = to.x - from.x;
        if (Mathf.Abs(distance) < 225)
        {
            _links.Add(node.Known, node.Active, from, to);
        }
        else
        {
            float y = from.y + (to.y - from.y) * .5f;
            float dx = Mathf.Sign(distance) * 92;
            _links.Add(node.Known, node.Active, from, new Vector2(from.x + dx, y), new Vector2(to.x - 75 * Mathf.Sign(dx), y), to);
        }
        if (node.Active)
        {
            var point = (from + to) / 2;
            var glint = HubUi.Art(_links.transform, "Star", HubArt.Star, point.x, point.y, 36, 36).rectTransform;
            glint.DOScale(.28f, .86f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }
    }

    private RectTransform AddNode(TalentNode node, Vector2 center, float size)
    {
        if (node.Active)
        {
            float diameter = size * (node.ParentId == null ? 1.32f : 1.56f);
            var halo = HubUi.Art(_map, "Aura-" + node.Id, RewardArt.Halo,
                center.x, center.y, diameter, diameter);
            halo.color = new Color32(116, 255, 208, 212);
            halo.DOFade(.40f, .96f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }

        var face = Medal(_map, "TreeNode-" + node.Id, node, center.x, center.y, size);
        bool large = size > 120;
        if (node.Known)
        {
            float width = large ? node.Path == HeroPath.None && node.ParentId != null ? 218 : 261
                : node.Path == HeroPath.None ? 248 : 185;
            Caption(face, node.Name, width, large ? 36 : 29, node.Active ? Mint : Cream);
        }
        if (node.Active)
        {
            var check = HubUi.Art(face, "TreeActive", SagaArt.Insignia(3),
                size * .87f, size * .17f, size * .46f, size * .46f);
            check.transform.localRotation = Quaternion.Euler(0, 0, -6);
        }
        if (node.Count > 1)
        {
            var count = HubUi.Plate(face, "Stacks", 0, 12, 16, 93, 51);
            string value = node.MaxRank > 0 ? $"{node.Count}/{node.MaxRank}" : "×" + node.Count;
            HubUi.Text(count, "Value", value, 32, 46, 26, 72, 39, Cream);
        }

        HubUi.Bind(face, () => Select(node, face));
        return face;
    }

    private static RectTransform Medal(Transform parent, string key, TalentNode node, float x, float y, float size)
    {
        var face = HubUi.Art(parent, key, TreeArt.Ring(node.Known, node.Active), x, y, size, size).rectTransform;
        if (node.Known)
        {
            float diameter = size * .77f;
            HubUi.Art(face, "Icon", node.Icon, size / 2, size / 2, diameter, diameter);
        }
        else
        {
            HubUi.Text(face, "Unknown", "?", size * .64f, size / 2, size / 2, size * .77f, size * .76f,
                new Color32(209, 229, 223, 255));
        }
        return face;
    }

    private static void Caption(RectTransform face, string name, float width, float size, Color color)
    {
        var ribbon = HubUi.Plate(face, "Name", 4, face.sizeDelta.x / 2, face.sizeDelta.y + 11, width, size + 27);
        var plate = ribbon.GetComponent<Image>();
        plate.raycastTarget = true;
        plate.pixelsPerUnitMultiplier = 1.35f;
        var caption = HubUi.Text(ribbon, "Caption", name, size, width / 2, (size + 27) / 2,
            width - 44, size + 10, color);
        caption.fontSizeMin = 18;
        caption.characterWidthAdjustment = 10;
    }

    private void Select(TalentNode node, RectTransform face)
    {
        if (_focus && _focus.parent == face)
        {
            return;
        }

        if (!_focus)
        {
            _focus = SagaMenu.Create(face, "TreeFocus");
            for (int i = 0; i < 2; i++)
            {
                var spark = SagaHud.Image(_focus, "Pointer", HubArt.Star);
                SagaHud.Place(spark.transform, i, .5f, 35, 45);
                spark.color = new Color32(255, 227, 119, 255);
                spark.transform.DOScale(.69f, .62f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(spark.gameObject);
            }
        }
        _focus.SetParent(face, false);
        SagaHud.Place(_focus, .5f, .5f, face.sizeDelta.x + 30, 60);
        face.DOKill();
        face.localScale = Vector3.one * .91f;
        face.DOScale(1, .2f).SetEase(Ease.OutBack).SetLink(face.gameObject);
        Describe(node);
    }

    private void Describe(TalentNode node)
    {
        var previous = _details.Find("Detail");
        if (previous)
        {
            previous.name = "Previous";
            previous.gameObject.SetActive(false);
            Destroy(previous.gameObject);
        }
        var card = SagaMenu.Place(SagaMenu.Create(_details, "Detail"));
        const float middle = 306;
        Medal(card, "Preview", node, middle, 149, 191);
        HubUi.Text(card, "TreeTitle", node.Known ? node.Name : DataBook.Text("TreeView.07", "Ещё закрыто"),
            58, middle, 294, 485, 84, Gold, true);

        string status = node.Active
            ? node.Count > 1 ? DataBook.Format("TreeView.08", $"В этой вылазке ×{node.Count}") : DataBook.Text("TreeView.09", "В этой вылазке")
            : node.Known ? DataBook.Text("TreeView.10", "Открыто ранее") : DataBook.Text("TreeView.11", "Неизвестно");
        if (node.Active && node.MaxRank > 1)
        {
            status = DataBook.Format("TreeView.22", $"В вылазке · Ур. {node.Rank}/{node.MaxRank}");
        }
        var plate = HubUi.Plate(card, "Status", node.Active ? 0 : 4, middle, 379, 455, 83);
        HubUi.Text(plate, "TreeStatus", status, 35, 227, 41, 394, 58, node.Active ? Mint : Cream);

        string effect = node.Effect;
        string description = node.Description;
        string footer = node.Warning ?? node.Duration;
        if (!node.Known)
        {
            effect = node.Path != HeroPath.None && node.Rank == 0
                ? DataBook.Text("TreeView.12", "Путь героя") : DataBook.Text("TreeView.13", "Новое умение");
            description = node.Path != HeroPath.None && node.Rank == 0
                ? DataBook.Text("TreeView.14", "Выбери этот путь перед пятым этажом, чтобы узнать его особенности.")
                : DataBook.Text("TreeView.15", "Выбери эту карту после боя. Тогда здесь появится её описание.");
            footer = DataBook.Text("TreeView.16", "Открытия сохраняются");
        }
        HubUi.Text(card, "TreeEffect", effect, 40, middle, 491, 513, 105, Mint, false, true);
        HubUi.Text(card, "TreeDescription", description, 35, middle, 624, 516, 158, Cream, false, true);
        HubUi.Text(card, "TreeFooter", footer ?? DataBook.Text("TreeView.17", "Нажми на точку в древе"),
            32, middle, 752, 506, 79, node.Warning == null ? Gold : HubUi.Ember, false, true);
        var group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = .55f;
        group.DOFade(1, .17f).SetLink(card.gameObject);
    }

    private void Close()
    {
        if (_closing)
        {
            return;
        }
        _closing = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
        _close?.Invoke();
    }
}
