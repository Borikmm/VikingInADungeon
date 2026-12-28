using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SagaMenu;

internal static class TaskDetails
{
    internal static string QuestLabel => DataBook.Text("tasks25.quest", "Квест");
    internal static Sprite Scroll => ForgeHud.Get("buttons/scroll");
    internal static string GoldLabel(int coins) => DataBook.Format("tasks25.gold", $"+{coins} золота");

    private static string DifficultyLabel(QuestDifficulty difficulty) => difficulty switch
    {
        QuestDifficulty.Hard => DataBook.Text("tasks25.hard", "Сложный"),
        QuestDifficulty.Medium => DataBook.Text("tasks25.medium", "Средний"),
        _ => DataBook.Text("tasks25.easy", "Лёгкий")
    };

    private readonly struct Prize
    {
        internal readonly Sprite Icon;
        internal readonly string Title;
        internal readonly Rarity Tier;

        internal readonly bool Preview;

        internal Prize(Sprite icon, string title, Rarity tier, bool preview = false)
        {
            Icon = icon;
            Title = title;
            Tier = tier;
            Preview = preview;
        }
    }

    private static List<Prize> Prizes(AchievementData task)
    {
        var result = new List<Prize>();
        if (task.unlockPages != null)
        {
            foreach (var page in task.unlockPages)
            {
                var rarity = page.art switch
                {
                    UnlockPage.Emblem.Forge or UnlockPage.Emblem.Horn => Rarity.Epic,
                    UnlockPage.Emblem.Paths or UnlockPage.Emblem.Boss => Rarity.Legendary,
                    UnlockPage.Emblem.Chandelier or UnlockPage.Emblem.Knife or UnlockPage.Emblem.Axe => Rarity.Rare,
                    UnlockPage.Emblem.Ice or UnlockPage.Emblem.Abyss or UnlockPage.Emblem.Chasm => Rarity.Unusual,
                    _ => Rarity.Common
                };
                result.Add(new Prize(page.Icon ?? SagaArt.Item(7), page.title, rarity));
            }
        }
        switch (task.id)
        {
            case "Stage5":
            case "Stage10":
                result.Add(new Prize(SagaArt.Item(8), DataBook.Text("tasks17.heart", "+1 к здоровью Викинга"), Rarity.Rare));
                break;
            case "Finall":
                result.Add(new Prize(SagaArt.Item(7), DataBook.Text("tasks17.choice", "+1 карта на выбор"), Rarity.Legendary));
                break;
            case "HubGold":
                result.Add(new Prize(HubArt.Stall(0), DataBook.Text("tasks17.hub", "Хаб после гибели или из паузы"), Rarity.Legendary));
                break;
            case "FirstBlood":
                result.Add(new Prize(SagaArt.Landscape(0), DataBook.Text("tasks17.crates", "Ящики на этажах"), Rarity.Common));
                break;
            case "Training":
                result.Add(new Prize(SagaArt.Actor(0), DataBook.Text("SagaMenu.15", "Викинг"), Rarity.Common));
                break;
            case "ArcherPlayerClass":
                result.Add(new Prize(SagaArt.Actor(1), DataBook.Text("SagaMenu.18", "Лучник"), Rarity.Legendary));
                break;
        }
        if (task.OpensQuest)
        {
            result.Add(new Prize(Scroll, QuestLabel, Rarity.Common, true));
        }
        if (task.GoldReward > 0)
        {
            Rarity tier = task.Difficulty switch
            {
                QuestDifficulty.Hard => Rarity.Legendary,
                QuestDifficulty.Medium => Rarity.Rare,
                _ => Rarity.Common
            };
            result.Add(new Prize(HubArt.Coin, GoldLabel(task.GoldReward), tier, true));
        }
        return result;
    }

    internal static void Open(Transform page, AchievementData task, float progress)
    {
        if (page.Find("TaskDetails"))
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Button");
        var root = Place(Create(page, "TaskDetails"));
        Art(root, null, true).color = new Color32(1, 10, 15, 243);
        bool done = progress >= task.maxProgress;
        var panel = Place(Create(root, "DetailPanel"), .08f, .03f, .92f, .97f);
        var header = Place(Create(panel, "Header"), .22f, .832f, .78f, .984f);
        Art(header, SagaArt.Frame(1));
        string caption = done ? DataBook.Text("tasks17.done", "Квест выполнен") :
            DataBook.Format("tasks17.progress", $"Квест  ·  {(int)progress} / {(int)task.maxProgress}");
        if (!task.hiddenArchivement)
        {
            caption += "  ·  " + DifficultyLabel(task.Difficulty);
        }
        Label(Place(Create(header, "Progress"), .1f, .06f, .9f, .94f), caption, 62, Gold);
        var title = Label(Place(Create(panel, "Condition"), .035f, .684f, .965f, .824f),
            task.description, 45, Cream);
        title.font = SagaHud.Readable;
        title.fontStyle = FontStyles.Bold;
        title.textWrappingMode = TextWrappingModes.Normal;
        var rewards = Prizes(task);
        float step = Mathf.Min(.282f, .96f / Mathf.Max(1, rewards.Count));
        float half = step * .45f;
        for (int i = 0; i < rewards.Count; i++)
        {
            float x = .5f + (i - (rewards.Count - 1) * .5f) * step;
            Draw(Place(Create(panel, "Prize" + i), x - half, .173f, x + half, .674f),
                rewards[i], done || rewards[i].Preview, i);
        }
        var back = Place(Create(panel, "TaskBack"), .32f, .016f, .68f, .144f);
        Action(back, DataBook.Text("AchivementUI.02", "Назад"), 0);
        back.GetComponent<Button>().onClick.AddListener(() =>
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        });
        panel.localScale = Vector3.one * .86f;
        panel.DOScale(1, .2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(root.gameObject);
    }

    private static void Draw(RectTransform slot, Prize prize, bool done, int index)
    {
        Color color = prize.Tier switch
        {
            Rarity.Legendary => new Color32(255, 66, 45, 255),
            Rarity.Epic => new Color32(207, 113, 255, 255),
            Rarity.Rare => new Color32(93, 196, 255, 255),
            Rarity.Unusual => new Color32(76, 254, 152, 255),
            _ => new Color32(255, 218, 90, 255)
        };
        bool legendary = prize.Tier == Rarity.Legendary;
        var halo = Art(Place(Create(slot, "Halo"), -.08f, .12f, 1.08f, 1.08f), RewardArt.Halo);
        halo.preserveAspect = true;
        halo.color = color;
        halo.DOFade(.46f, .79f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true).SetLink(slot.gameObject, LinkBehaviour.KillOnDisable);
        for (int j = 0; j < (legendary ? 16 : 7); j++)
        {
            float x = .5f + (j % 2 == 0 ? 1 : -1) * (.27f + j % 4 * .04f);
            var spark = Art(Place(Create(slot, "Spark"), x - .027f, .33f, x + .027f, .39f), RewardArt.Spark);
            spark.color = color;
            spark.preserveAspect = true;
            spark.rectTransform.localScale = Vector3.zero;
            DOTween.Sequence().SetUpdate(true).SetLink(slot.gameObject, LinkBehaviour.KillOnDisable)
                .Append(spark.rectTransform.DOScale(legendary ? 1.42f : 1f, .32f))
                .Append(spark.rectTransform.DOScale(0, .62f))
                .Insert(0, spark.rectTransform.DOAnchorPosY(230 + 25 * (j % 3), .94f).SetEase(Ease.Linear))
                .SetDelay(.082f * j).SetLoops(-1);
        }

        var token = Place(Create(slot, done ? "Known" : "Mystery"), .205f, .36f, .795f, .884f);
        if (done)
        {
            Art(token, prize.Icon).preserveAspect = true;
        }
        else
        {
            var mark = Label(token, "?", 211, Cream);
            mark.font = SagaHud.Readable;
            mark.fontStyle = FontStyles.Bold;
        }
        token.DOAnchorPosY(16, .69f + .07f * index).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(slot.gameObject, LinkBehaviour.KillOnDisable);
        var label = Label(Place(Create(slot, "Rarity"), .005f, .018f, .995f, .307f),
            done ? prize.Title : RewardArt.Tier(prize.Tier), 39, color);
        label.font = SagaHud.Readable;
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.Normal;
    }
}
