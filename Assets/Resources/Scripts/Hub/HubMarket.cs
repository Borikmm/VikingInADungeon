using System;
using UnityEngine;
using UnityEngine.UI;

internal static class HubMarket
{
    internal static void Open(RectTransform parent, bool gems, Action refresh)
    {
        if (parent.Find("Market")) return;
        var panel = HubUi.Dialog(parent, "Market");
        panel.sizeDelta = new Vector2(1020, 796);
        HubUi.Text(panel, "Title", gems ? DataBook.Text("Market.Gems", "Синие самоцветы") :
            DataBook.Text("Market.Gold", "Золото"), 61, 510, 100, 704, 84, SagaMenu.Gold, true);
        bool busy = false;
        HubUi.Cross(panel, "CloseShop", 916, 100, () => { if (!busy) HubUi.Dismiss(panel); });
        var status = HubUi.Text(panel, "Status", DataBook.Text("Market.Loading", "Загрузка цен…"),
            32, 510, 390, 820, 120, HubUi.Pale, wrap: true);
        YandexGameBridge.Browse(products =>
        {
            if (!panel) return;
            var viewport = HubUi.Box(panel, "Offers", 510, 392, 812, 462);
            var background = viewport.gameObject.AddComponent<Image>();
            background.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 52;
            var content = SagaMenu.Create(viewport, "Products");
            int count = 0;
            foreach (var product in products)
            {
                if (!product.Parse(gems, out int amount)) continue;
                var row = HubUi.Plate(content, product.id, 4, 406, 57 + 115 * count++, 800, 108);
                HubUi.Art(row, "Icon", gems ? Allies.Gem : HubArt.Coin, 103, 54, 64, 64);
                HubUi.Text(row, "Amount", "+" + amount, 40, 283, 54, 264, 70, gems ? HubUi.Frost : SagaMenu.Gold);
                var price = HubUi.Plate(row, "OfferPrice", 7, 583, 54, 308, 83);
                HubUi.Text(price, "Price", product.price, 33, 154, 42, 244, 62, HubUi.Pale).richText = false;
                HubUi.Bind(row, () =>
                {
                    if (busy) return;
                    busy = true;
                    YandexGameBridge.Buy(product, success =>
                    {
                        if (!panel) return;
                        busy = false;
                        if (!success)
                        {
                            status.text = DataBook.Text("Market.Pending", "Покупка не завершена. Начисление можно проверить при следующем входе.");
                            return;
                        }
                        HubUi.Dismiss(panel);
                        refresh();
                    });
                });
            }
            SagaHud.Place(content, .5f, 1, 812, Mathf.Max(462, 115 * count));
            content.pivot = new Vector2(.5f, 1);
            scroll.content = content;
            if (count == 0)
            {
                status.text = DataBook.Text("Market.Offline", "В Яндекс Играх сейчас нет доступных наборов.");
                return;
            }
            status.rectTransform.anchoredPosition = new Vector2(510, -679);
            status.text = DataBook.Text("Market.Confirm", "Покупка подтверждается в Яндекс Играх.");
        });
    }
}
