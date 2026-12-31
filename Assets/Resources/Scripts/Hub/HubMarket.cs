using System;
using System.Collections;
using System.Linq;
using UnityEngine.Networking;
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
            var icons = new System.Collections.Generic.List<(string url, RectTransform price)>();
            foreach (var product in products)
            {
                if (!product.Parse(gems, out int amount)) continue;
                var row = HubUi.Plate(content, product.id, 4, 406, 57 + 115 * count++, 800, 108);
                HubUi.Art(row, "Icon", gems ? Allies.Gem : HubArt.Coin, 103, 54, 64, 64);
                HubUi.Text(row, "Amount", "+" + amount, 40, 283, 54, 264, 70, gems ? HubUi.Frost : SagaMenu.Gold);
                var price = HubUi.Plate(row, "OfferPrice", 7, 583, 54, 308, 83);
                HubUi.Text(price, "Price", product.price, 33, 154, 42, 244, 62, HubUi.Pale).richText = false;
                if (!string.IsNullOrEmpty(product.currencyImage)) icons.Add((product.currencyImage, price));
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
            foreach (var group in icons.GroupBy(icon => icon.url))
            {
                scroll.StartCoroutine(ShowCurrency(group.Key, group.Select(icon => icon.price).ToArray()));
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

    // One SDK image per currency and dialog. Keep the complete price visible during loading.
    private static IEnumerator ShowCurrency(string url, RectTransform[] prices)
    {
        using var request = UnityWebRequestTexture.GetTexture(url, true);
        request.timeout = 10;
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success) yield break;
        var texture = DownloadHandlerTexture.GetContent(request);
        if (!texture) yield break;
        prices[0].GetComponent<Image>().destroyCancellationToken.Register(() => UnityEngine.Object.Destroy(texture));
        foreach (var price in prices)
        {
            var label = (RectTransform)price.Find("Price");
            label.anchoredPosition = new Vector2(127, -42);
            label.sizeDelta = new Vector2(194, 62);
            var icon = HubUi.Box(price, "Currency", 247, 42, 44, 44).gameObject.AddComponent<RawImage>();
            icon.raycastTarget = false;
            icon.texture = texture;
        }
    }
}
