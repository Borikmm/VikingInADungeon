using TMPro;
using UnityEngine;
using static Chronicle;

internal static class StatsWindow
{
    internal static void Entrance(RectTransform buttons)
    {
        var area = SagaMenu.Place(SagaMenu.Create(buttons, "Statistics"), .915f, .861f, .983f, .974f);
        var face = ForgeHud.Plate(area, "frame/enamel", false);
        for (int i = 0; i < 4; i++)
        {
            float x = .19f + i * .17f;
            var bar = SagaMenu.Place(SagaMenu.Create(area, "Bar" + i), x, .23f, x + .113f, .39f + .137f * i);
            SagaMenu.Art(bar, null).color = i == 3 ? HubUi.Mint : SagaMenu.Gold;
            var light = SagaMenu.Place(SagaMenu.Create(bar, "Glint"), 0, .87f, 1, 1);
            SagaMenu.Art(light, null).color = HubBanners.Cream;
        }
        HubUi.Bind(area, () => Show(buttons.parent)).targetGraphic = face;
    }

    private static void Show(Transform parent)
    {
        var pack = BootStrap.GameInfoManager.Pack;
        var stats = pack.Stats;
        var page = Open(parent, "Chronicle", DataBook.Text("Stats.Title", "Статистика"));
        var hero = Frame(page, "Hero", 374, 252, 625, 156, "frame/enamel");
        HeroPath favorite = stats.FavoritePath;
        bool archer = favorite is HeroPath.Sniper or HeroPath.Scout;
        if (favorite != HeroPath.None) Portrait(hero, 94, 78, 124, archer, favorite);
        else HubUi.Art(hero, "Unknown", HubArt.Trophy, 94, 78, 100, 100);
        Text(hero, "Label", DataBook.Text("Stats.Favorite", "Любимый путь"), 31, 394, 46, 410, HubUi.Frost);
        Text(hero, "Favorite", favorite != HeroPath.None ? PathGuide.PathName(favorite, archer) :
            DataBook.Text("Stats.Fresh", "Путь не выбран"), 47, 394, 103, 422, HubBanners.Gold);
        Highlight(922, HubArt.Trophy, DataBook.Text("Stats.Best", "Рекорд этажей"), pack.Journey.BestFloor);
        Highlight(1360, HubArt.Coin, DataBook.Text("Stats.Gold", "Золото за всё время"), stats.Gold);
        void Highlight(float x, Sprite icon, string label, long value)
        {
            var plate = Frame(page, "Highlight", x, 252, 412, 156, "frame/enamel");
            HubUi.Art(plate, "Icon", icon, 74, 79, 100, 100);
            Text(plate, "Category", label, 28, 264, 46, 260, HubUi.Frost);
            Text(plate, "Value", value.ToString(), 47, 264, 103, 264, HubBanners.Gold);
        }

        var log = Column(0, DataBook.Text("Stats.Runs", "Вылазки"));
        Row(log, 0, DataBook.Text("Stats.Starts", "Начато вылазок"), stats.Vikings + (HeroRoster.Archer ? stats.Archers : 0));
        Row(log, 1, DataBook.Text("Stats.Floors", "Этажей пройдено"), stats.Floors);
        Row(log, 2, DataBook.Text("Stats.Endless", "Из них после 100-го"), stats.EndlessFloors);
        Row(log, 3, DataBook.Text("Stats.Wins", "Побед на 100-м"), stats.Victories);
        Row(log, 4, DataBook.Text("Stats.Lost", "Поражений"), stats.Defeats);
        Row(log, 5, DataBook.Text("Stats.Restarts", "Перезапусков"), stats.Restarts);
        Row(log, 6, DataBook.Text("Stats.Revivals", "Возрождений"), stats.Revivals);
        Row(log, 7, DataBook.Text("Stats.Runes", "Собрано рун"), stats.Runes);
        Row(log, 8, DataBook.Text("Stats.Gems", "Добыто самоцветов"), stats.Gems);
        Row(log, 9, DataBook.Text("Stats.Used", "Потрачено припасов"), stats.Supplies);

        var kills = Column(1, DataBook.Text("Stats.Battle", "Враги"));
        Row(kills, 0, DataBook.Text("Stats.TotalKills", "Всего убито"), stats.Enemies);
        Row(kills, 1, DataBook.Text("Stats.Warrior", "Воины"), stats.Kills[(int)EnemyType.warrior]);
        Row(kills, 2, DataBook.Text("Stats.Archer", "Лучники"), stats.Kills[(int)EnemyType.archer]);
        Row(kills, 3, DataBook.Text("Stats.Mage", "Маги"), stats.Kills[(int)EnemyType.mag]);
        Row(kills, 4, DataBook.Text("Stats.Tank", "Щитоносцы"), stats.Kills[(int)EnemyType.tank]);
        Row(kills, 5, DataBook.Text("Stats.Brute", "Громилы"), stats.Kills[(int)EnemyType.brute]);
        Row(kills, 6, DataBook.Text("Stats.Killer", "Убийцы"), stats.Kills[(int)EnemyType.killer]);
        Row(kills, 7, DataBook.Text("Stats.Hounds", "Цепные псы"), stats.Hounds);
        Row(kills, 8, DataBook.Text("Stats.Boss", "Боссы"), stats.Bosses);
        Row(kills, 9, DataBook.Text("Stats.Rare", "Редких врагов"), stats.Rare);

        var paths = Column(2, DataBook.Text("Stats.Paths", "Герои и пути"));
        int row = 0;
        void PathRow(string title, long count) => Row(paths, row++, title, count, HeroRoster.Archer ? 45 : 67);
        PathRow(PathGuide.PathName(HeroPath.None, false), stats.Vikings);
        if (HeroRoster.Archer) PathRow(PathGuide.PathName(HeroPath.None, true), stats.Archers);
        for (int i = 1; i < stats.Paths.Length; i++)
        {
            var path = (HeroPath)i;
            if (HeroRoster.Allows(path)) PathRow(PathGuide.PathName(path, path is HeroPath.Scout or HeroPath.Sniper), stats.Paths[i]);
        }
        PathRow(DataBook.Text("Stats.Cards", "Выбрано карт"), stats.Rewards);
        PathRow(DataBook.Text("Stats.Rolls", "Перебросов"), stats.Rerolls);
        PathRow(DataBook.Text("Stats.Bought", "Покупок в лавках"), stats.Purchases);

        RectTransform Column(int i, string title)
        {
            var section = Frame(page, "Group" + i, 303 + i * 512, 637, 486, 550);
            Text(section, "Title", title, 39, 243, 47, 420, HubBanners.Gold);
            return section;
        }
    }

    private static void Row(Transform parent, int i, string title, long count, float spacing = 45)
    {
        float y = 104 + i * spacing;
        if (i % 2 == 0)
        {
            HubUi.Art(parent, "Stripe", null, 243, y, 440, spacing - 1).color = new Color32(74, 161, 206, 35);
        }
        Text(parent, "Key", title, 27, 185, y, 300, HubBanners.Cream, TextAlignmentOptions.MidlineLeft);
        Text(parent, "Value" + i, count.ToString(), 29, 391, y, 114, i == 0 ? SagaMenu.Gold : HubUi.Mint,
            TextAlignmentOptions.MidlineRight);
    }
}
