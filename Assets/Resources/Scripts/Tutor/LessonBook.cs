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
        var title = SagaHud.Text(ribbon, DataBook.Format("LessonBook.01", $"Доберись до {goal}-го этажа"), 69);
        title.color = SagaMenu.Cream;
        SagaHud.Place(title.transform, .5f, .5f, 1030, 97, 0, 41);
        var line = SagaHud.Text(ribbon, DataBook.Text("LessonBook.02", "Победи босса!"), 48);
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

    private static List<Entry> Basics()
    {
        var lessons = new List<Entry>();
        if (Profile.HasRead("Arrival"))
        {
            lessons.Add(new Entry("Arrival", DataBook.Text("LessonBook.03", "Цель вылазки"), SagaArt.Actor(5), Arrival));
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
                DataBook.Text("LessonBook.23", "Выбери одну карту."), DataBook.Text("LessonBook.24", "Глаз покажет героя и поле."), card => LessonCard.Icon(card, SagaArt.Item(7)))));
        }
        if (Profile.HasRead("Tasks"))
        {
            lessons.Add(Topic("Tasks", DataBook.Text("LessonBook.25", "Квесты"), SagaArt.Landscape(0), new LessonSlide(DataBook.Text("LessonBook.26", "Твои квесты"),
                DataBook.Text("LessonBook.27", "Выполняй их, чтобы открывать награды."), DataBook.Text("LessonBook.28", "Шкала показывает, сколько осталось."),
                DataBook.Text("LessonBook.29", "Снизу подписано, что откроется."), card => LessonCard.Icon(card, SagaArt.TaskPanel))));
        }
        if (Profile.HasRead("Danger"))
        {
            lessons.Add(Topic("Danger", DataBook.Text("LessonBook.30", "Дальность атаки"), SagaArt.Actor(4), TacticsLesson.Danger));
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
        SagaMenu.Art(page, SagaArt.Background(false), true);
        var panel = SagaHud.Image(page, "Index", SagaArt.Card(true)).rectTransform;
        SagaHud.Place(panel, .5f, .5f, 1650, 1020);
        var heading = SagaHud.Text(panel, DataBook.Text("LessonBook.33", "Справочник"), 80);
        heading.color = SagaMenu.Gold;
        SagaHud.Place(heading.transform, .5f, .5f, 984, 105, 0, 389);
        var entries = new[] { Basics(), Heroes(player), Enemies(player), Discoveries(), Talents(player) };
        string[] labels = { DataBook.Text("LessonBook.34", "Уроки"), DataBook.Text("LessonBook.35", "Герои"), DataBook.Text("LessonBook.36", "Враги"), DataBook.Text("LessonBook.37", "Открытия"), TalentLesson.Title };
        var tabs = new Button[entries.Length];
        RectTransform list = null;
        bool reading = false;
        for (int i = 0; i < entries.Length; i++)
        {
            int tab = i;
            var button = SagaHud.Button(panel, "LessonsTab" + i, labels[i], 1, () => Select(tab));
            tabs[i] = button;
            SagaHud.Place(button.transform, .5f, .5f, 276, 107, -568 + 284 * i, 261);
            Fit(button, 192, 36);
        }
        var back = SagaHud.Button(panel, "LessonsBack", DataBook.Text("LessonBook.38", "Назад"), 1, () =>
        {
            if (reading)
            {
                return;
            }
            reading = true;
            BootStrap.MusicManager.PlaySound("Button");
            close();
        });
        SagaHud.Place(back.transform, .5f, .5f, 409, 111, 0, -368);
        Select(0);

        void Select(int tab)
        {
            if (reading)
            {
                return;
            }
            if (list)
            {
                BootStrap.MusicManager.PlaySound("Button");
                list.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(list.gameObject);
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].image.sprite = SagaArt.Plate(tab == i ? 0 : 7);
            }
            var backdrop = SagaHud.Image(panel, "LessonsList", null);
            backdrop.color = Color.clear;
            backdrop.raycastTarget = true;
            list = backdrop.rectTransform;
            SagaHud.Place(list, .5f, .5f, 1440, 488, 0, -51);
            list.gameObject.AddComponent<RectMask2D>();
            var rows = entries[tab];
            if (rows.Count == 0)
            {
                var info = SagaHud.Text(list, DataBook.Text("LessonBook.39", "Здесь появятся пройденные уроки."), 47);
                LessonCard.Readable(info, 40);
                SagaHud.Place(info.transform, .5f, .5f, 1280, 132, 0, -40);
                return;
            }
            var content = ScrollContent(list, rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var button = SagaHud.Button(content, "Replay-" + row.Id, row.Title, 0, () => Replay(row));
                button.image.sprite = SagaArt.Plate(4);
                SagaHud.Place(button.transform, .5f, 1, 688, 114, i % 2 == 0 ? -355 : 355, -61 - 122 * (i / 2));
                Fit(button, 480, 39, 49);
                GuideIllustration.Picture(button.transform, "Symbol", row.Picture, new Vector2(-249, 0), 84);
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
            BootStrap.MusicManager.PlaySound("Button");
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
        float height = Mathf.Max(viewport.rect.height, ((count + 1) / 2) * 122);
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
        track.color = new Color32(38, 68, 61, 255);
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

    private static void Fit(Button button, int width, float size, int x = 0)
    {
        var text = button.GetComponentInChildren<TMP_Text>();
        LessonCard.Readable(text, size);
        SagaHud.Place(text.transform, .5f, .5f, width, 78, x);
    }
}
