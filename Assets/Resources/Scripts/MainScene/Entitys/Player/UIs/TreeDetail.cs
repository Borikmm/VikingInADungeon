using System;
using UnityEngine;
using static AshArt;

internal static class TreeDetail
{
    private static readonly string[] Numerals = { "I", "II", "III", "IV" };

    internal static void Show(RectTransform panel, TreeEntry entry, TalentNode node, Action<TalentNode> preview)
    {
        var old = panel.Find("Detail");
        if (old)
        {
            old.name = "Previous";
            old.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(old.gameObject);
        }
        var card = SagaMenu.Place(SagaMenu.Create(panel, "Detail"));
        string path = DataBook.Text("TreeView.12", "Путь героя");
        string family = !node.Known ? DataBook.Text("TreeView.Locked", "Закрыто")
            : node.ParentId == null ? DataBook.Text("TreeView.Hero", "Герой")
            : entry.IsBranch ? path
            : entry.IsBoost ? DataBook.Text("RewardCard.Boost", "Усиление")
            : node.Path == HeroPath.None ? DataBook.Text("TreeView.CommonTalent", "Общий талант")
            : PathGuide.PathName(node.Path, node.Path is HeroPath.Scout or HeroPath.Sniper);
        Part(card, "ornament/flank", 79, 47, 68, 3);
        Part(card, "ornament/flank", 399, 47, 68, 3, true);
        Label(card, "Family", family, 24, 239, 47, 238, 34, Gold);
        Part(card, "relic/rays", 239, 160, 242, 242);
        Part(card, "relic/light", 239, 160, 242, 242);
        Part(card, "relic/band", 239, 160, 166, 166);
        Medal(card, node, "relic", "selected", 239, 160, 150);
        string title = node.Known ? node.Name : DataBook.Text("TreeView.07", "Ещё закрыто");
        Label(card, "TreeTitle", title, title.Length > 14 ? 35 : 43, 239, 282, 414, 58, Cream);

        string status = node.Legacy && node.Known ? node.LegacyLabel + " · " +
            (node.Active ? DataBook.Text("TreeView.09", "В этой вылазке") : DataBook.Text("TreeView.10", "Открыто ранее"))
            : node.Active
            ? node.MaxRank > 1 ? DataBook.Format("TreeView.22", $"В вылазке · Ур. {node.Rank}/{node.MaxRank}")
            : node.Count > 1 ? DataBook.Format("TreeView.08", $"В этой вылазке ×{node.Count}")
            : DataBook.Text("TreeView.09", "В этой вылазке")
            : node.Known ? DataBook.Text("TreeView.10", "Открыто ранее") : DataBook.Text("TreeView.11", "Неизвестно");
        float width = Mathf.Clamp(70 + status.Length * 12, 210, 410);
        Part(card, node.Active ? "badge/status-live" : "badge/status", 239, 339, width, 42);
        bool emblem = node.Active || !node.Known;
        if (emblem)
        {
            Part(card, node.Active ? "glyph/check-mint" : "glyph/lock-steel", 266 - width / 2, 339, 22, 22);
        }
        Label(card, "TreeStatus", status, 21, emblem ? 252 : 239, 339, width - (emblem ? 60 : 27), 36,
            node.Active ? Mint : Cream);

        bool ranks = node.Known && entry.Levels.Count > 1;
        if (ranks)
        {
            for (int i = 0; i < entry.Levels.Count; i++)
            {
                var level = entry.Levels[i];
                float x = 239 + 74 * (i - (entry.Levels.Count - 1) * .5f);
                string style = !level.Known ? "locked" : level == node ? "selected" : "standard";
                var rank = Part(card, "rank/" + style, x, 392, 64, 43);
                rank.name = "TreeRank-" + level.Id;
                if (level.Known)
                {
                    Label(rank.transform, "Value", Numerals[i], 23, 32, 21.5f, 52, 33, level == node ? Ink : Cream);
                }
                else
                {
                    Part(rank.transform, "glyph/lock-steel", 32, 21.5f, 23, 26);
                }
                TreeTouch.Bind(rank.rectTransform, () => preview(level)).interactable = level.Known;
            }
        }
        else
        {
            Part(card, "ornament/joiner", 239, 387, 323, 18);
        }

        string effect = node.Effect;
        string description = node.Description;
        string footer = node.Warning ?? node.Duration;
        if (!node.Known)
        {
            effect = entry.IsBranch ? path : DataBook.Text("TreeView.13", "Новое умение");
            description = entry.IsBranch
                ? DataBook.Text("TreeView.14", "Выбери этот путь перед пятым этажом, чтобы узнать его особенности.")
                : DataBook.Text("TreeView.15", "Выбери эту карту после боя. Тогда здесь появится её описание.");
            footer = DataBook.Text("TreeView.16", "Открытия сохраняются");
        }
        footer ??= node.ParentId == null ? DataBook.Text("TreeView.16", "Открытия сохраняются")
            : DataBook.Text("VikingRewardsManager.02", "До конца забега");
        bool longer = description?.Length > 94 || footer.Length > 45;
        float start = ranks ? 425 : 407;
        Label(card, "TreeEffect", Mark(effect), longer ? 28 : 31, 239, start + 35, 414, 70, Gold, true);
        float top = start + 75;
        Label(card, "TreeDescription", Mark(description), longer ? 22 : 25, 239, (top + 641) / 2,
            414, 641 - top, Cream, true);
        Part(card, "ornament/footer-line", 239, 649, 400, 1);
        Part(card, node.Warning == null ? "glyph/hour-gold" : "glyph/hour-warn", 66, 685, 25, 29);
        Label(card, "TreeFooter", Mark(footer), longer ? 19 : 21, 256, 685, 341, 58,
            node.Warning == null ? Gold : HubUi.Ember, true);
    }
}
