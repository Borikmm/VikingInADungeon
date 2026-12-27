using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class HubBanner
{
    private const float LetterSize = 51;
    private const float NameWidth = 288;

    internal static string Name
    {
        get
        {
            string saved = BootStrap.GameInfoManager.Pack.HubName;
            return string.IsNullOrWhiteSpace(saved) ? DataBook.Text("HubView.03", "Хаб") : saved;
        }
    }

    internal static void Draw(RectTransform page, string heading, bool shop, Action refresh)
    {
        var banner = HubBanners.Panel(page, "Banner", BannerArt.Banner, 960, 66, .8f);
        bool original = shop || string.IsNullOrWhiteSpace(BootStrap.GameInfoManager.Pack.HubName);
        var title = HubBanners.Text(page, "Heading", heading, shop ? 48 : LetterSize,
            original ? 960 : 938, 66, original ? 332 : 288, 80, HubBanners.Cream);
        title.richText = false;
        title.parseCtrlCharacters = false;
        if (shop)
        {
            return;
        }
        HubBanners.Panel(page, "Pen", BannerArt.Pen, original ? 1088 : 1112, 66, .6f);
        HubUi.Bind(banner, () => Rename(page, refresh));
    }

    internal static void Wallet(RectTransform page, Action refresh)
    {
        var wallet = HubUi.Box(page, "Wallet", 280, 68, 560, 136);
        HubBanners.Panel(wallet, "Coin", BannerArt.Gold, 154, 68);
        HubBanners.Text(wallet, "Gold", Expedition.Gold.ToString(), 44, 153, 67, 103, 70,
            new Color32(255, 206, 84, 255)).fontSizeMin = 14;
        HubUi.Bind(HubBanners.Panel(wallet, "AddGold", BannerArt.Plus, 244, 68, .6f),
            () => HubMarket.Open(page, false, refresh));
        var gem = HubBanners.Panel(wallet, "Gem", BannerArt.Gems, 423, 68);
        HubBanners.Text(wallet, "Stones", Fellowship.Stones.ToString(), 44, 422, 67, 103, 70,
            new Color32(129, 230, 255, 255)).fontSizeMin = 14;
        HubUi.Bind(gem, () => HubUi.Alert(page, DataBook.Text("HubView.Gems",
            "Синие самоцветы иногда выпадают из поверженных редких врагов."),
            DataBook.Text("Market.Gems", "Синие самоцветы"), Allies.Gem));
        HubUi.Bind(HubBanners.Panel(wallet, "AddGems", BannerArt.Plus, 512, 68, .6f),
            () => HubMarket.Open(page, true, refresh));
    }

    private static void Rename(RectTransform page, Action refresh)
    {
        var dialog = HubUi.Dialog(page, "Rename");
        HubUi.Text(dialog, "Title", DataBook.Text("HubName.Title", "Название хаба"),
            55, 485, 94, 701, 96, SagaMenu.Gold, true);
        HubUi.Cross(dialog, "CancelName", 882, 85, () => HubUi.Dismiss(dialog));

        var field = HubUi.Plate(dialog, "HubName", 7, 485, 207, 608, 115);
        field.gameObject.SetActive(false);
        var area = HubUi.Box(field, "Viewport", 304, 57, 518, 82);
        area.gameObject.AddComponent<RectMask2D>();
        var label = HubBanners.Text(area, "Text", "", LetterSize, 259, 41, 518, 82, SagaMenu.Cream);
        // TMP_InputField scrolls the caret relative to an anchored position of zero.
        SagaMenu.Place(label.transform);
        label.richText = false;
        label.parseCtrlCharacters = false;
        label.enableAutoSizing = false;
        label.fontSize = LetterSize;
        label.alignment = TextAlignmentOptions.Center;
        var input = field.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = field.GetComponent<Image>();
        input.targetGraphic.raycastTarget = true;
        input.textViewport = area;
        input.textComponent = label;
        input.richText = false;
        input.characterLimit = 32;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.text = Name;
        var status = HubUi.Text(dialog, "Hint", "", 31, 485, 299, 771, 65, HubUi.Ember);
        var save = HubUi.Action(dialog, "SaveName", 0, DataBook.Text("HubName.Save", "Сохранить"),
            485, 389, 402, 108, () =>
            {
                BootStrap.GameInfoManager.Pack.HubName = input.text.Trim();
                Expedition.Save();
                refresh();
            });
        input.onValueChanged.AddListener(Validate);
        field.gameObject.SetActive(true);
        Validate(input.text);
        input.Select();
        input.ActivateInputField();

        void Validate(string value)
        {
            string name = value.Trim();
            bool valid = name.Length != 0 && !Array.Exists(name.ToCharArray(), char.IsControl)
                && label.GetPreferredValues(name, Mathf.Infinity, Mathf.Infinity).x <= NameWidth;
            save.interactable = valid;
            status.text = valid ? "" : name.Length == 0 ? DataBook.Text("HubName.Empty", "Нужно название")
                : DataBook.Text("HubName.Long", "Название не помещается на вывеске");
        }
    }
}
