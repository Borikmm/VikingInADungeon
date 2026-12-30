using System;
using TMPro;
using UnityEngine;

internal static class DeepGuide
{
    internal static string Title => DataBook.Text("Deep.Title", "Бездонное подземелье");

    internal static string Name(DeepTrial trial) => trial switch
    {
        DeepTrial.Bearer => DataBook.Text("Deep.Bearer", "Знаменосец"),
        DeepTrial.Rain => DataBook.Text("Deep.Rain", "Огненный дождь"),
        _ => DataBook.Text("Deep.Hunt", "Великая охота")
    };

    internal static string Rule(DeepTrial trial) => trial switch
    {
        DeepTrial.Bearer => DataBook.Format("Deep.BearerRule", $"Пока знаменосец жив, его соседи получают на {DeepRules.Shield}% меньше урона."),
        DeepTrial.Rain => DataBook.Format("Deep.RainRule", $"Каждые {DeepRules.RainEvery} хода огонь метит клетки. После следующего действия огонь ударит по всем, кто на них стоит."),
        _ => DataBook.Format("Deep.HuntRule", $"Каждый {DeepRules.HuntEvery}-й ход охотник может пройти две клетки подряд. Атакует он только один раз.")
    };

    internal static string Hint(DeepTrial trial) => trial switch
    {
        DeepTrial.Bearer => DataBook.Text("Deep.BearerHint", "Сначала сбей знамя или вымани врага из-под защиты"),
        DeepTrial.Rain => DataBook.Text("Deep.RainHint", "Уйди из-под огня. Попробуй заманить туда врага"),
        _ => DataBook.Text("Deep.HuntHint", "Смотри на следы. Две стрелки — охотник пройдёт две клетки")
    };

    internal static void Trial(RectTransform page, DeepTrial trial, Action close)
    {
        string lesson = trial switch
        {
            DeepTrial.Bearer => DataBook.Text("Deep.BearerLesson", "Убери знаменосца, и его соседи потеряют защиту"),
            DeepTrial.Rain => DataBook.Text("Deep.RainLesson", "У тебя есть ход. Уйди с отмеченной клетки"),
            _ => DataBook.Text("Deep.HuntLesson", "Две стрелки предупреждают о двойном шаге")
        };
        var slide = new LessonSlide(Name(trial), lesson, Rule(trial), Hint(trial),
            card => DeepScene.Draw(card, trial, null, 0));
        LessonCard.Show(page, new[] { slide }, close);
    }

    internal static void Talent(RectTransform page, Feat feat, TalentLesson lesson, Action close)
    {
        string caption = feat switch
        {
            Feat.HuntSeal => DataBook.Text("Deep.HuntSeal", "Бей других врагов, чтобы ранить цель с печатью"),
            Feat.ThunderRing => DataBook.Text("Deep.ThunderRing", "Пройди по трём разным клеткам"),
            Feat.SmokeTrail => DataBook.Text("Deep.SmokeTrail", "Оставь дым на пути выстрела"),
            Feat.ReturnBanner => DataBook.Text("Deep.ReturnBanner", "Победи троих и вернись за здоровьем до конца боя"),
            Feat.FlameLegacy => DataBook.Text("Deep.FlameLegacy", "Замани врагов на огненный след"),
            _ => ""
        };
        string usage = lesson.Usage == TalentLesson.State.Stored
            ? Feats.LegacyRank(1) + " · " + lesson.Card.Duration : lesson.Status;
        var slide = new LessonSlide(lesson.Card.Name, caption, lesson.Details, usage,
            card => DeepScene.Draw(card, DeepTrial.None, feat, Feats.Power(feat, lesson.Rank)));
        LessonCard.Show(page, new[] { slide }, close);
    }

    internal static void Show(RectTransform page, RunSkills skills, Action close)
    {
        var shade = SagaMenu.Art(page, null, true);
        shade.color = new Color32(2, 12, 21, 239);
        var panel = SagaHud.Image(page, "DeepIndex", HubBanners.Art(BannerArt.Guide)).rectTransform;
        SagaHud.Place(panel, .5f, .5f, 1594, 979);
        HubBanners.Text(panel, "Title", Title, 60, 797, 99, 1010, 100, HubBanners.Cream);
        HubUi.Action(panel, "DeepRules", 0, DataBook.Text("Deep.Rules", "Правила спуска"),
            797, 218, 640, 116, () => Read((root, done) =>
                LessonCard.Show(root, LessonBook.DeepRulesSlides(), done)));
        Heading("Trials", DataBook.Text("Deep.Trials", "Особые испытания"), 312);
        foreach (var trial in new[] { DeepTrial.Bearer, DeepTrial.Rain, DeepTrial.Hunt })
        {
            Item(trial.ToString(), Name(trial), DeepRules.Icon(trial), 797 + 426 * ((int)trial - 2), 427, 422,
                (root, done) => Trial(root, trial, done));
        }
        Heading("Legacy", DataBook.Text("Deep.Legacy", "Наследие Владыки"), 555);
        for (int i = 0; i < DeepRules.Legacy.Length; i++)
        {
            var feat = DeepRules.Legacy[i];
            var lesson = TalentLesson.ForFeat(skills, feat);
            Item(feat.ToString(), Feats.Name(feat), Feats.Icon(feat), 797 + 286 * (i - 2), 702, 278,
                lesson.Show, Feats.LegacyRank(lesson.Rank));
        }
        var back = HubBanners.Panel(panel, "DeepBack", BannerArt.Back, 797, 884);
        HubBanners.Text(back, "Label", DataBook.Text("LessonBook.38", "Назад"), 41, 214, 52, 213, 78, HubBanners.Cream);
        HubUi.Bind(back, () => close());

        void Heading(string id, string label, int y)
        {
            HubBanners.Text(panel, id, label, 46, 797, y, 1010, 64, SagaMenu.Gold);
        }

        void Item(string id, string label, Sprite icon, int x, int y, int width,
            Action<RectTransform, Action> open, string rank = null)
        {
            var tile = HubUi.Box(panel, "Deep-" + id, x, y, width, 188);
            HubUi.Art(tile, "Icon", icon, width / 2f, 58, 103, 103);
            HubUi.Text(tile, "Label", label, 33, width / 2f, 131, width - 8, 53, HubBanners.Cream);
            if (rank != null)
                HubUi.Text(tile, "Rank", rank, 25, width / 2f, 168, width - 8, 36, HubUi.Mint);
            HubUi.Bind(tile, () => Read(open));
        }

        void Read(Action<RectTransform, Action> open)
        {
            panel.gameObject.SetActive(false);
            var stage = SagaMenu.Place(SagaMenu.Create(page, "DeepReview"));
            open(stage, () =>
            {
                stage.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(stage.gameObject);
                panel.gameObject.SetActive(true);
            });
        }
    }
}
