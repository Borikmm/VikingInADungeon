using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class TempleView
{
    private static readonly Color Ink = new Color32(68, 23, 8, 255);
    private static readonly Color Cream = new Color32(255, 246, 219, 255);
    private static readonly Color Earned = new Color32(153, 249, 191, 255);
    private static readonly Color Shortage = new Color32(255, 123, 112, 255);
    private static readonly int[] Tops = { 208, 359, 510, 684, 835 };

    internal static Sprite Icon => TempleArt.Stage(Temple.Level);

    internal static void Header(RectTransform page, string heading, Action refresh)
    {
        HubUi.Art(page, "Banner", TempleArt.Banner, 960, 83, 984, 150);
        Label(page, "Heading", heading, 55, 960, 81, 540, 83, Cream, true);
        var wallet = HubUi.Box(page, "Wallet", 245, 76, 490, 152);
        HubUi.Art(wallet, "Coin", TempleArt.Coins, 165, 90.5f, 240, 99);
        var gem = HubUi.Art(wallet, "Gem", TempleArt.Gems, 369, 90.5f, 163, 99);
        HubUi.Art(wallet, "GoldIcon", TempleArt.Coin, 94, 88, 67, 67);
        HubUi.Art(wallet, "GemIcon", TempleArt.Gem, 337, 88, 67, 67);
        Label(wallet, "Gold", Number(Expedition.Gold), 38, 198, 89, 138, 64, SagaMenu.Gold).fontSizeMin = 14;
        Label(wallet, "Stones", Number(Fellowship.Stones), 38, 405, 89, 68, 64, HubUi.Frost).fontSizeMin = 14;
        HubUi.Bind(gem.rectTransform, () => HubUi.Alert(page, DataBook.Text("HubView.Gems",
            "Синие самоцветы иногда выпадают из поверженных редких врагов."),
            DataBook.Text("Market.Gems", "Синие самоцветы"), Allies.Gem));
        HubUi.Bind(HubBanners.Panel(wallet, "AddGold", BannerArt.Plus, 262, 124, .34f),
            () => HubMarket.Open(page, false, refresh));
        HubUi.Bind(HubBanners.Panel(wallet, "AddGems", BannerArt.Plus, 434, 124, .34f),
            () => HubMarket.Open(page, true, refresh));
    }

    private static string Number(int amount) => amount.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture)
        .Replace(',', '\u00a0');

    private static TMP_Text Label(Transform parent, string name, string content, float size,
        float x, float y, float width, float height, Color color, bool outline = false)
    {
        var label = HubBanners.Text(parent, name, content, size, x, y, width, height, color);
        if (outline)
        {
            label.outlineColor = new Color32(32, 7, 9, 255);
            label.outlineWidth = .21f;
        }
        return label;
    }

    internal static void Draw(RectTransform page, Action close, Action refresh)
    {
        var wall = HubUi.Art(page, "Wall", TempleArt.Wall, 960, 597, 1820, 888);
        var back = HubUi.Box(wall.transform, "ShopBack", 1758, -68, 114, 114);
        var cross = HubUi.Art(back, "Cross", TempleArt.Close, 57, 57, 114, 114);
        HubUi.Bind(back, () => close()).targetGraphic = cross;
        var preview = TemplePreview.Draw(page);
        Label(page, "Level", DataBook.Format("Temple.Level", $"Уровень {Temple.Level} из 5"),
            33, 446, 276, 308, 59, Cream, true);
        for (int level = 1; level <= Temple.MaxLevel; level++) Row(page, level, preview, refresh);
    }

    private static void Row(RectTransform page, int level, TemplePreview preview, Action refresh)
    {
        bool next = level == Temple.Level + 1;
        bool owned = level <= Temple.Level;
        bool tall = level == 3;
        float half = tall ? 81 : 69.5f;
        var row = HubUi.Box(page, "Gift-" + level, 1299, Tops[level - 1] + half, 956, 2 * half);
        HubUi.Bind(row, () =>
        {
            preview.ResetPreview();
            Choose(page, level, refresh);
        });
        var frame = owned ? tall ? TempleArt.OwnedTall : TempleArt.Owned
            : next ? tall ? TempleArt.NextTall : TempleArt.Next
            : tall ? TempleArt.LockedTall : TempleArt.Locked;
        var socket = owned ? TempleArt.OwnedSocket : next ? TempleArt.NextSocket : TempleArt.LockedSocket;
        HubUi.Art(row, "Frame", frame, 478, half + 2, 968, tall ? 178 : 155);
        HubUi.Art(row, "Socket", socket, 72, half, 116, 116);
        HubUi.Art(row, "Icon", Art(level), 72, half, 86, 86);
        HubUi.Art(row, "Badge", TempleArt.Level, 37, half + 34, 52, 52);
        Label(row, "Level", level.ToString(), 23, 37, half + 34, 40, 35, SagaMenu.Gold);
        if (tall) preview.Talent(row);
        Label(row, "Title", Title(level), 34, 410, half - (tall ? 49 : 36), 524, 44,
            owned ? Earned : new Color32(255, 225, 146, 255)).alignment = TextAlignmentOptions.MidlineLeft;
        var description = HubUi.Text(row, "Bonus", Gift(level), 26, 410, half + 19, 524,
            tall ? 94 : 72, Cream, wrap: true);
        description.alignment = TextAlignmentOptions.MidlineLeft;
        description.fontSizeMin = 19;
        if (owned)
        {
            HubUi.Art(row, "Tick", TempleArt.Tick, 817, half - 17, 50, 50);
            Label(row, "Earned", DataBook.Text("Temple.Bought", "Получено"), 27, 817, half + 25, 244, 44, Earned);
        }
        else
        {
            Price(row, level, 817, half + (next ? -33 : 23));
            if (next)
            {
                HubUi.Art(row, "Raise", TempleArt.Raise, 817, half + 26, 244, 73);
                Label(row, "Upgrade", DataBook.Text("Temple.Upgrade", "Улучшить"), 30, 817, half + 23, 188, 54, Ink);
                HubUi.Art(row, "TopGlint", TempleArt.Glint, 19, 8, 36, 36);
                HubUi.Art(row, "BottomGlint", TempleArt.Glint, 938, half * 2 - 13, 30, 30);
            }
            else
            {
                HubUi.Art(row, "Lock", TempleArt.Lock, 817, half - 30, 42, 50);
            }
        }
        row.gameObject.AddComponent<TempleFocus>();
    }

    private static void Price(RectTransform row, int level, float x, float y, float scale = 1)
    {
        int gold = Temple.Gold(level);
        int gems = Temple.Gems(level);
        float start = x - (gems > 0 ? 99 : 48) * scale;
        HubUi.Art(row, "Coin", TempleArt.Coin, start, y, 44 * scale, 44 * scale);
        Label(row, "Price", Number(gold), 29 * scale, start + 75 * scale, y, 102 * scale,
            46 * scale, gold <= Expedition.Gold ? Cream : Shortage).alignment = TextAlignmentOptions.MidlineLeft;
        if (gems <= 0) return;
        HubUi.Art(row, "Gem", TempleArt.Gem, x + 49 * scale, y, 39 * scale, 42 * scale);
        Label(row, "Stones", Number(gems), 29 * scale, x + 96 * scale, y, 49 * scale,
            46 * scale, gems <= Fellowship.Stones ? Cream : Shortage).alignment = TextAlignmentOptions.MidlineLeft;
    }

    private static void Choose(RectTransform page, int level, Action refresh)
    {
        if (page.Find("ConfirmGift") || page.Find("Alert")) return;
        if (level != Temple.Level + 1)
        {
            Alert(page, level <= Temple.Level ? DataBook.Text("Temple.GiftOwned", "Этот дар уже действует.")
                : DataBook.Format("Temple.Previous", $"Сначала нужно улучшить храм до уровня {level - 1}."));
            return;
        }
        bool shortGold = Expedition.Gold < Temple.Gold(level);
        bool shortGems = Fellowship.Stones < Temple.Gems(level);
        if (shortGold || shortGems)
        {
            Alert(page, shortGold && shortGems ? DataBook.Text("Temple.Need", "Не хватает золота и камней")
                : shortGold ? DataBook.Text("Temple.Gold", "Не хватает золота")
                : DataBook.Text("Temple.Stones", "Не хватает камней"));
            return;
        }

        var dialog = HubUi.Art(Shade(page, "ConfirmGift"), "Panel", TempleArt.Purchase, 960, 537, 1060, 572).rectTransform;
        HubUi.Art(dialog, "Gift", Art(level), 530, 7, 170, 170);
        Label(dialog, "Question", DataBook.Format("Temple.Confirm", $"Улучшить храм до уровня {level}?"),
            45, 530, 142, 950, 73, Cream, true);
        Label(dialog, "Title", Title(level), 36, 530, 219, 942, 49, SagaMenu.Gold);
        HubUi.Text(dialog, "Bonus", Gift(level), 26, 530, 280, 915, 77, Cream, wrap: true);
        Price(dialog, level, 530, 372, 1.24f);
        var confirm = HubUi.Art(dialog, "RaiseTemple", TempleArt.Buy, 322.5f, 477, 391, 112);
        Label(confirm.transform, "Caption", DataBook.Text("Temple.Upgrade", "Улучшить"), 38, 196, 52, 307, 74, Ink);
        HubUi.Bind(confirm.rectTransform, () =>
        {
            if (Expedition.Save(Temple.TryRaise(BootStrap.GameInfoManager.Pack, level))) refresh();
            else HubUi.Dismiss(dialog);
        });
        var cancel = HubUi.Art(dialog, "CancelGift", TempleArt.Cancel, 736.5f, 477, 391, 112);
        Label(cancel.transform, "Caption", DataBook.Text("Temple.Cancel", "Отмена"), 38, 196, 52, 307, 74, Cream);
        HubUi.Bind(cancel.rectTransform, () => HubUi.Dismiss(dialog));
    }

    private static Transform Shade(RectTransform page, string id)
    {
        var shade = HubUi.Art(page, id, null, 960, 540, 1920, 1080);
        shade.color = new Color32(3, 5, 16, 186);
        shade.raycastTarget = true;
        return shade.transform;
    }

    private static void Alert(RectTransform page, string message)
    {
        var shade = Shade(page, "Alert");
        var panel = HubUi.Art(shade, "Panel", TempleArt.Message, 960, 537, 882, 141).rectTransform;
        var label = Label(panel, "Message", message, 35, 441, 64, 790, 97, Cream);
        label.textWrappingMode = TextWrappingModes.Normal;
        var accept = HubUi.Art(shade, "Dismiss", TempleArt.Buy, 960, 662, 312, 89);
        Label(accept.transform, "Caption", DataBook.Text("HubTour.01", "Понятно"), 32, 156, 42, 242, 64, Ink);
        HubUi.Bind(accept.rectTransform, () => HubUi.Dismiss(panel));
    }

    private static Sprite Art(int level) => level switch
    {
        1 => TempleArt.Gift1, 2 => TempleArt.Gift2, 3 => TempleArt.Gift3, 4 => TempleArt.Gift4, _ => TempleArt.Gift5
    };

    private static string Title(int level) => DataBook.Text("Temple.Title" + level, level switch
    {
        1 => "Щедрая награда", 2 => "Новый выбор", 3 => "Обман смерти", 4 => "Гнев Тора", _ => "Мощь храма"
    });

    private static string Gift(int level) => level switch
    {
        1 => DataBook.Text("Temple.Reward1", "В каждой раздаче наград на одну карту больше."),
        2 => DataBook.Format("Temple.Reward2", $"Карты не по душе? Смените весь набор. Перебросов за вылазку — {Temple.Rerolls(2)}."),
        3 => DataBook.Text("Temple.Reward3", "Открывает талант «Обман смерти». Он спасает тебя от гибели. Ищи его среди наград."),
        4 => DataBook.Format("Temple.Reward4", $"Слышите гром? «Гнев Тора» бьёт врага молнией. Ударов за вылазку — {Temple.Thunder(4)}."),
        _ => DataBook.Text("Temple.Reward5", "Усиливает все предыдущие дары храма.")
    };
}
