using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class LessonBook
{
    private static GameInfoManager Profile => BootStrap.GameInfoManager;

    internal static void Arrival(RectTransform page, Action close)
    {
        var shade = SagaMenu.Art(page, null, true);
        shade.color = new Color(.004f, .021f, .022f, 1);
        var ribbon = SagaHud.Image(page, "Objective", SagaArt.Trim(1)).rectTransform;
        SagaHud.Place(ribbon, .5f, .5f, 1560, 232);
        int goal = Campaign.Target(Campaign.CurrentFloor);
        bool endless = Campaign.CurrentFloor > Campaign.Last;
        var title = SagaHud.Text(ribbon, endless ? DataBook.Text("Legends.Endless", "Бесконечная вылазка") : DataBook.Format("LessonBook.01", $"Доберись до {goal}-го этажа"), 69);
        title.color = SagaMenu.Cream;
        SagaHud.Place(title.transform, .5f, .5f, 1030, 97, 0, 41);
        var line = SagaHud.Text(ribbon, endless ? DataBook.Text("Legends.Goal", "Каждый пройденный этаж идёт в зачёт") : DataBook.Text("LessonBook.02", "Победи босса!"), 48);
        LessonCard.Readable(line, 48);
        line.color = SagaMenu.Gold;
        SagaHud.Place(line.transform, .5f, .5f, 880, 78, 0, -49);
        var group = ribbon.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        ribbon.localScale = Vector3.one * .72f;
        DOTween.Sequence().SetLink(page.gameObject)
            .Append(shade.DOFade(.57f, .57f))
            .Join(group.DOFade(1, .41f))
            .Join(ribbon.DOScale(1, .54f).SetEase(Ease.OutBack, 1.15f))
            .AppendInterval(1.19f)
            .Append(group.DOFade(0, .34f))
            .Join(ribbon.DOAnchorPosY(65, .42f).SetEase(Ease.InQuad))
            .Join(shade.DOFade(0, .52f))
            .OnComplete(() => close());
    }

    private sealed class Entry
    {
        public readonly string Id;
        public readonly string Title;
        public readonly Sprite Picture;
        public readonly Action<RectTransform, Action> Open;

        internal Entry(string id, string title, Sprite picture, Action<RectTransform, Action> open)
        {
            Id = id;
            Title = title;
            Picture = picture;
            Open = open;
        }
    }

    private static Entry Topic(string id, string title, Sprite icon, params LessonSlide[] pages) =>
        new(id, title, icon, (panel, done) => LessonCard.Show(panel, pages, done));

    private static List<Entry> Basics(Player player)
    {
        var lessons = new List<Entry>();
        if (Profile.HasRead("Arrival"))
        {
            lessons.Add(new Entry("Arrival", DataBook.Text("LessonBook.03", "Цель вылазки"), SagaArt.Actor(5), Arrival));
        }
        if (Campaign.LegendsOpen)
        {
            lessons.Add(new Entry("Endless", DeepGuide.Title, Feats.Icon(Feat.FlameLegacy),
                (page, done) => DeepGuide.Show(page, player ? player.Build.Skills : null, done)));
        }
        var introduction = new List<LessonSlide>();
        bool legacy = !Profile.HasRead("Intro-Wake") && !Profile.HasRead("SkipBasics") &&
            AchievementsManager.Instance.CheckAchievement("Training");
        foreach (TutorManager.Beat beat in Enum.GetValues(typeof(TutorManager.Beat)))
        {
            bool previousPickup = beat == TutorManager.Beat.Found && Profile.HasRead("Intro-Noise");
            if (!legacy && !previousPickup && !Profile.HasRead("Intro-" + beat))
            {
                continue;
            }
            var (title, line) = TutorManager.Lines(beat);
            var art = beat switch
            {
                TutorManager.Beat.Wake => SagaArt.Actor(0),
                TutorManager.Beat.Axe or TutorManager.Beat.Found => SagaArt.Item(3),
                TutorManager.Beat.Walk or TutorManager.Beat.Approach => SagaArt.Symbol(0),
                TutorManager.Beat.Health or TutorManager.Beat.Danger => SagaArt.Item(8),
                TutorManager.Beat.Strike => SagaArt.Symbol(1),
                TutorManager.Beat.Victory or TutorManager.Beat.Leave => SagaArt.Item(2),
                _ => SagaArt.Actor(2)
            };
            introduction.Add(new LessonSlide(DataBook.Text("LessonBook.04", "Первые шаги"), title, line, "", card => LessonCard.Icon(card, art)));
        }
        if (introduction.Count > 0)
        {
            lessons.Add(Topic("Prologue", DataBook.Text("LessonBook.05", "Первые шаги"), SagaArt.Symbol(0), introduction.ToArray()));
        }
        var stats = new List<LessonSlide>();
        if (Profile.HasRead("EnemyHealth"))
        {
            stats.Add(new LessonSlide(DataBook.Text("LessonBook.06", "Здоровье врага"), DataBook.Text("LessonBook.07", "Сердце — здоровье."),
                DataBook.Text("LessonBook.08", "Нанеси столько урона,"), DataBook.Text("LessonBook.09", "чтобы победить скелета."), card => DrawStat(card, false)));
        }
        if (Profile.HasRead("EnemyDamage"))
        {
            stats.Add(new LessonSlide(DataBook.Text("LessonBook.10", "Сила врага"), DataBook.Text("LessonBook.11", "Меч — сила атаки."),
                DataBook.Text("LessonBook.12", "Столько урона скелет"), DataBook.Text("LessonBook.13", "нанесёт тебе за один удар."), card => DrawStat(card, true)));
        }
        if (stats.Count > 0)
        {
            lessons.Add(Topic("Stats", DataBook.Text("LessonBook.14", "Значки врага"), SagaArt.Item(8), stats.ToArray()));
        }
        if (Profile.HasRead("Exit"))
        {
            lessons.Add(Topic("Exit", DataBook.Text("LessonBook.15", "Лестница"), SagaArt.Item(2), new LessonSlide(DataBook.Text("LessonBook.16", "Лестница"), DataBook.Text("LessonBook.17", "Одолей всех врагов."),
                DataBook.Text("LessonBook.18", "Нажми на лестницу."), DataBook.Text("LessonBook.19", "Спустишься сразу, даже издалека!"), card => LessonCard.Icon(card, SagaArt.Item(2)))));
        }
        if (Profile.HasRead("Reward"))
        {
            lessons.Add(Topic("Reward", DataBook.Text("LessonBook.20", "Награды"), SagaArt.Item(7), new LessonSlide(DataBook.Text("LessonBook.21", "Награды"), DataBook.Text("LessonBook.22", "За каждый этаж — награда!"),
                DataBook.Text("LessonBook.23", "Выбери одну карту.") + " " + RunGuidance.TalentDuration, DataBook.Text("LessonBook.24", "Глаз покажет героя и поле."), card => LessonCard.Icon(card, SagaArt.Item(7)))));
        }
        if (Profile.HasRead("Tasks"))
        {
            lessons.Add(Topic("Tasks", DataBook.Text("LessonBook.25", "Квесты"), SagaArt.Landscape(0), new LessonSlide(DataBook.Text("LessonBook.26", "Твои квесты"),
                DataBook.Text("LessonBook.27", "Выполняй их, чтобы открывать награды."), DataBook.Text("LessonBook.28", "Шкала показывает, сколько осталось."),
                DataBook.Text("LessonBook.29", "Снизу подписано, что откроется."), card => LessonCard.Icon(card, SagaArt.TaskPanel))));
        }
        if (Profile.HasRead("Danger"))
        {
            lessons.Add(Topic("Danger", DataBook.Text("LessonBook.30", "Дальность атаки"), EnemyAlmanac.Illustration(EnemyType.archer), TacticsLesson.Danger));
        }
        if (Profile.HasRead("AxeThrow"))
        {
            lessons.Add(Topic("AxeThrow", DataBook.Text("LessonBook.31", "Бросок топора"), SagaArt.Symbol(2), TacticsLesson.Throw));
        }
        if (Profile.HasRead("Armor"))
        {
            lessons.Add(Topic("Armor", ArmorLesson.Slide.Heading, RewardArt.Armor, ArmorLesson.Slide));
        }
        if (Profile.HasRead("ShopLesson"))
        {
            lessons.Add(Topic("ShopLesson", DataBook.Text("LessonBook.32", "Хаб и покупки"), HubArt.Coin, HubLesson.Slides()));
        }
        return lessons;
    }

    internal static LessonSlide[] DeepRulesSlides()
    {
        var title = DeepGuide.Title;
        return new[]
        {
                new LessonSlide(title,
                    DataBook.Text("Endless.Descend", "За 100-м этажом путь продолжается."),
                    DataBook.Text("Endless.Cards", "«Заточка» и «Закалка» доступны всегда."),
                    DataBook.Text("Endless.Growth", "Их можно брать сколько угодно раз."),
                    card => LessonCard.Icon(card, SagaArt.Item(7))),
                new LessonSlide(DataBook.Text("Endless.Healing", "Лечение"),
                    DataBook.Text("Endless.Kill", "Гибель врага восстановит 1 ед. здоровья."),
                    DataBook.Format("Endless.KillStep", $"Через каждые {Endless.KillInterval} этажей ещё +1."),
                    DataBook.Text("Endless.Double", "Берсерк получает вдвое больше."),
                    card => LessonCard.Icon(card, SagaArt.Item(8))),
                new LessonSlide(DataBook.Text("Endless.Danger", "Сила врагов"),
                    DataBook.Format("Endless.EnemyHealth", $"Каждые {Endless.HealthInterval} этажа у врагов +1 к здоровью."),
                    DataBook.Format("Endless.EnemyAttack", $"Каждые {Endless.DamageInterval} этажей +1 к атаке."),
                    DataBook.Format("Endless.RestGuide", $"Спуск восстановит {Endless.RecoveryPercent}% запаса здоровья."),
                    card => DrawStat(card, true)),
                new LessonSlide(DataBook.Text("Deep.Record", "Рекорд в Храме Легенд"),
                    DataBook.Text("Deep.Clear", "В зачёт идёт только зачищенный этаж."),
                    DataBook.Text("Deep.Deeper", "Спускайся глубже, чтобы побить свой рекорд."),
                    DataBook.Text("Deep.Start", "Новую вылазку начнёшь с первого этажа."),
                    card => LessonCard.Icon(card, HubArt.Trophy))
        };
    }

    private static void DrawStat(Transform card, bool damage)
    {
        var board = LessonCard.Example(card);
        var (hp, power) = EnemyRanks.Stats(EnemyType.warrior, 1);
        var plate = EnemyStatPlate.Create(board, 1, hp, power);
        SagaHud.Place(plate, .5f, .5f, 456, 129);
        EnemyStatPlate.Highlight(plate, damage);
    }

    private static List<Entry> Heroes(Player player)
    {
        var lessons = new List<Entry>();
        void Add(HeroPath path, bool archer)
        {
            if (archer && !HeroRoster.Archer) return;
            var id = PathGuide.Key(path, archer);
            if (!Profile.HasRead(id))
            {
                return;
            }
            var icon = archer ? SagaArt.Portrait(1) : SagaArt.VikingPortrait(path);
            lessons.Add(new Entry(id, PathGuide.PathName(path, archer), icon,
                (page, done) => page.gameObject.AddComponent<PathGuide>().ShowPath(path, archer, player, done)));
        }

        Add(HeroPath.None, false);
        Add(HeroPath.None, true);
        foreach (HeroPath path in Enum.GetValues(typeof(HeroPath)))
        {
            if (path != HeroPath.None)
            {
                Add(path, path is HeroPath.Scout or HeroPath.Sniper);
            }
        }
        return lessons;
    }

    private static List<Entry> Enemies(Player player)
    {
        var lessons = new List<Entry>();
        foreach (var type in new[] { EnemyType.warrior, EnemyType.tank, EnemyType.archer, EnemyType.killer,
                     EnemyType.brute, EnemyType.mag, EnemyType.Boss })
        {
            if (Profile.HasEncountered(type))
            {
                lessons.Add(new Entry(type.ToString(), EnemyAlmanac.ReadEntry(type).title, EnemyAlmanac.Illustration(type),
                    (page, done) => EncounterGuide.Show(page, type, player, done, true)));
            }
        }
        return lessons;
    }

    private static List<Entry> Talents(Player player)
    {
        var entries = new List<Entry>();
        var lessons = new List<TalentLesson>();
        TalentLesson.Collect(lessons, player, true);
        foreach (var lesson in lessons)
        {
            var card = lesson.Card;
            entries.Add(new Entry(card.Id, card.Name, card.Icon(), lesson.Show));
        }
        return entries;
    }

    private static List<Entry> Discoveries()
    {
        var lessons = new List<Entry>();
        var discoveries = Resources.LoadAll<AchievementData>("Assets/Achivements")
            .Where(item => item.unlockPages != null && item.unlockPages.Length > 0 &&
                AchievementsManager.Instance.CheckAchievement(item.id))
            .OrderBy(item => item.RecommendedFloor).ThenBy(item => item.id);
        foreach (var achievement in discoveries)
        {
            foreach (var page in achievement.unlockPages)
            {
                if (page.IsEnemy)
                {
                    continue;
                }
                var lines = (page.tip ?? "").Split(new[] { '\n' }, 2);
                var icon = page.Icon;
                var lesson = new LessonSlide(page.title, lines[0], lines.Length > 1 ? lines[1] : "",
                    page.bonus ?? "", card => LessonCard.Icon(card, icon));
                lessons.Add(Topic(achievement.id + "-" + page.art, page.title, icon, lesson));
            }
        }
        return lessons;
    }

    internal static void Show(RectTransform page, Player player, Action close)
    {
        var shade = SagaMenu.Art(page, null, true);
        shade.color = new Color32(3, 17, 22, 151);
        var panel = SagaHud.Image(page, "Index", HubBanners.Art(BannerArt.Guide)).rectTransform;
        SagaHud.Place(panel, .5f, .5f, 1594, 979);
        HubBanners.Panel(panel, "LeftShield", BannerArt.Shield, 510, 100);
        var right = HubBanners.Panel(panel, "RightShield", BannerArt.Shield, 1084, 100);
        right.localScale = new Vector3(-1, 1, 1);
        HubBanners.Text(panel, "Heading", DataBook.Text("LessonBook.33", "Справочник"),
            63, 797, 99, 446, 103, HubBanners.Cream);
        var entries = new[] { Basics(player), Heroes(player), Enemies(player), Discoveries(), Talents(player) };
        string[] labels = { DataBook.Text("LessonBook.34", "Уроки"), DataBook.Text("LessonBook.35", "Герои"), DataBook.Text("LessonBook.36", "Враги"), DataBook.Text("LessonBook.37", "Открытия"), TalentLesson.Title };
        var tabs = new Button[entries.Length];
        var captions = new TMP_Text[entries.Length];
        RectTransform list = null;
        bool reading = false;
        for (int i = 0; i < entries.Length; i++)
        {
            int tab = i;
            var button = HubBanners.Panel(panel, "LessonsTab" + i, BannerArt.Tab, 222 + 285.6f * i, 230);
            captions[i] = HubBanners.Text(button, "Label", labels[i], 35, 138, 45, 237, 65, HubBanners.Cream);
            tabs[i] = HubUi.Bind(button, () => Select(tab));
        }
        var back = HubBanners.Panel(panel, "LessonsBack", BannerArt.Back, 797, 884);
        HubBanners.Text(back, "Label", DataBook.Text("LessonBook.38", "Назад"),
            41, 214, 52, 213, 78, HubBanners.Cream);
        HubUi.Bind(back, () =>
        {
            if (reading)
            {
                return;
            }
            reading = true;
            close();
        });
        Select(0);

        void Select(int tab)
        {
            if (reading)
            {
                return;
            }
            if (list)
            {
                list.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(list.gameObject);
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].image.sprite = HubBanners.Art(tab == i ? BannerArt.Selected : BannerArt.Tab);
                captions[i].color = tab == i ? HubBanners.Ink : HubBanners.Cream;
            }
            var backdrop = SagaHud.Image(panel, "LessonsList", null);
            backdrop.color = Color.clear;
            backdrop.raycastTarget = true;
            list = backdrop.rectTransform;
            SagaHud.Place(list, .5f, .5f, 1440, 508, 0, -60);
            list.gameObject.AddComponent<RectMask2D>();
            var rows = entries[tab];
            if (rows.Count == 0)
            {
                HubBanners.Text(list, "Empty", DataBook.Text("LessonBook.39", "Здесь появятся пройденные уроки."),
                    47, 720, 254, 1280, 132, HubBanners.Cream);
                return;
            }
            var content = ScrollContent(list, rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var button = HubBanners.Panel(content, "Replay-" + row.Id, BannerArt.Row,
                    i % 2 == 0 ? 334 : 1042, 63.5f + 127 * (i / 2));
                HubUi.Bind(button, () => Replay(row));
                var label = HubBanners.Text(button, "Label", row.Title, 38, 383, 61, 468, 78, HubBanners.Cream);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                GuideIllustration.Picture(button, "Symbol", row.Picture, new Vector2(-269, 1), 78);
            }
        }

        void Replay(Entry lesson)
        {
            if (reading)
            {
                return;
            }
            reading = true;
            list.GetComponent<ScrollRect>().StopMovement();
            panel.gameObject.SetActive(false);
            var stage = SagaMenu.Place(SagaMenu.Create(page, "Review-" + lesson.Id));
            lesson.Open(stage, () =>
            {
                stage.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(stage.gameObject);
                panel.gameObject.SetActive(true);
                reading = false;
            });
        }
    }

    private static RectTransform ScrollContent(RectTransform viewport, int count)
    {
        float height = Mathf.Max(viewport.rect.height, ((count + 1) / 2) * 127);
        var content = SagaMenu.Create(viewport, "LessonsContent");
        SagaHud.Place(content, .5f, 1, 1400, height);
        content.pivot = new Vector2(.5f, 1);
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 100;
        if (height <= viewport.rect.height)
        {
            return content;
        }

        var track = SagaHud.Image(viewport, "LessonsScrollbar", null);
        SagaHud.Place(track.transform, 1, .5f, 13, viewport.rect.height - 8, -8);
        track.raycastTarget = true;
        track.color = new Color32(3, 14, 24, 255);
        var handle = SagaHud.Image(track.transform, "Handle", null);
        handle.color = SagaMenu.Gold;
        handle.raycastTarget = true;
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = SagaMenu.Place(handle.transform);
        scrollbar.targetGraphic = handle;
        scroll.verticalScrollbar = scrollbar;
        return content;
    }
}
