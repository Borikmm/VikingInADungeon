using UnityEngine;
using UnityEngine.EventSystems;

public static class HubLesson
{
    internal static LessonSlide[] Introduction() => new[]
    {
        new LessonSlide(DataBook.Text("HubLesson.01", "Хаб"),
            DataBook.Text("HubLesson.17", "Здесь можно купить снаряжение для похода."),
            DataBook.Text("HubTour.Plots", "Нажми на участок, и герой сам подойдёт к нему."),
            DataBook.Text("HubTour.Build", "Построй здание, чтобы узнать, зачем оно нужно."), DrawMarket),
        new LessonSlide(HubGround.Title(HubGround.Gate),
            DataBook.Text("HubLesson.18", "Нажми на пещеру «В поход»."),
            DataBook.Text("HubTour.Depart", "Подтверди выход, чтобы спуститься в подземелье."),
            DataBook.Text("HubLesson.03", "Пиво из бочки даёт два синих сердца на поход."),
            card => LessonCard.Icon(card, HubArt.Stall(HubGround.Gate)))
    };

    internal static LessonSlide Building(int plot) => plot switch
    {
        HubGround.Armor => new LessonSlide(HubGround.Title(plot),
            DataBook.Text("HubTour.Armor", "Доспехи добавляют красные сердца."),
            DataBook.Text("HubTour.Try", "Выбери доспехи и примерь их перед покупкой."),
            DataBook.Text("HubTour.Equip", "Купленную вещь герой сразу наденет."),
            card => LessonCard.Icon(card, HubArt.Icon(Expedition.Item("skin2")))),
        HubGround.Forge => new LessonSlide(HubGround.Title(plot),
            DataBook.Text("HubTour.Forge", "Новое оружие усилит твои атаки."),
            DataBook.Text("HubTour.Weapon", "Выбери оружие и сравни его урон с прежним."),
            DataBook.Text("HubTour.Store", "Чтобы вернуть вещь на склад, нажми «Снять»."),
            card => LessonCard.Icon(card, HubArt.Icon(Expedition.Item("axe2")))),
        HubGround.Supplies => new LessonSlide(HubGround.Title(plot),
            DataBook.Text("HubLesson.10", "Перед боем сложи зелья и бомбы в рюкзак."),
            DataBook.Text("HubLesson.11", "В бою нажми на предмет, чтобы применить его."),
            DataBook.Text("HubTour.Stock", "Если рюкзак полон, покупка останется на складе."),
            card => LessonCard.Icon(card, HubArt.Bag)),
        HubGround.Shrine => new LessonSlide(HubGround.Title(plot),
            DataBook.Text("HubTour.Temple", "Улучшай храм, чтобы получать дары."),
            DataBook.Text("HubTour.Gifts", "Нажми на дар, чтобы узнать о нём больше."),
            DataBook.Text("HubTour.Permanent", "Дары останутся с тобой после поражения."),
            card => LessonCard.Icon(card, TempleView.Icon)),
        _ => throw new System.ArgumentOutOfRangeException(nameof(plot))
    };

    internal static LessonSlide[] Slides()
    {
        var slides = new System.Collections.Generic.List<LessonSlide>(Introduction());
        foreach (int plot in new[] { HubGround.Armor, HubGround.Forge, HubGround.Supplies, HubGround.Shrine })
        {
            if (HubConstruction.Built(BootStrap.GameInfoManager.Pack, plot))
            {
                slides.Add(Building(plot));
            }
        }
        return slides.ToArray();
    }

    private static void DrawMarket(RectTransform card)
    {
        var board = LessonCard.Example(card);
        for (int i = 0; i < 3; i++)
        {
            GuideIllustration.Picture(board, "Shop" + i, HubConstruction.Scaffold(i), new Vector2((i - 1) * 248, 0), 237);
        }
        var pointer = LessonCursor.Draw(board);
        GuideIllustration.Loop(board, 2.45f, time =>
        {
            pointer.Press(new Vector2(280, -30), Vector2.zero, Mathf.InverseLerp(.3f, 1.91f, time));
        });
    }

    public static void Replay(Transform canvas)
    {
        if (canvas.Find("HubLessons"))
        {
            return;
        }
        EventSystem events = EventSystem.current;
        bool navigation = events && events.sendNavigationEvents;
        if (events)
        {
            events.sendNavigationEvents = false;
        }
        var page = SagaMenu.Place(SagaMenu.Create(canvas, "HubLessons"));
        LessonBook.Show(page, null, Close);

        void Close()
        {
            if (events)
            {
                events.sendNavigationEvents = navigation;
            }
            page.gameObject.SetActive(false);
            Object.Destroy(page.gameObject);
        }
    }
}
