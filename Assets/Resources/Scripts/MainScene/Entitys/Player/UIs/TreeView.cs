using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static AshArt;

internal sealed class TreeView : MonoBehaviour
{
    private enum Section { Paths, Shared, Boosts, Run }

    private RectTransform _layout;
    private RectTransform _page;
    private RectTransform _map;
    private RectTransform _details;
    private List<TreeEntry> _entries;
    private TreeEntry[] _paths;
    private TreeEntry _path;
    private TreeEntry _selected;
    private readonly Dictionary<TreeEntry, Action<bool>> _highlight = new();
    private Section _section;
    private Action _close;
    private Button _back;

    public static void Show(Transform canvas, Player player, Action close)
    {
        var window = SagaMenu.Place(SagaMenu.Create(canvas, "TreeWindow"));
        SagaMenu.Art(window, null, true).color = new Color32(1, 13, 16, 255);
        var view = window.gameObject.AddComponent<TreeView>();
        view._close = close;
        view.Build(TalentTree.For(player));
    }

    private void Build(IReadOnlyList<TalentNode> nodes)
    {
        _entries = TreeEntry.Group(nodes);
        _paths = _entries.Where(n => n.IsBranch).ToArray();
        _path = _paths.FirstOrDefault(b => b.Shown.Active) ?? _paths.FirstOrDefault(b => b.Shown.Known) ?? _paths[0];
        _layout = HubUi.Box(transform, "TreeLayout", 0, 0, 1600, 900);
        _layout.anchorMin = _layout.anchorMax = Vector2.one * .5f;
        OnRectTransformDimensionsChange();

        HubUi.Art(_layout, "Hall", SagaArt.Background(false), 800, 450, 1600, 900, false);
        Part(_layout, "field/veil", 800, 450, 1600, 900);
        Part(_layout, "ornament/title", 525, 59, 158, 36);
        Part(_layout, "ornament/title", 1075, 59, 158, 36, true);
        HubUi.Text(_layout, "Title", DataBook.Text("TreeView.01", "Древо умений"),
            62, 800, 59, 384, 95, Cream, true);
        var back = Plate(_layout, "TreeClose", 146.5f, 59, 221, 73);
        Part(back, "glyph/back-gold", 48, 36, 34, 34);
        Label(back, "Caption", DataBook.Text("TreeView.02", "Назад"), 30, 133, 36, 115, 52, Cream);
        _back = TreeTouch.Bind(back, Close);

        int discovered = nodes.Count(n => n.Known && n.ParentId != null);
        var progress = Plate(_layout, "TreeProgress", 1398.5f, 59, 331, 82);
        Part(progress, "glyph/tree", 51, 41, 59, 59);
        Label(progress, "Counter", DataBook.Format("TreeView.03", $"Открыто {discovered} / {nodes.Count - 1}"),
            25, 197, 33, 225, 40, Cream);
        Part(progress, "badge/progress-track", 197, 57, 207, 11);
        float fill = 205f * discovered / (nodes.Count - 1);
        if (fill > 0)
        {
            Part(progress, "badge/progress-fill", 94.5f + fill / 2, 57, fill, 9);
        }
        TreeTouch.Bind(progress, () => Select(_entries[0]));
        Part(_layout, "field/background", 551, 487, 1038, 558);
        _details = HubUi.Box(_layout, "TreeCard", 1325, 494, 478, 742);
        Part(_details, "panel/background", 239, 371, 478, 742);
        foreach (bool right in new[] { false, true })
        {
            foreach (bool bottom in new[] { false, true })
            {
                Part(_details, "panel/corner", right ? 445 : 33, bottom ? 711.5f : 30.5f, 54, 49, right, bottom);
            }
        }
        Open(Section.Paths);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_layout)
        {
            var size = ((RectTransform)transform).rect.size;
            _layout.localScale = Vector3.one * Mathf.Min(size.x / 1600, size.y / 900);
        }
    }

    // The owner suspends navigation on the board. Keep keyboard focus inside this modal only.
    private void Update()
    {
        var keys = Keyboard.current;
        var events = EventSystem.current;
        if (!events || keys == null || Time.timeScale <= 0)
        {
            return;
        }
        var current = events.currentSelectedGameObject?.GetComponent<Button>();
        if (keys.enterKey.wasPressedThisFrame && current && current.transform.IsChildOf(transform))
        {
            current.OnSubmit(new BaseEventData(events));
            return;
        }
        var direction = keys.rightArrowKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame ? Vector3.right
            : keys.leftArrowKey.wasPressedThisFrame ? Vector3.left : keys.upArrowKey.wasPressedThisFrame ? Vector3.up
            : keys.downArrowKey.wasPressedThisFrame ? Vector3.down : Vector3.zero;
        if (direction == Vector3.zero)
        {
            return;
        }
        if (!current || !current.transform.IsChildOf(transform))
        {
            _back.Select();
            return;
        }

        // Ignore controls behind the overlay, including the still active inspection buttons.
        Button next = null;
        float best = 0;
        foreach (var candidate in GetComponentsInChildren<Button>())
        {
            if (candidate == current || !candidate.IsInteractable())
            {
                continue;
            }
            Vector3 offset = candidate.transform.position - current.transform.position;
            float score = Vector3.Dot(direction, offset) / Mathf.Max(.001f, offset.sqrMagnitude);
            if (score > best)
            {
                best = score;
                next = candidate;
            }
        }
        if (next)
        {
            next.Select();
        }
    }

    private static RectTransform Plate(Transform parent, string id, float x, float y, float w, float h,
        string fill = "button/teal", string rim = "gold")
    {
        var rect = HubUi.Box(parent, id, x, y, w, h);
        Part(rect, fill, w / 2, h / 2, w, h);
        Part(rect, "button/rim-" + rim, w / 2, h / 2, w, h);
        return rect;
    }

    private void Open(Section section)
    {
        if (_page)
        {
            _page.gameObject.SetActive(false);
            Destroy(_page.gameObject);
        }
        _section = section;
        _selected = null;
        _highlight.Clear();
        _page = SagaMenu.Place(SagaMenu.Create(_layout, "Page"));
        _map = HubUi.Box(_page, "Branches", 553, 489, 1030, 550);
        Tab(Section.Paths, "TreePaths", "paths", DataBook.Text("TreeView.Paths", "Таланты пути"), 36, 282.19f);
        Tab(Section.Shared, "TreeShared", "shared", DataBook.Text("TreeView.20", "Общие"), 331.19f, 199.97f);
        Tab(Section.Boosts, "TreeCommon", "boosts", DataBook.Text("TreeView.Boosts", "Усиления"), 544.16f, 222.2f);
        Tab(Section.Run, "TreeRun", "active", DataBook.Text("TreeView.Active", "В вылазке"), 779.36f, 286.64f);

        float width = 1043f / _paths.Length - 13;
        for (int i = 0; i < _paths.Length; i++)
        {
            var entry = _paths[i];
            var node = entry.Shown;
            bool chosen = entry == _path && section == Section.Paths;
            string face = "path/" + Tone(node) + (chosen ? "-selected" : "-idle");
            var tab = Plate(_page, "TreeNode-" + node.Id, 36 + width / 2 + i * (width + 13),
                821.5f, width, 87, face, chosen ? "selected" : "gold");
            Icon(tab, node, width / 2 - 99, 43.5f, 58, true);
            Label(tab, "Name", DisplayName(node), 30, width / 2 + 19, 43.5f, 175, 55, Cream);
            if (node.Active)
            {
                Check(tab, width - 36, 43.5f);
            }
            TreeTouch.Bind(tab, () =>
            {
                _path = entry;
                Open(Section.Paths);
            });
        }

        var entries = _entries.Where(n => section switch
        {
            Section.Paths => !n.IsBranch && n.Shown.Path == _path.Shown.Path,
            Section.Shared => n.Shown.Path == HeroPath.None && n.Shown.MaxRank > 0,
            Section.Boosts => n.IsBoost,
            _ => n.InRun
        }).ToArray();

        if (section == Section.Paths)
        {
            Landscape(entries);
            Select(_path);
        }
        else
        {
            Collection(entries);
            Select(entries.FirstOrDefault(n => n.Shown.Active) ?? entries.FirstOrDefault() ?? _entries[0]);
        }
    }

    private void Tab(Section section, string id, string glyph, string title, float left, float width)
    {
        bool selected = section == _section;
        bool run = section == Section.Run;
        var tab = Plate(_page, id, left + width / 2, 160, width, 74,
            selected ? "button/amber" : "button/teal", selected ? "amber" : "gold");
        Part(tab, "glyph/" + glyph + (selected ? "-dark" : "-gold"), 43, 37, 36, 36);
        Label(tab, "Caption", title, 26, width / 2 + (run ? 0 : 20), 37, width - (run ? 116 : 81),
            52, selected ? Ink : Cream);
        if (run)
        {
            Part(tab, "badge/counter", width - 42, 37, 42, 36);
            Label(tab, "Count", _entries.Count(e => e.InRun).ToString(), 22, width - 42, 37, 35, 29, Gold);
        }
        TreeTouch.Bind(tab, () => Open(section));
    }

    private static string DisplayName(TalentNode node) => node.Known
        ? node.Name : DataBook.Text("TreeView.Locked", "Закрыто");

    private static string Tone(TalentNode node) => !node.Known ? "sealed" : node.Path switch
    {
        HeroPath.Berserker => "red",
        HeroPath.Guardian => "blue",
        HeroPath.Thrower => "green",
        HeroPath.Sniper => "indigo",
        _ => "pine"
    };

    private void Landscape(TreeEntry[] entries)
    {
        Part(_map, "tree/wood", 515, 275, 1030, 550);
        if (!TreeBranches.TryDraw(_map, entries, out var positions))
        {
            Collection(entries);
            return;
        }
        var path = _path.Shown;
        var medal = HubUi.Box(_map, "TreePortrait", 515, 250, 147, 135);
        Part(medal, "portrait/halo", 73.5f, 67.5f, 242, 242);
        Part(medal, "portrait/band", 73.5f, 67.5f, 154, 154);
        Icon(medal, path, 73.5f, 67.5f, 135, true);
        var name = Part(medal, "name/path-" + Tone(path), 73.5f, 137, 171, 45);
        name.raycastTarget = true;
        Label(medal, "PathName", DisplayName(path), 24, 73.5f, 137, 147, 38, Cream);
        TreeTouch.Bind(medal, () => Select(_path));
        for (int i = 0; i < entries.Length; i++)
        {
            Node(_map, entries[i], positions[i].x, positions[i].y, "orb", 98);
        }
    }

    private void Collection(TreeEntry[] entries)
    {
        int count = entries.Length;
        if (count == 0)
        {
            Part(_map, "glyph/active-gold", 515, 176, 79, 79);
            Label(_map, "Empty", DataBook.Text("TreeView.Empty", "Пока нет талантов"), 36, 515, 260, 470, 76, Cream);
            var button = Part(_map, "button/empty-return", 515, 359, 203, 65);
            button.name = "TreeToPaths";
            Label(button.transform, "Caption", DataBook.Text("TreeView.ToPaths", "К путям"), 27, 101.5f, 32.5f, 180, 51, Ink);
            TreeTouch.Bind(button.rectTransform, () => Open(Section.Paths));
            return;
        }

        int columns = count > 6 ? 4 : count > 4 ? 3 : count;
        int rows = (count + columns - 1) / columns;
        var area = TreeScroll.Create(_map, rows);
        float step = Mathf.Min(215, 497f / Mathf.Min(rows, 4));
        for (int i = 0; i < count; i++)
        {
            int row = i / columns;
            int rowSize = Mathf.Min(columns, count - row * columns);
            float x = 508 + (i % columns - (rowSize - 1) * .5f) * 1016f / columns;
            float y = 248.5f + (row - (Mathf.Min(4, rows) - 1) * .5f) * step - (rows > 2 ? 21 : 15);
            Node(area, entries[i], x, y, count > 8 ? "small" : "socket", count > 8 ? 70 : 100);
        }
    }

    private void Node(RectTransform parent, TreeEntry entry, float x, float y, string shape, int size)
    {
        var node = entry.Shown;
        bool small = shape == "small";
        var face = HubUi.Box(parent, "TreeNode-" + node.Id, x, y, size, size);
        float mid = size / 2f;
        var glow = Part(face, "orb/glow", mid, mid, size * 1.5f, size * 1.5f);
        var left = Part(face, "orb/pointer", -size * .1f, mid, size * .16f, size * .26f);
        var right = Part(face, "orb/pointer", size * 1.1f, mid, size * .16f, size * .26f, true);
        string state = node.Active ? "active" : node.Known ? "known" : "locked";
        Medal(face, node, shape, state, mid, mid, size);
        if (node.Active)
        {
            Check(face, size - 11, 10, small ? 27 : 34);
        }
        float h = small ? 26 : 32;
        float w = Mathf.Clamp(DisplayName(node).Length * (small ? 11 : 13) + 35, 111, shape == "orb" ? 197 : 239);
        string plate = shape == "orb" ? "name/standard" : "name/grid";
        var ribbon = Part(face, plate, mid, size + 6 + h / 2, w, h);
        ribbon.name = "Name";
        ribbon.raycastTarget = true;
        var label = Label(ribbon.transform, "Caption", DisplayName(node), small ? 19 : 22, w / 2, h / 2, w - 16, h, Cream);
        if (node.Known && node.Legacy)
        {
            Label(face, "Rank", node.LegacyLabel, 21, mid, size + h + 18, 123, 25, Gold);
        }
        else if (node.Known && entry.Limit > 1)
        {
            for (int i = 0; i < entry.Limit; i++)
            {
                Part(face, i < entry.Rank ? "rank/filled" : "rank/empty",
                    mid + (i - (entry.Limit - 1) * .5f) * (small ? 16 : 19),
                    size + h + (small ? 16 : 21), small ? 16 : 21, small ? 16 : 21);
            }
        }
        else if (node.Active && entry.IsBoost)
        {
            Label(face, "Count", "×" + node.Count, 19, mid, size + h + 18, 110, 22, Mint);
        }
        var fill = face.Find(shape + "_face-" + state).GetComponent<Image>();
        var ring = face.Find(shape + "_ring-" + state).GetComponent<Image>();
        _highlight.Add(entry, selected =>
        {
            glow.enabled = left.enabled = right.enabled = selected;
            fill.sprite = Get(shape + "/face-" + (selected ? "selected" : state));
            ring.sprite = Get(shape + "/ring-" + (selected ? "selected" : state));
            ribbon.sprite = Get(selected ? "name/selected" : plate);
            label.color = selected ? Gold : node.Known ? Cream : new Color32(180, 195, 216, 255);
        });
        _highlight[entry](false);
        TreeTouch.Bind(face, () => Select(entry));
    }

    private void Select(TreeEntry entry, TalentNode rank = null)
    {
        if (_selected != null && _highlight.TryGetValue(_selected, out var old))
        {
            old(false);
        }
        _selected = entry;
        if (_highlight.TryGetValue(entry, out var mark))
        {
            mark(true);
        }
        TreeDetail.Show(_details, entry, rank ?? entry.Shown, node => Select(entry, node));
    }

    private void Close()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
        _close?.Invoke();
    }
}
