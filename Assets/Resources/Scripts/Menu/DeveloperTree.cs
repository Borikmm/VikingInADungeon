#if UNITY_EDITOR || VIKING_PLAYTEST
using System;
using System.Linq;
using TMPro;
using UnityEngine;

internal static class DeveloperTree
{
    internal static void Draw(RectTransform layout, DeveloperRanks ranks, HeroPath path, bool archer,
        bool strong, DeveloperTalent selected, Action<DeveloperTalent, int> change)
    {
        var talents = DeveloperTalent.For(path).ToArray();
        string hero = PathGuide.PathName(path, archer);
        Chronicle.Portrait(layout, 99, 69, 92, archer, path);
        Chronicle.Text(layout, "DevTreeTitle", $"Таланты  ·  {hero}", 46, 534, 64, 734, SagaMenu.Gold,
            TextAlignmentOptions.MidlineLeft);
        Chronicle.Text(layout, "DevTreeCount", $"Выбрано  {ranks.Count(path, strong)}", 32, 995, 68, 308, HubUi.Mint);
        var tree = Chronicle.Frame(layout, "DevTree", 602, 594, 1146, 912);
        var links = HubUi.Box(tree, "DevLinks", 573, 456, 1146, 912).gameObject.AddComponent<TreeLinks>();
        links.raycastTarget = false;
        var shared = talents.Where(t => t.Path == HeroPath.None && t.Group == 0).ToArray();
        var special = talents.Where(t => t.Path != HeroPath.None).ToArray();
        if (special.Length > 0) Row(hero, special, 573, 118, 1104);
        else Chronicle.Text(tree, "DevPathHint", "Таланты пути откроются после выбора пути", 35, 573, 120, 1040, HubUi.Frost);
        int split = (shared.Length + 1) / 2;
        Row("Общие таланты", shared.Take(split).ToArray(), 573, 323, 1104);
        Row("Общие таланты и Наследие Владыки", shared.Skip(split).ToArray(), 573, 528, 1104);
        Row("9-й этаж  ·  один на выбор", talents.Where(t => t.Group == 1).ToArray(), 296, 733, 536);
        Row("17-й этаж  ·  один на выбор", talents.Where(t => t.Group == 2).ToArray(), 850, 733, 536);
        Chronicle.Text(tree, "DevGuide", "Нажатие на талант повышает ранг. После максимума талант отключается.",
            25, 573, 862, 1084, HubUi.Pale);
        Details(layout, selected, path, ranks.Rank(selected, strong), change);

        void Row(string caption, DeveloperTalent[] nodes, float center, float y, float width)
        {
            float gap = Mathf.Min(width / nodes.Length, 188);
            float first = center - gap * (nodes.Length - 1) / 2;
            Chronicle.Text(tree, "DevBranch", caption, 27, center, y - 79, width - 18, SagaMenu.Gold);
            links.Add(true, false, new Vector2(first, y - 49), new Vector2(2 * center - first, y - 49));
            for (int i = 0; i < nodes.Length; i++)
            {
                var talent = nodes[i];
                float x = first + i * gap;
                int rank = ranks.Rank(talent, strong);
                bool active = rank > 0;
                bool focused = selected == talent;
                links.Add(true, active, new Vector2(x, y - 49), new Vector2(x, y));
                var button = HubUi.Box(tree, "DevFeat-" + talent.Id, x, y + 31, gap - 5, 151);
                float mid = (gap - 5) / 2;
                HubUi.Plate(button, "DevFrame", focused ? 1 : active ? 0 : 4, mid, 48, 101, 91);
                HubUi.Art(button, "Icon", talent.Card(1).Icon(), mid, 46, 75, 75);
                var color = focused ? SagaMenu.Gold : active ? HubUi.Mint : HubUi.Pale;
                string state = talent.Excluded(path) ? "вне пула" : talent.Group is 3 or 4 ? "выбор" : "";
                Chronicle.Text(button, "Name", talent.Title, 23, mid, 107, gap - 8, color);
                Chronicle.Text(button, "Rank", talent.Legacy ? $"{rank}/∞" : $"{state}  {rank}/{talent.Max}".Trim(), 22, mid, 133, gap - 8,
                    talent.Excluded(path) ? HubUi.Ember : active ? HubUi.Mint : HubUi.Frost);
                HubUi.Bind(button, () => change(talent, talent.Legacy ? rank + 1 : (rank + 1) % (talent.Max + 1)));
            }
        }
    }

    private static void Details(Transform layout, DeveloperTalent talent, HeroPath path, int current,
        Action<DeveloperTalent, int> change)
    {
        int rank = Mathf.Max(current, 1);
        var card = talent.Card(rank);
        var panel = Chronicle.Frame(layout, "DevDetails", 1542, 594, 694, 912);
        HubUi.Art(panel, "DevDetailIcon", card.Icon(), 106, 101, 131, 131);
        string source = talent.Path == HeroPath.None ? "Оба героя" : PathGuide.PathName(talent.Path, false);
        Chronicle.Text(panel, "DevSource", source + "  ·  " + talent.RarityName(rank), 26, 416, 64, 448, HubUi.Frost);
        Chronicle.Text(panel, "DevName", talent.Title, 44, 416, 120, 456, SagaMenu.Gold);
        string status = current == 0 ? "Не выбран  ·  показан ранг 1" :
            talent.Legacy ? $"Ранг {current} / ∞" : $"Ранг  {current} / {talent.Max}";
        Chronicle.Text(panel, "DevStatus", status, 29, 347, 198, 606, HubUi.Mint);
        int[] presets = talent.Legacy ? new[] { 0, 1, 5, 10, 11, 20, 100 } : null;
        int count = presets?.Length ?? talent.Max + 1;
        float step = 610f / count;
        for (int i = 0; i < count; i++)
        {
            int target = presets?[i] ?? i;
            HubUi.Action(panel, "DevRank" + target, current == target ? 0 : 4, target == 0 ? "Выкл." : target.ToString(),
                347 + step * (i - (count - 1) / 2f), 266, step - 5, 82, () => change(talent, target));
        }
        Chronicle.Text(panel, "DevEffect", card.Effect, 31, 347, 350, 616, SagaMenu.Gold);
        Paragraph("DevDescription", card.Description, 426, 111, 28, HubUi.Pale);
        string details = talent.Skill.HasValue ? card.Duration : "До конца вылазки";
        Chronicle.Text(panel, "DevUsage", details + $"  ·  вес {talent.Weight(rank)}", 25, 347, 512, 612, HubUi.Mint);
        Chronicle.Text(panel, "DevCode", "Расчёт  ·  " + card.Id, 28, 347, 577, 612, SagaMenu.Gold);
        Paragraph("DevFormula", DeveloperRules.Explain(talent, rank), 669, 145, 26, HubUi.Pale);
        string requirement = talent.Excluded(path)
            ? "После выбора Метателя этот талант больше не выпадает. Уже полученный ранг сохраняется."
            : talent.Availability;
        Paragraph("DevRequirement", requirement, 812, 110, 26, talent.Excluded(path) ? HubUi.Ember : HubUi.Frost);

        void Paragraph(string key, string text, float y, float h, float size, Color tint)
        {
            HubUi.Text(panel, key, text, size, 347, y, 606, h, tint, wrap: true).fontSizeMin = 18;
        }
    }
}
#endif
