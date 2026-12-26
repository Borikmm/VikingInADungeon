using System;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Scripting;

public sealed partial class YandexGameBridge
{
    [Serializable]
    internal sealed class Product
    {
        public string id;
        public string price;

        internal bool Parse(bool gems, out int amount)
        {
            amount = 0;
            string prefix = gems ? "gems_" : "gold_";
            return id != null && id.StartsWith(prefix, StringComparison.Ordinal) &&
                id.Length > prefix.Length && id.Length <= prefix.Length + 9 && id[prefix.Length] != '0' &&
                int.TryParse(id.Substring(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out amount)
                && amount > 0;
        }
    }

    [Serializable] private sealed class Catalog { public Product[] products; }
    [Serializable] private sealed class Receipt { public string id; public string token; }

    private static Action<Product[]> _catalog;
    private static Action<bool> _purchase;

    internal static void Browse(Action<Product[]> callback)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        _catalog = callback;
        VikingCatalog();
#else
        callback(Array.Empty<Product>());
#endif
    }

    internal static void Buy(Product product, Action<bool> callback)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (_purchase == null)
        {
            _purchase = callback;
            VikingPurchase(product.id);
            return;
        }
#endif
        callback(false);
    }

    // Pending orders may reappear after interrupted persistence or consumption.
    internal static bool Deliver(string id, string token)
    {
        if (string.IsNullOrEmpty(token)) return false;
        var item = new Product { id = id };
        bool gems = item.Parse(true, out int amount);
        if (!gems && !item.Parse(false, out amount)) return false;
        var pack = BootStrap.GameInfoManager.Pack;
        if (!pack.PurchaseReceipts.Contains(token))
        {
            int balance = gems ? pack.Journey.Gems : pack.Gold;
            if (balance > int.MaxValue - amount) return false;
            pack.PurchaseReceipts.Add(token);
            if (gems) pack.Journey.Gems += amount;
            else pack.Credit(amount);
        }
        return Expedition.Save();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void VikingCatalog();
    [DllImport("__Internal")] private static extern void VikingPurchase(string id);
    [DllImport("__Internal")] private static extern void VikingSaved(string token, int success, int gold, int gems);

    [Preserve]
    public void OnWebCatalog(string json)
    {
        var callback = _catalog;
        _catalog = null;
        callback?.Invoke(JsonUtility.FromJson<Catalog>(json).products ?? Array.Empty<Product>());
    }

    [Preserve]
    public void OnWebGrant(string json)
    {
        var order = JsonUtility.FromJson<Receipt>(json);
        bool applied = false;
        try
        {
            applied = Deliver(order.id, order.token);
        }
        catch (Exception)
        {
            Debug.LogWarning("Не удалось сохранить покупку. Она останется в списке необработанных.");
        }
        VikingSaved(order.token, applied ? 1 : 0, Expedition.Gold, Fellowship.Stones);
    }

    [Preserve]
    public void OnWebPurchase(string result)
    {
        var callback = _purchase;
        _purchase = null;
        callback?.Invoke(result == "1");
    }
#endif
}
