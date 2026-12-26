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
    private HubGround _ground;
    private HubTour _tour;
    private RectTransform _page;
    private RectTransform _actor;
    private RectTransform _notice;
    private Transform _menu;
    private Action _back;
    private Action _depart;
    private (int x, int y) _position = (6, 2);
    private Sequence _steps;
    private bool _canRestoreMenu;
    private bool _closed;

    private bool IsArcher => BootStrap.GameInfoManager.PlayerClassNow == PlayerClasses.archer;

    public static HubView Show(Transform canvas, Action depart, Action back)
    {
        if (!Campaign.Unlocked)
        {
            return null;
        }
        var root = HubUi.Box(canvas, "Hub", 0, 0, Width, Height);
        SagaHud.Place(root, .5f, .5f, Width, Height);
        var view = root.gameObject.AddComponent<HubView>();
        view._back = back;
        view._depart = depart;
        view._ground = new HubGround(Fellowship.Recruited);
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
        HubUi.Art(root, "Hall", SagaArt.Slice("Tavern", 0, new Rect(0, 0, 1672, 941), 1672, 941),
            960, 540, Width, Height, false);
        view.OnRectTransformDimensionsChange();
        if (!BootStrap.GameInfoManager.HasRead("HubTour"))
        {
            view._tour = new HubTour(view.OpenMap, view.FinishTour);
        }
        view.OpenMap();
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

    private void Page(string heading, bool shop, Action refresh)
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
        if (shop)
        {
            HubUi.Art(_page, "Shade", null, 960, 540, Width, Height).color = new Color32(14, 6, 2, 141);
        }
        var wallet = HubUi.Plate(_page, "Wallet", 7, 308, 77, 578, 121);
        HubUi.Art(wallet, "Coin", HubArt.Coin, 61, 60, 62, 62);
        HubUi.Text(wallet, "Gold", Expedition.Gold.ToString(), 44, 149, 60, 114, 76, SagaMenu.Gold);
        HubUi.Action(wallet, "AddGold", 0, "+", 245, 60, 74, 74,
            () => HubMarket.Open(_page, false, refresh));
        HubUi.Art(wallet, "Gem", Allies.Gem, 332, 60, 62, 62);
        HubUi.Text(wallet, "Stones", Fellowship.Stones.ToString(), 44, 413, 60, 100, 76, HubUi.Frost);
        HubUi.Action(wallet, "AddGems", 0, "+", 509, 60, 74, 74,
            () => HubMarket.Open(_page, true, refresh));
        if (Fellowship.HasBone)
        {
            var bone = HubUi.Plate(_page, "BossBone", 6, 1372, 77, 96, 96);
            HubUi.Art(bone, "Bone", HubArt.BossBone, 48, 48, 73, 72);
            HubUi.Glint(bone, 68, 23);
        }

        HubBanner.Draw(_page, heading, shop, refresh);
        HubUi.Action(_page, "HubHelp", 6, "?", shop ? 1658 : 1490, 77, 108, 108, () => HubLesson.Replay(transform));
        if (shop)
        {
            HubUi.Cross(_page, "ShopBack", 1792, 77, OpenMap);
        }
        else
        {
            HubUi.Action(_page, "HubBack", 4, DataBook.Text("HubView.02", "В меню"), 1723, 77, 309, 111, () => Close(_back));
        }
    }

    private void FinishTour()
    {
        _tour = null;
        OpenMap();
    }

    private void OpenMap()
    {
        Page(HubBanner.Name, false, OpenMap);
        for (int x = 0; x < HubGround.Width; x++)
        {
            for (int y = 0; y < HubGround.Height; y++)
            {
                AddTile((x, y));
            }
        }
        for (int id = 0; id < HubGround.Names.Length; id++)
        {
            if (_ground.Exists(id))
            {
                PlaceBuilding(id);
            }
        }
        Traveler();
        MarkSteps();
        if (_tour == null)
        {
            Barrel(0);
            Barrel(HubGround.Width - 1);
            HubShop.Inventory(_page, null, Inspect, OpenMap);
            _notice = HubUi.Plate(_page, "Notice", 4, 960, 169, 980, 71);
            HubUi.Text(_notice, "Risk", DataBook.Text("HubView.09",
                "Без страховки при поражении потеряешь всё, что взял с собой."), 28, 490, 35, 854, 48, SagaMenu.Cream);
            if (BootStrap.GameInfoManager.Pack.Beer)
            {
                _notice.GetComponentInChildren<TMPro.TMP_Text>().text =
                    DataBook.Text("HubBeer.Active", "В следующем походе у героя будет два синих сердца.");
            }
            _actor.SetAsLastSibling();
        }
        else
        {
            _tour.Draw(_page);
        }
    }

    private void Traveler()
    {
        _actor = SagaMenu.Create(_page, "Traveler");
        SagaHud.Place(_actor, 0, 1, 180, 160);
        _actor.anchoredPosition = _tiles[_position].rectTransform.anchoredPosition;
        HubUi.Art(_actor, "Shadow", HubArt.Shadow, 90, 98, 133, 67, false);
        int tier = Expedition.Skin?.Tier ?? 0;
        var path = BootStrap.GameInfoManager.Pack.Journey.Passage?.Path ?? HeroPath.None;
        var (sprite, bow, grip) = IsArcher ? BowSkin.Outfit(path, tier)
            : (HubArt.Hero(path, false, tier), null, Vector2.zero);
        float actorWidth = 141 * sprite.rect.width / sprite.rect.height;
        float offset = (.5f - HubArt.FootX(path, IsArcher, tier)) * actorWidth;
        if (bow)
        {
            HubUi.Art(_actor, "Bow", bow, 90 + offset + grip.x * 141, 37 - grip.y * 141, 55, 141, false);
        }
        HubUi.Art(_actor, "Hero", sprite, 90 + offset, 37, actorWidth, 141).useSpriteMesh = bow;
        if (!IsArcher)
        {
            Vector3 hand = HubArt.AxeOffset(path, tier);
            HubUi.Art(_actor, "Axe", HubArt.Weapon(Expedition.Axe?.Tier ?? 0),
                90 + hand.x * 117, 62 - hand.y * 117, 63, 81, false);
        }
    }

    private void PlaceBuilding(int id)
    {
        bool seat = id >= HubGround.Seats;
        bool large = id < HubGround.Supplies;
        bool gate = id == HubGround.Gate;
        bool temple = id == HubGround.Shrine;
        var pos = HubGround.Center(id);
        float width = seat ? 153 : large || temple ? 289 : 217;
        float height = seat ? 135 : large ? 264 : 136;
        var rect = HubUi.Box(_page, HubGround.Names[id], pos.x, pos.y - (large ? 22 : seat ? 24 : 20), width, height);
        HubUi.Bind(rect, () => Visit(id));
        HubUi.Art(rect, "Shadow", HubArt.Shadow, width / 2, height * .9f, width * 1.15f, height * .49f, false);
        bool plot = !seat && !gate && !HubConstruction.Built(BootStrap.GameInfoManager.Pack, id);
        var sprite = plot ? HubConstruction.Scaffold(id) : temple ? TempleView.Icon : seat ? Fellowship.Portrait(id - HubGround.Seats) :
            HubArt.Stall(id switch { HubGround.Armor => 1, HubGround.Forge => 0, _ => id });
        float size = seat ? 111 : large ? plot ? 259 : 304 : plot ? 157 : temple ? 199 : 172;
        HubUi.Art(rect, "Stall", sprite, width / 2, height * .43f, size, size);

        int tone = id switch { HubGround.Shrine => 4, HubGround.Forge => 1, HubGround.Armor => 2, HubGround.Supplies => 3, _ => 0 };
        float signWidth = seat ? 181 : temple ? 344 : large ? 276 : 235;
        float signHeight = seat ? 54 : large ? 67 : 61;
        var sign = HubUi.Plate(rect, "Sign", tone, width / 2, height * .98f, signWidth, signHeight);
        HubUi.Text(sign, "Caption", HubGround.Title(id), seat ? 27 : 33,
            signWidth / 2, signHeight / 2, signWidth * .82f, signHeight * .74f, HubUi.Pale);
        // The bottom of the wooden sign extends beyond the footprint button.
        sign.GetComponent<Image>().raycastTarget = true;
        var focus = SagaFocus.Create(sign);
        if (seat && Fellowship.Selected == id - HubGround.Seats)
        {
            focus.color = HubUi.Mint;
            HubUi.Glint(rect, width * .8f, 19);
        }
        else if (gate)
        {
            HubUi.Glint(rect, width * .62f, 42);
        }
    }

    private void AddTile((int x, int y) cell)
    {
        int spot = _ground.Occupant(cell);
        var pos = HubGround.Point(cell);
        var tile = HubUi.Art(_page, $"Tile-{cell.x}-{cell.y}", SagaArt.Item(0),
            pos.x, pos.y, 161, 93, false);
        _tiles[cell] = tile;
        tile.gameObject.AddComponent<HubHex>();
        if (spot >= 0)
        {
            tile.color = new Color32(171, 137, 106, 255);
            HubUi.Bind(tile.rectTransform, () => Visit(spot));
        }
        else
        {
            HubUi.Bind(tile.rectTransform, () => Walk(cell), false);
            HubUi.Art(tile.transform, "Mark", HubArt.Star, 80, 46, 29, 29);
        }
    }

    private void MarkSteps()
    {
        foreach (var tile in _tiles)
        {
            if (!_ground.CanEnter(tile.Key))
            {
                continue;
            }
            int steps = FlatHexGrid.Distance(tile.Key, _position);
            tile.Value.color = steps switch
            {
                0 => Color.white,
                1 => new Color32(130, 255, 232, 255),
                _ => new Color32(242, 218, 191, 255)
            };
            tile.Value.transform.Find("Mark").gameObject.SetActive(steps == 1);
        }
        for (int id = 0; id < HubGround.Names.Length; id++)
        {
            if (_ground.Exists(id))
            {
                bool near = _ground.Near(_position, id);
                bool selected = id >= HubGround.Seats && Fellowship.Selected == id - HubGround.Seats;
                _page.Find(HubGround.Names[id] + "/Sign/FocusFrame").gameObject.SetActive(near || selected);
            }
        }
    }

    private void Walk((int x, int y) target, Action enter = null)
    {
        if (_steps != null || _position == target || !_ground.CanEnter(target))
        {
            return;
        }
        var walk = DOTween.Sequence().SetLink(_page.gameObject, LinkBehaviour.KillOnDisable);
        var start = _position;
        while (start != target)
        {
            var next = _ground.Step(start, target);
            if (!next.HasValue)
            {
                walk.Kill();
                return;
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
        // Dismissing the guide or unpacking a slot would destroy this page mid-route.
        var blocker = HubUi.Art(_page, "Walking", null, 960, 540, Width, Height);
        blocker.color = Color.clear;
        blocker.raycastTarget = true;
        _steps = walk.OnComplete(() =>
        {
            _steps = null;
            blocker.gameObject.SetActive(false);
            Destroy(blocker.gameObject);
            _tour?.Next();
            if (enter != null)
            {
                enter();
                return;
            }
            Arrived();
        });
    }

    private void Arrived()
    {
        if (_tour != null)
        {
            OpenMap();
            return;
        }
        var message = _notice.GetComponentInChildren<TMPro.TMP_Text>();
        message.color = SagaMenu.Cream;
        if (_position.y == HubGround.Height - 1 && (_position.x == 0 || _position.x == HubGround.Width - 1))
        {
            message.text = DataBook.Text("HubBeer.Near", "Пиво из бочки даёт два синих сердца на следующую вылазку.");
            return;
        }
        message.text = DataBook.Text("HubView.10", "Нажми на здание. Герой сам подойдёт к нему.");
        for (int id = 0; id < HubGround.Names.Length; id++)
        {
            if (_ground.Near(_position, id))
            {
                message.text = DataBook.Format("HubView.11", $"Нажми на вывеску «{HubGround.Title(id)}»");
                break;
            }
        }
    }

    private void Barrel(int x)
    {
        bool left = x == 0;
        var tap = HubUi.Box(_page, left ? "BarrelLeft" : "BarrelRight", left ? 141 : 1779, 210, 192, 128);
        var mug = HubUi.Art(tap, "Mug", HubUi.Symbol(0), left ? 48 : 144, 71, 74, 74);
        if (!BootStrap.GameInfoManager.Pack.Beer)
        {
            HubUi.Glint(mug.transform, 56, 9);
        }
        HubUi.Bind(tap, () =>
        {
            var target = (x, HubGround.Height - 1);
            if (_position == target)
            {
                Drink();
            }
            else
            {
                Walk(target, Drink);
            }
        });
    }

    private void Drink()
    {
        var pack = BootStrap.GameInfoManager.Pack;
        if (pack.Beer)
        {
            _notice.GetComponentInChildren<TMPro.TMP_Text>().text =
                DataBook.Text("HubBeer.Full", "Герой уже выпил пиво. Второй кружки до похода не будет.");
            return;
        }
        pack.Beer = true;
        Expedition.Save();
        BootStrap.MusicManager.PlaySound("Pickup");
        OpenMap();
        var message = _notice.GetComponentInChildren<TMPro.TMP_Text>();
        message.text = DataBook.Text("HubBeer.Drink", "Вы выпили пиво! +2 синих сердца на следующую вылазку.");
        message.color = HubUi.Frost;
        _notice.DOScale(1, .34f).From(.85f).SetEase(Ease.OutBack).SetLink(_notice.gameObject);
    }

    private void Visit(int id, GearItem preferred = null)
    {
        if (_steps != null)
        {
            return;
        }
        if (!_ground.Near(_position, id))
        {
            var door = _tour?.Entrance ?? _ground.Door(_position, id);
            if (!door.HasValue)
            {
                return;
            }
            if (_tour == null)
            {
                _notice.GetComponentInChildren<TMPro.TMP_Text>().text =
                    DataBook.Text("HubView.12", "Герой идёт к цели…");
            }
            // The tour ends at the gate. Its final acknowledgement never launches a run.
            Walk(door.Value, _tour != null && id == HubGround.Gate ? null : () => Visit(id, preferred));
            return;
        }

        if (id == HubGround.Gate)
        {
            Arrived();
            var dialog = HubUi.Dialog(_page, "DepartPrompt");
            HubUi.Text(dialog, "Question", DataBook.Text("HubGate.Question", "Вы готовы начать поход?"),
                53, 485, 169, 813, 132, SagaMenu.Cream, wrap: true);
            HubUi.Action(dialog, "ConfirmDepart", 0, DataBook.Text("HubTour.18", "Да"),
                295, 341, 336, 125, () => Close(_depart));
            HubUi.Action(dialog, "CancelDepart", 7, DataBook.Text("HubGate.No", "Нет"),
                675, 341, 336, 125, () => HubUi.Dismiss(dialog));
        }
        else if (_tour == null && id < HubGround.Seats && !HubConstruction.Built(BootStrap.GameInfoManager.Pack, id))
        {
            void Return() => Visit(id, preferred);
            Page(HubGround.Title(id), true, Return);
            HubConstruction.Draw(_page, id, Return);
        }
        else if (id == HubGround.Shrine)
        {
            OpenTemple();
        }
        else if (id >= HubGround.Seats)
        {
            CompanionPanel.Show(transform, id - HubGround.Seats, OpenMap);
        }
        else
        {
            GearKind kind = id switch
            {
                HubGround.Armor => GearKind.Skin,
                HubGround.Forge => GearKind.Axe,
                _ => GearKind.Insurance
            };
            OpenShop(preferred ?? Expedition.Catalog.First(item => item.Kind == kind));
        }
    }

    // The equipment bar must not provide a back door into a distant shop.
    private void Inspect(GearItem item)
    {
        if (_steps != null)
        {
            return;
        }
        if (item.Kind == GearKind.Slot)
        {
            OpenShop(item);
            return;
        }
        int id = item.Kind switch
        {
            GearKind.Skin => HubGround.Armor,
            GearKind.Axe => HubGround.Forge,
            _ => HubGround.Supplies
        };
        if (_page.name == "Counter")
        {
            OpenMap();
        }
        Visit(id, item);
    }

    private void OpenTemple()
    {
        Page(HubGround.Title(HubGround.Shrine), true, OpenTemple);
        TempleView.Draw(_page, () =>
        {
            OpenMap();
            TempleView.Celebrate(_page, OpenTemple);
        });
    }

    private void OpenShop(GearItem item)
    {
        _tour?.Next();
        Page(HubShop.Title(item), true, () => OpenShop(item));
        HubShop.Draw(_page, item, OpenShop, _tour);
        if (_tour == null)
        {
            HubShop.Inventory(_page, item, Inspect, OpenMap);
        }
        else
        {
            _tour.Draw(_page);
        }
    }
}
