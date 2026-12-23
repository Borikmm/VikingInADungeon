using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public sealed class HubView : MonoBehaviour
{
    private const float Width = 1920;
    private const float Height = 1080;
    private readonly Dictionary<(int x, int y), Image> _tiles = new();
    private readonly FlatHexGrid _grid = new(7, 5, 0);
    private RectTransform _page;
    private RectTransform _actor;
    private Transform _menu;
    private Action _back;
    private Action _depart;
    private (int x, int y) _position = (3, 2);
    private Sequence _steps;
    private bool _canRestoreMenu;
    private bool _closed;
    private bool IsArcher => BootStrap.GameInfoManager.PlayerClassNow == PlayerClasses.archer;

    public static HubView Show(Transform canvas, Action depart, Action back)
    {
        var root = HubUi.Box(canvas, "Hub", 0, 0, Width, Height);
        SagaHud.Place(root, .5f, .5f, Width, Height);
        var view = root.gameObject.AddComponent<HubView>();
        view._back = back;
        view._depart = depart;
        view._menu = canvas.Find("Buttons");
        view._canRestoreMenu = view._menu && view._menu.gameObject.activeSelf;
        if (view._canRestoreMenu)
        {
            view._menu.gameObject.SetActive(false);
        }

        // Fill the margins too when the editor preview has a different aspect ratio.
        var shade = HubUi.Art(root, "Margins", null, 960, 540, Width * 3, Height * 3, false);
        shade.color = new Color32(2, 14, 14, 255);
        shade.raycastTarget = true;
        HubUi.Art(root, "Hall", SagaArt.Background(false), 960, 540, Width, Height, false);
        view.OnRectTransformDimensionsChange();
        view.OpenMap();
        HubLesson.Show(root);
        return view;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (transform.parent is RectTransform canvas && canvas.rect.width > 0 && canvas.rect.height > 0)
        {
            transform.localScale = Vector3.one * Mathf.Min(canvas.rect.width / Width, canvas.rect.height / Height);
        }
    }

    private void Close(Action next)
    {
        if (_closed)
        {
            return;
        }
        _closed = true;
        if (_menu && _canRestoreMenu)
        {
            _menu.gameObject.SetActive(true);
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
        next?.Invoke();
    }

    private void Page(string heading, bool shop)
    {
        _steps?.Kill();
        _steps = null;
        _tiles.Clear();
        if (_page)
        {
            _page.gameObject.SetActive(false);
            Destroy(_page.gameObject);
        }

        _page = HubUi.Box(transform, shop ? "Counter" : "Square", 960, 540, Width, Height);
        var wallet = HubUi.Plate(_page, "Wallet", 7, 269, 77, 410, 121);
        HubUi.Art(wallet, "Coin", HubArt.Coin, 85, 60, 84, 84);
        HubUi.Text(wallet, "Gold", Expedition.Gold.ToString(), 52, 248, 60, 220, 76, SagaMenu.Gold);
        HubUi.Art(_page, "Banner", SagaArt.Trim(shop ? 1 : 0), 960, 75, 858, 136, false);
        HubUi.Text(_page, "Heading", heading, 72, 960, 75, 534, 90, SagaMenu.Cream, true);
        HubUi.Action(_page, "HubHelp", 6, "?", 1470, 77, 108, 108, () => HubLesson.Replay(transform));
        if (shop)
        {
            HubUi.Action(_page, "ShopBack", 4, DataBook.Text("HubView.01", "В хаб"), 1700, 77, 309, 111, OpenMap);
        }
        else
        {
            HubUi.Action(_page, "HubBack", 4, DataBook.Text("HubView.02", "В меню"), 1700, 77, 309, 111, () => Close(_back));
        }
    }

    private void OpenMap()
    {
        Page(DataBook.Text("HubView.03", "Хаб"), false);
        if (_position.y < 4)
        {
            HubUi.Text(_page, "Hint", DataBook.Text("HubView.04", "Нажми на лавку или клетку"), 34, 960, 169, 862, 55, SagaMenu.Cream);
        }
        for (int x = 0; x < 7; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                AddTile((x, y));
            }
        }
        _actor = SagaMenu.Create(_page, "Traveler");
        SagaHud.Place(_actor, 0, 1, 180, 160);
        _actor.anchoredPosition = _tiles[_position].rectTransform.anchoredPosition;
        HubUi.Art(_actor, "Shadow", HubArt.Shadow, 90, 106, 133, 67, false);
        int tier = Expedition.Skin?.Tier ?? 0;
        var (sprite, bow, grip) = IsArcher ? BowSkin.Outfit(HeroPath.None, tier)
            : (HubArt.Hero(HeroPath.None, false, tier), null, Vector2.zero);
        float actorWidth = 141 * sprite.rect.width / sprite.rect.height;
        float offset = (.5f - HubArt.FootX(HeroPath.None, IsArcher, tier)) * actorWidth;
        if (bow)
        {
            HubUi.Art(_actor, "Bow", bow, 90 + offset + grip.x * 141, 45 - grip.y * 141, 55, 141, false);
        }
        HubUi.Art(_actor, "Hero", sprite, 90 + offset, 45, actorWidth, 141).useSpriteMesh = bow;
        if (!IsArcher)
        {
            Vector3 hand = HubArt.AxeOffset(HeroPath.None, tier);
            HubUi.Art(_actor, "Axe", HubArt.Weapon(Expedition.Axe?.Tier ?? 0),
                90 + hand.x * 117, 70 - hand.y * 117, 63, 81, false);
        }
        MarkSteps();
        Stall(0, 305, 269, 1, "Shop-Axe", DataBook.Text("HubView.05", "Кузница"), () => OpenShop(First(GearKind.Axe)));
        Stall(1, 1615, 269, 2, "Shop-Skin", DataBook.Text("HubView.06", "Доспехи"), () => OpenShop(First(GearKind.Skin)));
        Stall(2, 305, 593, 3, "Shop-Potions", DataBook.Text("HubView.07", "Припасы"), () => OpenShop(First(GearKind.Insurance)));
        Stall(3, 1615, 593, 0, "HubDepart", DataBook.Text("HubView.08", "В подземелье"), () => Close(_depart));
        HubUi.Text(_page, "Risk", DataBook.Text("HubView.09", "Без страховки при поражении потеряешь всё, что взял с собой."),
            31, 960, 817, 1320, 52, SagaMenu.Cream);
        HubShop.Inventory(_page, null, OpenShop, OpenMap);
    }

    private static GearItem First(GearKind kind) => Expedition.Catalog.First(item => item.Kind == kind);

    private void Stall(int icon, float x, float y, int tone, string name, string title,
        UnityEngine.Events.UnityAction click)
    {
        var rect = HubUi.Box(_page, name, x, y + 27, 384, 318);
        HubUi.Bind(rect, click);
        HubUi.Art(rect, "Shadow", HubArt.Shadow, 192, 242, 368, 120, false);
        HubUi.Art(rect, "Stall", HubArt.Stall(icon), 192, 126, 256, 248);
        var sign = HubUi.Plate(rect, "Sign", tone, 192, 268, 380, 99);
        HubUi.Text(sign, "Caption", title, 39, 190, 49, 319, 74, HubUi.Pale);
        if (icon == 3)
        {
            SagaFocus.Create(sign);
        }
        HubUi.Glint(rect, 235, 87);
    }

    private void AddTile((int x, int y) cell)
    {
        var tile = HubUi.Art(_page, $"Tile-{cell.x}-{cell.y}", SagaArt.Item(0),
            582 + cell.x * 126, 710 - cell.y * 102 - (cell.x & 1) * 51, 171, 104, false);
        _tiles[cell] = tile;
        tile.gameObject.AddComponent<HubHex>();
        HubUi.Bind(tile.rectTransform, () => Walk(cell), false);
        HubUi.Art(tile.transform, "Mark", HubArt.Star, 85, 52, 29, 29);
    }

    private void MarkSteps()
    {
        foreach (var tile in _tiles)
        {
            int steps = FlatHexGrid.Distance(tile.Key, _position);
            tile.Value.color = steps switch
            {
                0 => Color.white,
                1 => new Color32(130, 255, 232, 255),
                _ => new Color32(222, 219, 211, 255)
            };
            tile.Value.transform.Find("Mark").gameObject.SetActive(steps == 1);
        }
    }

    private void Walk((int x, int y) target)
    {
        if (_steps != null || _position == target)
        {
            return;
        }
        var hint = _page.Find("Hint");
        if (hint)
        {
            hint.gameObject.SetActive(target.y < 4 && _position.y < 4);
        }
        var walk = DOTween.Sequence().SetLink(_page.gameObject);
        var start = _position;
        while (start != target)
        {
            var next = _grid.FirstStep(start, target, _ => true);
            if (!next.HasValue)
            {
                break;
            }
            start = next.Value;
            var point = _tiles[next.Value].rectTransform.anchoredPosition;
            walk.AppendCallback(() => BootStrap.MusicManager.PlaySound("Step"));
            walk.Append(_actor.DOJumpAnchorPos(point, 11, 1, .155f).SetEase(Ease.Linear));
            walk.AppendCallback(() =>
            {
                _position = next.Value;
                MarkSteps();
            });
        }
        _steps = walk.OnComplete(() => _steps = null);
    }

    private void OpenShop(GearItem item)
    {
        Page(HubShop.Title(item), true);
        HubShop.Draw(_page, item, OpenShop);
        HubShop.Inventory(_page, item, OpenShop, OpenMap);
    }
}
