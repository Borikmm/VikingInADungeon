using System;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

internal static class HubShop
{
    private static bool IsArcher => BootStrap.GameInfoManager.PlayerClassNow == PlayerClasses.archer;

    internal static string Title(GearItem item) => item.Kind switch
    {
        GearKind.Skin => DataBook.Text("HubShop.01", "Доспехи"),
        GearKind.Axe => DataBook.Text("HubShop.02", "Кузница"),
        GearKind.Slot => DataBook.Text("HubShop.03", "Рюкзак"),
        _ => DataBook.Text("HubShop.04", "Припасы")
    };

    internal static void Draw(RectTransform page, GearItem selected, Action<GearItem> open, HubTour tour)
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
        var card = HubUi.Plate(page, "Details", 4, 1253, 482, 922, 718);
        HubUi.Text(card, "Name", selected.Name, 62, 461, 126, 788, 92, SagaMenu.Gold, true);
        DetailImage(card, selected);
        HubUi.Text(card, "Effect", Effect(selected), 42, 615, 215, 475, 88, HubUi.Mint, false, true);
        HubUi.Text(card, "Description", selected.Description, 35, 615, 329, 455, 127,
            HubUi.Pale, false, true);
        HubUi.Text(card, "Life", State(selected), 32, 615, 430, 464, 88,
            SagaMenu.Gold, false, true);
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
            HubUi.Art(card, "Coin", HubArt.Coin, 474, half, 49, 49);
            HubUi.Text(card, "Price", item.Price.ToString(), 35, 539, half, 72, 49, SagaMenu.Gold);
        }
        else if (owned)
        {
            HubUi.Text(card, "Life", $"{Expedition.Durability(item)}/{item.Life}", 31,
                510, half, 110, 53, SagaMenu.Gold);
        }
        if (selected)
        {
            SagaFocus.Create(card);
        }
    }

    private static void DetailImage(Transform parent, GearItem item)
    {
        var platform = HubUi.Art(parent, "Pedestal", HubArt.Shadow, 209, 409, 308, 115, false);
        if (item.IsGear && item.Tier >= 3)
        {
            HubUi.Glint(parent, 89, 329);
        }
        var icon = HubUi.Art(parent, "Icon", HubArt.Icon(item), 210, 287, 255, 255);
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
            icon.rectTransform.DOAnchorPosY(-283, 1).SetEase(Ease.InOutSine)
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
        var label = HubUi.Action(parent, "PreviewPath", 6, NameOf(paths[index]) + "  >", 208, 443, 260, 74, Next);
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
        GearKind.Axe or GearKind.Power => DataBook.Format("HubShop.17", $"+{item.Bonus} к урону"),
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
            return DataBook.Format("HubShop.24", $"Прочность  {life}/{item.Life}\n−1 за победу");
        }
        if (item.Kind == GearKind.Slot)
        {
            return DataBook.Format("HubShop.25", $"Свободно  {Expedition.Slots - Expedition.Bag.Count}/{Expedition.Slots}");
        }
        int packed = Expedition.Packed(item);
        return DataBook.Format("HubShop.26", $"Склад  {Expedition.Owned(item) - packed}     В рюкзаке  {packed}");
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
            var buy = HubUi.Plate(card, "Buy-" + item.Id, enough ? 0 : 7, canEquip ? 281 : 461, 536, 371, 109);
            if (tour != null)
            {
                HubUi.Bind(buy, tour.TryBuy);
                note = DataBook.Text("HubShop.46", "Пробная покупка. Золото не тратится");
            }
            else
            {
                HubUi.Bind(buy, () => Update(Expedition.Buy(item))).interactable = enough;
            }
            HubUi.Text(buy, "Buy", DataBook.Text("HubShop.27", "Купить"), 35, 109, 54, 146, 54, HubUi.Pale);
            HubUi.Art(buy, "Coin", HubArt.Coin, 214, 54, 58, 58);
            HubUi.Text(buy, "Price", item.Price.ToString(), 37, 291, 54, 99, 64, SagaMenu.Gold);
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
                536, 326, 109, () => Update(Expedition.Equip(item)));
        }
        if (!canBuy && !canEquip)
        {
            note = slot ? DataBook.Text("HubShop.33", "Рюкзак улучшен полностью") : DataBook.Text("HubShop.34", "Недоступно");
        }
        HubUi.Text(card, "Hint", note, 29, 461, 611, 735, 38,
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
        Gear(parent, 303, Expedition.Skin, GearKind.Skin, open);
        Gear(parent, 767, Expedition.Axe, GearKind.Axe, open);
        var slots = HubUi.Plate(parent, "Bag", 4, 1267, 946, 531, 218);
        var contents = Expedition.Bag;
        string title = contents.Count == 0 ? DataBook.Text("HubShop.35", "Рюкзак") : DataBook.Text("HubShop.36", "Нажми, чтобы убрать");
        HubUi.Text(slots, "Slots", title, 30, 265, 50, 414, 46, SagaMenu.Cream);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            float x = 117 + index * 149;
            if (index >= Expedition.Slots)
            {
                var locked = HubUi.Box(slots, "Locked-" + index, x, 131, 145, 117);
                HubUi.Art(locked, "Lock", SagaArt.Insignia(2), 28, 29, 49, 49);
                HubUi.Text(locked, "Slot", DataBook.Format("HubShop.47", $"Слот {index + 1}"),
                    25, 96, 29, 89, 46, HubUi.Pale);
                HubUi.Art(locked, "Coin", HubArt.Coin, 37, 83, 46, 46);
                HubUi.Text(locked, "Price", Expedition.ExpansionPrice(index + 1).ToString(),
                    33, 99, 83, 77, 54, SagaMenu.Gold);
                HubUi.Bind(locked, () => open(Expedition.Item("slot")));
                continue;
            }
            if (index >= contents.Count)
            {
                var empty = HubUi.Art(slots, "Empty-" + index, HubArt.EmptySlot, x, 132, 103, 103);
                HubUi.Bind(empty.rectTransform, () => open(Expedition.Item("insurance")));
                continue;
            }
            var item = contents[index];
            var slot = HubUi.Art(slots, "Unpack-" + index, HubArt.Icon(item), x, 132, 108, 108);
            HubUi.Bind(slot.rectTransform, () =>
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
        var bag = HubUi.Plate(parent, "Shop-Slot", 6, 1696, 946, 312, 218);
        HubUi.Bind(bag, () => open(Expedition.Item("slot")));
        HubUi.Art(bag, "Bag", HubArt.Bag, 83, 91, 107, 104);
        HubUi.Text(bag, "Count", $"{Expedition.Slots}/3", 43, 205, 91, 115, 64, HubUi.Pale);
        HubUi.Text(bag, "Upgrade", Expedition.Slots == 3 ? DataBook.Text("HubShop.37", "Все слоты") : DataBook.Text("HubShop.38", "Расширить"), 33,
            156, 162, 245, 53, SagaMenu.Gold);
    }

    private static void Gear(Transform parent, float x, GearItem item, GearKind kind, Action<GearItem> open)
    {
        bool skin = kind == GearKind.Skin;
        var plate = HubUi.Plate(parent, "Inventory-" + kind, skin ? 2 : 1, x, 946, 456, 218);
        HubUi.Bind(plate, () => open(item ?? Expedition.Catalog.First(candidate => candidate.Kind == kind)));
        Sprite icon = skin ? HubArt.Portrait(HeroPath.None, IsArcher, item?.Tier ?? 0)
            : HubArt.Weapon(item?.Tier ?? 0, IsArcher);
        var symbol = HubUi.Art(plate, "Item", icon, 105, 109, 146, 146);
        if (!skin)
        {
            symbol.rectTransform.localRotation = Quaternion.Euler(0, 0, IsArcher ? -23 : 29);
        }
        string name = item?.Name ?? (skin ? DataBook.Text("HubShop.39", "Походная одежда") : IsArcher ? DataBook.Text("HubShop.40", "Простой лук") : DataBook.Text("HubShop.41", "Простой топор"));
        HubUi.Text(plate, "Category", skin ? DataBook.Text("HubShop.42", "Облик") : DataBook.Text("HubShop.43", "Оружие"), 28,
            299, 49, 220, 44, SagaMenu.Gold);
        HubUi.Text(plate, "Name", name, 33, 299, 105, 220, 66, HubUi.Pale, false, true);
        string state = item == null ? DataBook.Text("HubShop.48", "Начальное") : DataBook.Format("HubShop.45", $"Прочность  {Expedition.Durability(item)}/{item.Life}");
        HubUi.Text(plate, "Life", state, 28, 299, 164, 220, 44, HubUi.Mint);
    }
}
