using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ExpeditionBar : MonoBehaviour
{
    private Player _hero;
    private Transform _canvas;
    private TMP_Text _wallet;
    private TMP_Text _result;
    private TMP_Text _hubHint;
    private Image _aim;
    private Image _weapon;
    private int _shownGold = -1;
    private int _startGold;
    private readonly List<Image> _slots = new();
    private bool _throwing;
    private bool _hadGear;

    internal static ExpeditionBar Create(MSManager game, Player hero, GameObject result)
    {
        Transform canvas = result.transform.parent;
        var plate = SagaHud.Image(canvas, "Supplies", SagaArt.Plate(4));
        SagaHud.Place(plate.transform, 0, 0, 297, 101, 165, 205);
        var bar = plate.gameObject.AddComponent<ExpeditionBar>();
        bar._canvas = canvas;
        bar._hero = hero;
        bar._startGold = Mathf.Min(Expedition.Gold, BootStrap.GameInfoManager.Pack.Journey.StartingGold);
        bar._hadGear = Expedition.Skin != null || Expedition.Axe != null || Expedition.Bag.Count > 0;
        plate.transform.SetAsFirstSibling();
        var coin = SagaHud.Image(plate.transform, "Coin", HubArt.Coin);
        coin.preserveAspect = true;
        SagaHud.Place(coin.transform, .5f, .5f, 60, 60, -104);
        bar._wallet = Caption(plate.transform, "", 39, 130, 55, -9, 0);
        bar._wallet.color = SagaMenu.Gold;
        var weapon = SagaHud.Image(plate.transform, "Weapon", HubArt.Weapon(Expedition.Axe?.Tier ?? 0, hero is PlayerArcher));
        bar._weapon = weapon;
        weapon.preserveAspect = true;
        SagaHud.Place(weapon.transform, .5f, .5f, 66, 66, 98);
        for (int i = 0; i < Expedition.Slots; i++)
        {
            int index = i;
            var slot = SagaHud.Image(plate.transform, "Supply" + i, null);
            slot.preserveAspect = true;
            slot.raycastTarget = true;
            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = slot;
            button.onClick.AddListener(() => bar.Select(index));
            SagaHud.Place(slot.transform, .5f, .5f, 91, 91, (i - (Expedition.Slots - 1) * .5f) * 98, -108);
            bar._slots.Add(slot);
        }
        bar.UpdateBag();

        Transform panel = result.transform;
        SagaHud.Place(panel.Find("Button"), .5f, .5f, 358, 111, -191, -253);
        SagaHud.Place(panel.Find("Return"), .5f, .5f, 358, 111, 191, -253);
        SagaHud.Place(SagaHud.Button(panel, "VisitHub", DataBook.Text("ExpeditionBar.01", "В хаб"), 2, game.VisitHub).transform,
            .5f, .5f, 542, 110, 0, -137);
        panel.Find("VisitHub").gameObject.SetActive(Campaign.Unlocked);
        bar._result = Caption(panel, "", 31, 856, 97, 0, -35);
        if (!Campaign.Unlocked)
        {
            bar._hubHint = Caption(panel, "", 30, 733, 74, 0, -137);
            bar._hubHint.name = "HubUnlock";
            bar._hubHint.color = HubUi.Frost;
        }
        bar._result.name = "LootSummary";
        bar._result.color = SagaMenu.Gold;
        return bar;
    }

    private static TMP_Text Caption(Transform parent, string value, float size, float width, float height, float x, float y)
    {
        var label = SagaHud.Text(parent, value, size);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = 22;
        label.fontSizeMax = size;
        SagaHud.Place(label.transform, .5f, .5f, width, height, x, y);
        return label;
    }

    private void LateUpdate()
    {
        if (_hero is PlayerViking && _hero && _weapon)
        {
            _weapon.color = _hero.HasAxe ? Color.white : new Color(1f, 1f, 1f, .22f);
        }
        if (_shownGold != Expedition.Gold)
        {
            _shownGold = Expedition.Gold;
            _wallet.text = _shownGold.ToString();
            _wallet.transform.DOPunchScale(Vector3.one * .12f, .27f, 2).SetLink(gameObject);
        }
    }

    internal void Finish(bool insured, bool won)
    {
        string summary = DataBook.Format("ExpeditionBar.02", $"Золото за вылазку   +{Expedition.Gold - _startGold}");
        _result.transform.parent.Find("VisitHub").gameObject.SetActive(!won && Campaign.Unlocked);
        if (_hubHint)
        {
            _hubHint.gameObject.SetActive(!won && !Campaign.Unlocked);
            _hubHint.text = DataBook.Format("Temple.Unlock",
                $"До открытия хаба осталось собрать {Mathf.Max(0, Expedition.HubThreshold - Expedition.Gold)} золота.");
        }
        if (BootStrap.GameInfoManager.Pack.Journey.LastRuneCount > 0)
        {
            summary += "\n" + Campaign.RuneSummary;
        }
        if (_hadGear)
        {
            summary += "\n" + (won ? DataBook.Text("ExpeditionBar.03", "Проверь прочность вещей в рюкзаке.") :
                insured ? DataBook.Text("ExpeditionBar.04", "Страховка спасла вещи!") : DataBook.Text("ExpeditionBar.05", "Взятые вещи потеряны. Склад цел."));
        }
        _result.text = summary;
        gameObject.SetActive(false);
    }

    private void UpdateBag()
    {
        var bag = Expedition.Bag;
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].sprite = i < bag.Count ? HubArt.Icon(bag[i]) : HubArt.EmptySlot;
            _slots[i].color = i < bag.Count ? Color.white : new Color(1, 1, 1, .63f);
        }
    }

    private void Select(int slot)
    {
        if (!_hero.CanUseItem || _aim || _throwing)
        {
            return;
        }
        var bag = Expedition.Bag;
        if (slot >= bag.Count)
        {
            PickupEffect.Label(_hero.ThisMapSell, HubArt.EmptySlot, DataBook.Text("ExpeditionBar.06", "Пустой слот"));
            return;
        }
        var item = bag[slot];
        var build = _hero.Build;
        string title = item.Name;
        switch (item.Kind)
        {
            case GearKind.Insurance:
                PickupEffect.Label(_hero.ThisMapSell, HubArt.Icon(item), DataBook.Text("ExpeditionBar.07", "При гибели"));
                return;
            case GearKind.Armor:
                if (build.Ward >= build.WardLimit)
                {
                    PickupEffect.Label(_hero.ThisMapSell, HubArt.Icon(item), DataBook.Text("ExpeditionBar.08", "Броня полна"));
                    return;
                }
                build.AddArmor(item.Bonus);
                break;
            case GearKind.Immunity:
                build.Protect(item.Bonus);
                break;
            case GearKind.Power:
                build.Empower(DataBook.Int("potion.power", 3), item.Bonus);
                break;
            case GearKind.Bomb:
                Aim(slot, item);
                return;
            default:
                return;
        }
        Expedition.Use(slot);
        _hero.RefreshStatus();
        UpdateBag();
        PickupEffect.Label(_hero.ThisMapSell, HubArt.Icon(item), title);
        BootStrap.MusicManager.PlaySound("Pickup");
    }

    private IEnumerable<Enemy> Targets()
    {
        return _hero.Map.entitiesOnMap.OfType<Enemy>().Where(e => e && e.IsAlife && e.ThisMapSell);
    }

    private void Aim(int slot, GearItem item)
    {
        _aim = SagaHud.Image(_canvas, "BombAim", null);
        _aim.raycastTarget = true;
        _aim.color = new Color32(9, 6, 8, 82);
        _aim.rectTransform.anchorMin = Vector2.zero;
        _aim.rectTransform.anchorMax = Vector2.one;
        _aim.rectTransform.offsetMin = _aim.rectTransform.offsetMax = Vector2.zero;
        var shade = SagaHud.Image(_aim.transform, "Tray", null);
        shade.color = new Color32(7, 15, 17, 255);
        SagaHud.Place(shade.transform, .5f, 0, 1360, 164, 0, 82);
        var note = SagaHud.Image(_aim.transform, "ThrowPrompt", SagaArt.Plate(4));
        SagaHud.Place(note.transform, .5f, 0, 926, 119, -188, 85);
        Caption(note.transform, DataBook.Format("ExpeditionBar.09", $"Выбери врага   •   Урон {item.Bonus}   •   Радиус {DataBook.Int("bomb.radius", 1)}"),
            36, 846, 74, 0, 0);
        var cancel = SagaHud.Button(_aim.transform, "CancelBomb", DataBook.Text("ExpeditionBar.10", "Отмена"), 2, CancelAim);
        cancel.image.sprite = SagaArt.Plate(2);
        SagaHud.Place(cancel.transform, .5f, 0, 338, 119, 474, 85);
        foreach (var target in Targets())
        {
            var badge = SagaHud.Image(_aim.transform, "Target-" + target.ThisMapSell.Number, HubArt.Icon(item));
            badge.raycastTarget = true;
            badge.preserveAspect = true;
            var point = Camera.main.WorldToViewportPoint(target.ThisMapSell.transform.position);
            SagaHud.Place(badge.transform, point.x, point.y, 73, 73, 0, 44);
            badge.transform.DOScale(1.13f, .35f).SetLoops(-1, LoopType.Yoyo).SetLink(badge.gameObject);
            var button = badge.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => ThrowAsync(slot, item, target).Forget());
        }
    }

    private void CancelAim()
    {
        if (_aim && !_throwing)
        {
            Destroy(_aim.gameObject);
        }
    }

    private async UniTask ThrowAsync(int slot, GearItem item, Enemy target)
    {
        if (!_aim || _throwing || !_hero.CanUseItem || !target || !target.IsAlife || !Expedition.Use(slot))
        {
            return;
        }
        _throwing = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        UpdateBag();
        var center = target.ThisMapSell;
        int radius = DataBook.Int("bomb.radius", 1);
        var victims = Targets().Where(e => FlatHexGrid.Distance((e.ThisMapSell.X, e.ThisMapSell.Y),
            (center.X, center.Y)) <= radius).ToArray();
        foreach (Transform child in _aim.transform)
        {
            child.gameObject.SetActive(false);
        }
        _aim.color = Color.clear;
        var bomb = new GameObject("FlyingBomb").AddComponent<SpriteRenderer>();
        bomb.transform.SetParent(center.transform, true);
        SagaArt.Fit(bomb, HubArt.Icon(item), .54f, .54f, 121);
        bomb.transform.position = _hero.transform.position;
        await bomb.transform.DOJump(center.transform.position, .96f, 1, .36f).SetLink(bomb.gameObject).AsyncWaitForCompletion();
        if (!this || !bomb)
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Break");
        for (int i = 0; i < 12; i++)
        {
            var spark = new GameObject("Burst").AddComponent<SpriteRenderer>();
            spark.transform.SetParent(center.transform, false);
            SagaArt.Fit(spark, HubArt.Rune(1), .31f, .31f, 112);
            Vector3 delta = Quaternion.Euler(0, 0, i * 30) * Vector3.right * (radius + .38f);
            spark.transform.DOMove(center.transform.position + delta, .28f).SetLink(spark.gameObject);
            spark.DOFade(0, .34f).SetLink(spark.gameObject).OnComplete(() => Destroy(spark.gameObject));
        }
        Destroy(bomb.gameObject);
        await UniTask.WhenAll(victims.Select(e => e.GetDamage(item.Bonus)).ToArray());
        if (!this)
        {
            return;
        }
        _throwing = false;
        CancelAim();
        _hero.EndItemTurn();
    }
}
