using System;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class HubShop
{
    internal const string LifeHelp = "LifeHelp";
    private static bool IsArcher => BootStrap.GameInfoManager.PlayerClassNow == PlayerClasses.archer;

    internal static string Title(GearItem item) => item.Kind switch
    {
        GearKind.Skin => DataBook.Text("HubShop.01", "Доспехи"),
        GearKind.Axe => DataBook.Text("HubShop.02", "Кузница"),
        GearKind.Slot => DataBook.Text("HubShop.03", "Рюкзак"),
        _ => DataBook.Text("HubShop.04", "Припасы")
    };

    internal static void Draw(RectTransform page, GearItem selected, Action<GearItem> open, HubTour tour, Action close)
    {
        var items = Expedition.Catalog.Where(item => selected.IsGear || selected.Kind == GearKind.Slot
            ? item.Kind == selected.Kind : !item.IsGear && item.Kind != GearKind.Slot).ToList();

        if (items.Count < 5)
        {
            var emblem = selected.Kind switch
            {
                GearKind.Axe => HubArt.Stall(0),
                GearKind.Skin => HubArt.Stall(1),
                _ => HubArt.Bag
            };
            HubUi.Art(page, "Stall", emblem, 471, 259, 245, 232);
        }
        for (int i = 0; i < items.Count; i++)
        {
            float y = items.Count == 5 ? 216 + i * 133 : 489 + i * 185;
            Row(page, items[i], selected == items[i], y, items.Count == 5 ? 124 : 168, open);
        }

        if (selected.Kind == GearKind.Slot)
        {
            HubUi.Text(page, "Size", DataBook.Format("HubShop.05", $"Мест в рюкзаке  {Expedition.Slots}/3"), 39,
                471, 661, 590, 72, SagaMenu.Cream);
        }
        var card = HubUi.Plate(page, "Details", 4, 1253, 485, 922, 690);
        HubUi.Cross(card, "ShopBack", 837, 85, () => close());
        HubUi.Text(card, "Name", selected.Name, 62, 422, 98, 687, 86, SagaMenu.Gold, true);
        DetailImage(card, selected);
        HubUi.Text(card, "Effect", Effect(selected), 42, 615, 193, 475, 76, HubUi.Mint, false, true);
        HubUi.Text(card, "Description", selected.Description, 35, 615, 303, 455, 122,
            HubUi.Pale, false, true);
        if (selected.IsGear)
        {
            HubUi.Text(card, "Life", State(selected), 35, 574, 413, 284, 64, SagaMenu.Gold);
            AddLifeHelp(page, card, 764, 413, 76);
        }
        else
        {
            HubUi.Text(card, "Life", State(selected), 32, 615, 414, 464, 90,
                SagaMenu.Gold, false, true);
        }
        Controls(card, selected, open, tour);
    }

    private static void Row(Transform parent, GearItem item, bool selected, float y, float height, Action<GearItem> open)
    {
        bool owned = item.IsGear && Expedition.Owned(item) > 0;
        var card = HubUi.Plate(parent, "Item-" + item.Id, selected ? 0 : 6, 471, y, 609, height);
        HubUi.Bind(card, () => open(item));
        float half = height / 2;
        HubUi.Art(card, "Icon", HubArt.Icon(item), 86, half, height - 23, height - 23);
        HubUi.Text(card, "Name", item.Name, 35, 302, half - 19, 274, 47, HubUi.Pale);
        string info;
        if (owned)
        {
            info = Expedition.Equipped(item) ? DataBook.Text("HubShop.06", "На герое") : DataBook.Text("HubShop.07", "На складе");
        }
        else if (item.IsGear || item.Kind == GearKind.Slot)
        {
            info = Effect(item);
        }
        else
        {
            info = DataBook.Format("HubShop.08", $"В запасе  {Expedition.Owned(item)}");
        }
        HubUi.Text(card, "State", info, 28, 302, half + 22, 267, 42, HubUi.Mint);
        if (!owned && (item.Kind != GearKind.Slot || Expedition.Slots < 3))
        {
            HubUi.Price(card, 512, half, item.Price, width: 137);
        }
        else if (owned)
        {
            HubUi.Text(card, "Life", $"{Expedition.Durability(item)}/{item.Life}", 31,
                480, half, 78, 53, SagaMenu.Gold);
            AddLifeHelp(parent, card, 552, half, 64);
        }
        if (selected)
        {
            SagaFocus.Create(card);
        }
    }

    private static void DetailImage(Transform parent, GearItem item)
    {
        var platform = HubUi.Art(parent, "Pedestal", HubArt.Shadow, 209, 378, 308, 109, false);
        if (item.IsGear && item.Tier >= 3)
        {
            HubUi.Glint(parent, 89, 329);
        }
        var icon = HubUi.Art(parent, "Icon", HubArt.Icon(item), 210, 258, 251, 251);
        if (item.Kind == GearKind.Skin)
        {
            icon.sprite = HubArt.Hero(HeroPath.None, IsArcher, item.Tier);
            PreviewPaths(parent, item, icon);
        }
        else if (item.Kind == GearKind.Axe)
        {
            icon.rectTransform.DOLocalRotate(new Vector3(0, 0, IsArcher ? -17 : -360), 1.15f,
                    RotateMode.FastBeyond360)
                .SetLoops(-1, IsArcher ? LoopType.Yoyo : LoopType.Restart).SetEase(Ease.InOutSine)
                .SetLink(icon.gameObject);
            HubUi.Glint(parent, 125, 216);
        }
        else
        {
            icon.rectTransform.DOAnchorPosY(-248, 1).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetLink(icon.gameObject);
            platform.rectTransform.DOScale(.88f, 1).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetLink(platform.gameObject);
        }
        HubUi.Glint(parent, 299, 203);
    }

    private static void PreviewPaths(Transform parent, GearItem item, Image icon)
    {
        var paths = IsArcher
            ? new[] { HeroPath.None, HeroPath.Sniper, HeroPath.Scout }
            : new[] { HeroPath.None, HeroPath.Guardian, HeroPath.Berserker, HeroPath.Thrower };
        int index = 0;
        string NameOf(HeroPath path) => path switch
        {
            HeroPath.Berserker => DataBook.Text("HubShop.09", "Берсерк"),
            HeroPath.Guardian => DataBook.Text("HubShop.10", "Страж"),
            HeroPath.Thrower => DataBook.Text("HubShop.11", "Метатель"),
            HeroPath.Sniper => DataBook.Text("HubShop.12", "Снайпер"),
            HeroPath.Scout => DataBook.Text("HubShop.13", "Следопыт"),
            _ => IsArcher ? DataBook.Text("HubShop.14", "Лучник") : DataBook.Text("HubShop.15", "Викинг")
        };
        TMPro.TMP_Text caption = null;
        var label = HubUi.Action(parent, "PreviewPath", 6, NameOf(paths[index]) + "  >", 208, 413, 260, 74, Next);
        caption = label.GetComponentInChildren<TMPro.TMP_Text>();
        void Next()
        {
            index = (index + 1) % paths.Length;
            icon.sprite = HubArt.Hero(paths[index], IsArcher, item.Tier);
            caption.text = NameOf(paths[index]) + "  >";
            icon.rectTransform.DOKill();
            icon.rectTransform.localScale = Vector3.one * .86f;
            icon.rectTransform.DOScale(1, .2f).SetEase(Ease.OutBack).SetLink(icon.gameObject);
        }
    }

    private static string Effect(GearItem item) => item.Kind switch
    {
        GearKind.Skin => DataBook.Format("HubShop.16", $"+{item.Bonus} к здоровью"),
        GearKind.Axe or GearKind.Power => DataBook.Format("HubShop.17", $"+{item.Bonus} к атаке"),
        GearKind.Insurance => DataBook.Text("HubShop.18", "Сохраняет вещи"),
        GearKind.Immunity => DataBook.Format("HubShop.19", $"Защита на {item.Bonus} хода"),
        GearKind.Armor => DataBook.Format("HubShop.20", $"+{item.Bonus} к броне"),
        GearKind.Bomb => DataBook.Format("HubShop.21", $"Урон по области  {item.Bonus}"),
        _ => Expedition.Slots < 3 ? DataBook.Text("HubShop.22", "+1 слот") : DataBook.Text("HubShop.23", "Все слоты открыты")
    };

    private static string State(GearItem item)
    {
        if (item.IsGear)
        {
            int life = Expedition.Owned(item) == 0 ? item.Life : Expedition.Durability(item);
            return DataBook.Format("HubShop.24", $"Прочность  {life}/{item.Life}");
        }
        if (item.Kind == GearKind.Slot)
        {
            return DataBook.Format("HubShop.25", $"Свободно  {Expedition.Slots - Expedition.Bag.Count}/{Expedition.Slots}");
        }
        int packed = Expedition.Packed(item);
        return DataBook.Format("HubShop.26", $"Склад  {Expedition.Owned(item) - packed}     В рюкзаке  {packed}");
    }

    private static void AddLifeHelp(Transform page, Transform parent, float x, float y, float side)
    {
        var icon = HubUi.Art(parent, LifeHelp, HubBanners.Art(BannerArt.Help), x, y, side, side);
        HubUi.Bind(icon.rectTransform, () => ShowWearRules(page));
    }

    private static void ShowWearRules(Transform page)
    {
        if (page.Find("WearRules"))
        {
            return;
        }
        var dialog = HubUi.Dialog(page, "WearRules");
        HubUi.Text(dialog, "Title", DataBook.Text("HubShop.Durability", "Прочность"),
            55, 485, 84, 700, 84, SagaMenu.Gold, true);
        HubUi.Cross(dialog, "CloseWearRules", 882, 85, () => HubUi.Dismiss(dialog));
        HubUi.Text(dialog, "Rules", DataBook.Text("HubShop.WearRules",
            "После победы на 100-м этаже, перезапуска вылазки или поражения со страховкой оружие и доспехи теряют по 1 единице прочности. При нуле вещь ломается. При поражении без страховки надетые вещи пропадают сразу."),
            34, 485, 229, 830, 204, SagaMenu.Cream, wrap: true);
        HubUi.Action(dialog, "AcceptWearRules", 0, DataBook.Text("HubTour.01", "Понятно"),
            485, 393, 356, 99, () => HubUi.Dismiss(dialog));
    }

    private static void Controls(Transform card, GearItem item, Action<GearItem> open, HubTour tour)
    {
        int count = Expedition.Owned(item);
        bool slot = item.Kind == GearKind.Slot;
        bool gear = item.IsGear;
        int packed = Expedition.Packed(item);
        bool full = Expedition.Bag.Count == Expedition.Slots;
        bool single = item.Kind == GearKind.Insurance && packed != 0;
        bool canBuy = tour != null || (!slot || Expedition.Slots < 3) && (!gear || count == 0);
        bool canEquip = tour == null && (gear ? count > 0 : count > packed && !full && !single);
        bool enough = Expedition.Gold >= item.Price;
        string note = "";
        if (canBuy)
        {
            var buy = HubUi.Plate(card, "Buy-" + item.Id, enough ? 0 : 7, canEquip ? 281 : 461, 516, 371, 105);
            if (tour != null)
            {
                HubUi.Bind(buy, tour.TryBuy);
                note = DataBook.Text("HubShop.46", "Пробная покупка. Золото не тратится");
            }
            else
            {
                HubUi.Bind(buy, () => Update(Expedition.Buy(item))).interactable =
                    enough && HubConstruction.CanTrade(BootStrap.GameInfoManager.Pack, item);
            }
            HubUi.Text(buy, "Buy", DataBook.Text("HubShop.27", "Купить"), 35, 109, 54, 146, 54, HubUi.Pale);
            HubUi.Price(buy, 263, 54, item.Price);
            if (tour == null && !enough)
            {
                note = DataBook.Format("HubShop.28", $"Не хватает золота — {item.Price - Expedition.Gold}");
            }
            else if (tour == null && !gear && !slot && (full || single))
            {
                note = DataBook.Text("HubShop.29", "После покупки останется на складе");
            }
        }
        if (canEquip)
        {
            bool worn = gear && Expedition.Equipped(item);
            string action = gear ? worn ? DataBook.Text("HubShop.30", "Снять") : DataBook.Text("HubShop.31", "Надеть") : DataBook.Text("HubShop.32", "В рюкзак");
            HubUi.Action(card, "Equip-" + item.Id, worn ? 7 : 0, action, canBuy ? 653 : 461,
                516, 326, 105, () => Update(Expedition.Equip(item)));
        }
        if (!canBuy && !canEquip)
        {
            note = slot ? DataBook.Text("HubShop.33", "Рюкзак улучшен полностью") : DataBook.Text("HubShop.34", "Недоступно");
        }
        HubUi.Text(card, "Hint", note, 29, 461, 596, 735, 34,
            enough ? SagaMenu.Cream : HubUi.Ember);

        void Update(bool changed)
        {
            if (changed)
            {
                BootStrap.MusicManager.PlaySound("Pickup");
                open(item);
            }
        }
    }

    internal static void Inventory(Transform parent, GearItem selected, Action<GearItem> open, Action map)
    {
        Gear(parent, 287, Expedition.Skin, GearKind.Skin, open);
        Gear(parent, 826, Expedition.Axe, GearKind.Axe, open);
        var slots = HubBanners.Panel(parent, "Bag", BannerArt.Bag, 1333, 959);
        var contents = Expedition.Bag;
        HubBanners.Text(slots, "Slots", DataBook.Text("HubShop.35", "Рюкзак"),
            30, 234, 28, 204, 43, HubBanners.Ink);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            float x = 98 + index * 136;
            if (index >= Expedition.Slots)
            {
                var locked = HubBanners.Panel(slots, "Locked-" + index, BannerArt.Socket, x, 124, .88f);
                HubUi.Art(locked, "Lock", SagaArt.Insignia(2), 34, 43, 35, 35);
                HubBanners.Text(locked, "Slot", DataBook.Format("HubShop.47", $"Слот {index + 1}"),
                    21, 82, 43, 63, 35, HubBanners.Cream).fontSizeMin = 16;
                HubUi.Price(locked, 65, 87, Expedition.ExpansionPrice(index + 1), width: 106);
                HubUi.Bind(locked, () => open(Expedition.Item("slot")));
                continue;
            }
            if (index >= contents.Count)
            {
                var empty = HubBanners.Panel(slots, "Empty-" + index, BannerArt.Empty, x, 124, .8f);
                HubUi.Bind(empty, () => open(Expedition.Item("insurance")));
                continue;
            }
            var item = contents[index];
            var slot = HubBanners.Panel(slots, "Unpack-" + index, BannerArt.Socket, x, 124, .8f);
            HubUi.Art(slot, "Item", HubArt.Icon(item), 59, 60, 92, 92);
            slot.gameObject.AddComponent<UnpackHint>();
            HubUi.Bind(slot, () =>
            {
                if (!Expedition.Unpack(index))
                {
                    return;
                }
                if (selected != null)
                {
                    open(selected);
                }
                else
                {
                    map();
                }
            });
        }
        var bag = HubBanners.Panel(parent, "Shop-Slot", BannerArt.Slots, 1734, 959);
        HubUi.Bind(bag, () => open(Expedition.Item("slot")));
        HubBanners.Panel(bag, "Bag", BannerArt.Pack, 94, 122, .82f);
        HubBanners.Text(bag, "Count", $"{Expedition.Slots}/3", 59, 232, 123, 132, 84, HubBanners.Gold);
        HubBanners.Text(bag, "Upgrade", Expedition.Slots == 3 ? DataBook.Text("HubShop.37", "Все слоты")
            : DataBook.Text("HubShop.38", "Расширить"), 30, 164, 28, 200, 43, HubBanners.Ink);
    }

    private static void Gear(Transform parent, float x, GearItem item, GearKind kind, Action<GearItem> open)
    {
        bool skin = kind == GearKind.Skin;
        var plate = HubBanners.Panel(parent, "Inventory-" + kind, skin ? BannerArt.Skin : BannerArt.Weapon, x, 959);
        HubUi.Bind(plate, () => open(item ?? Expedition.Catalog.First(candidate => candidate.Kind == kind)));
        Sprite icon = skin ? HubArt.Portrait(HeroPath.None, IsArcher, item?.Tier ?? 0)
            : HubArt.Weapon(item?.Tier ?? 0, IsArcher);
        var symbol = HubUi.Art(plate, "Item", icon, 101, 107, 144, 144);
        if (!skin)
        {
            symbol.rectTransform.localRotation = Quaternion.Euler(0, 0, IsArcher ? -23 : 29);
        }
        string name = item?.Name ?? (skin ? DataBook.Text("HubShop.39", "Походная одежда") : IsArcher ? DataBook.Text("HubShop.40", "Простой лук") : DataBook.Text("HubShop.41", "Простой топор"));
        HubBanners.Text(plate, "Category", skin ? DataBook.Text("HubShop.42", "Облик")
            : DataBook.Text("HubShop.43", "Оружие"), 30, 346, 28, 200, 43, HubBanners.Ink);
        HubBanners.Text(plate, "Name", name, 39, 346, item == null ? 99 : 81, 274, 57, HubBanners.Cream);
        if (item == null)
        {
            HubBanners.Text(plate, "Life", DataBook.Text("HubShop.48", "Начальное"),
                25, 346, 148, 295, 44, HubBanners.Gold);
            return;
        }

        int life = Expedition.Durability(item);
        HubBanners.Text(plate, "Life", DataBook.Text("HubShop.Durability", "Прочность"),
            24, 274, 128, 150, 39, HubBanners.Cream);
        HubBanners.Text(plate, "LifeCount", $"{life}/{item.Life}", 31, 388, 128, 74, 44, HubBanners.Gold);
        AddLifeHelp(parent, plate, 461, 143, 66);
        float spacing = Mathf.Min(37, 224f / Mathf.Max(1, item.Life));
        for (int i = 0; i < item.Life; i++)
        {
            float center = 313 + (i - (item.Life - 1) * .5f) * spacing;
            var diamond = HubBanners.Panel(plate, "Durability-" + i, BannerArt.Diamond,
                center, 166, spacing / 64f);
            if (i >= life)
            {
                diamond.GetComponent<Image>().color = new Color32(68, 72, 94, 186);
            }
        }
    }
}

internal sealed class UnpackHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform _hint;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_hint)
        {
            _hint = HubUi.Plate(transform.parent, "UnpackHint", 4, 234, -47, 489, 80);
            HubBanners.Text(_hint, "Action", DataBook.Text("HubShop.36", "Нажми, чтобы убрать на склад"),
                28, 245, 40, 412, 51, HubBanners.Cream);
        }
        _hint.gameObject.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_hint)
        {
            _hint.gameObject.SetActive(false);
        }
    }
}
