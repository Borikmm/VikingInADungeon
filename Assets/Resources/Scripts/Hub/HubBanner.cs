using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class HubBanner
{
    private const float LetterSize = 51;
    private const float NameWidth = 350;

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
        var banner = HubUi.Art(page, "Banner", SagaArt.Trim(shop ? 1 : 0), 960, 75, 710, 104);
        var title = HubUi.Text(page, "Heading", heading, shop ? 59 : LetterSize,
            960, 75, shop ? 403 : NameWidth, 80, SagaMenu.Cream, true);
        title.richText = false;
        title.parseCtrlCharacters = false;
        if (shop)
        {
            return;
        }
        HubUi.Art(page, "Pen", HubUi.Symbol(1), 1152, 75, 35, 35);
        HubUi.Bind(banner.rectTransform, () => Rename(page, refresh));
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
        var label = HubUi.Text(area, "Text", "", LetterSize, 259, 41, 518, 82, SagaMenu.Cream, true);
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
