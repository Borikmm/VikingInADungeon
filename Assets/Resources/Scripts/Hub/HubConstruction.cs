using System;
using UnityEngine;

internal static class HubConstruction
{
    // Bit positions are persisted independently of gate and companion locations.
    private static int Plot(int id) => id switch
    {
        HubGround.Armor => 0,
        HubGround.Forge => 1,
        HubGround.Supplies => 2,
        HubGround.Shrine => 3,
        _ => -1
    };

    internal static Sprite Scaffold(int id)
    {
        int symbol = Plot(id);
        return SagaArt.Slice("Construction", symbol, new Rect(symbol * 192, 64, 192, 192), 768, 256);
    }

    private static int Cost(int id) => id switch
    {
        HubGround.Armor => DataBook.Int("build.armor", 150),
        HubGround.Forge => DataBook.Int("build.forge", 150),
        HubGround.Supplies => DataBook.Int("build.supplies", 150),
        HubGround.Shrine => DataBook.Int("build.temple", 300),
        _ => -1
    };

    internal static bool Built(ExpeditionPack pack, int id)
    {
        int plot = Plot(id);
        return plot >= 0 && (pack.Buildings & (1 << plot)) != 0;
    }

    internal static bool CanTrade(ExpeditionPack pack, GearItem item) => item.Kind switch
    {
        GearKind.Skin => Built(pack, HubGround.Armor),
        GearKind.Axe => Built(pack, HubGround.Forge),
        GearKind.Slot => true,
        _ => Built(pack, HubGround.Supplies)
    };

    internal static bool TryBuild(ExpeditionPack pack, int id)
    {
        int cost = Cost(id);
        if (!pack.Journey.Hub || cost < 0 || pack.Gold < cost || Built(pack, id))
        {
            return false;
        }
        pack.Gold -= cost;
        pack.Buildings |= 1 << Plot(id);
        return true;
    }

    private static string Purpose(int id) => id switch
    {
        HubGround.Forge => DataBook.Text("HubBuild.Forge", "Кузнец выкует топоры и луки. Новое оружие усилит атаку героя."),
        HubGround.Armor => DataBook.Text("HubBuild.Armor", "Здесь можно купить доспехи. В начале вылазки они дадут герою дополнительные красные сердца."),
        HubGround.Supplies => DataBook.Text("HubBuild.Supplies", "Здесь продаются зелья, бомбы и страховка. Припасы из рюкзака можно взять в поход."),
        _ => DataBook.Text("HubBuild.Temple", "Дары храма усиливают героя навсегда. Каждый новый уровень храма открывает ещё один дар.")
    };

    internal static void Draw(RectTransform page, int id, Action visit, Action close)
    {
        int cost = Cost(id);
        var board = HubUi.Plate(page, "Construction", 7, 960, 588, 1480, 765);
        HubUi.Cross(board, "ShopBack", 1386, 94, () => close());
        HubUi.Art(board, "Shadow", HubArt.Shadow, 340, 548, 452, 86, false);
        HubUi.Art(board, "Plot", Scaffold(id), 340, 347, 482, 482);
        HubUi.Text(board, "Title", DataBook.Text("HubBuild.Title", "Строительство"),
            65, 998, 163, 728, 105, SagaMenu.Gold, true);
        HubUi.Text(board, "Purpose", Purpose(id), 40, 998, 342, 722, 212, HubUi.Pale, wrap: true);
        var buy = HubUi.Plate(board, "Construct", cost <= Expedition.Gold ? 0 : 6, 998, 558, 559, 132);
        HubUi.Text(buy, "Build", DataBook.Text("HubBuild.Buy", "Построить"), 43,
            175, 66, 256, 81, HubUi.Pale);
        HubUi.Price(buy, 405, 66, cost, width: 168);
        HubUi.Bind(buy, () =>
        {
            if (Expedition.Save(TryBuild(BootStrap.GameInfoManager.Pack, id)))
            {
                BootStrap.MusicManager.PlaySound("BuildHammer");
                visit();
            }
            else
            {
                HubUi.Alert(page, DataBook.Text("Temple.Gold", "Не хватает золота"));
            }
        });
    }
}
