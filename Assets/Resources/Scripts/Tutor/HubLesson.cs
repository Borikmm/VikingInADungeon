using UnityEngine;
using UnityEngine.EventSystems;

public static class HubLesson
{
    internal static LessonSlide[] Slides() => new[]
    {
        new LessonSlide(DataBook.Text("HubLesson.01", "Хаб"), DataBook.Text("HubLesson.02", "Нажми на лавку, чтобы подойти к ней."),
            DataBook.Text("HubLesson.03", "Покупай вещи за золото с врагов."),
            DataBook.Text("HubLesson.04", "Нажми на лестницу, чтобы начать вылазку."), DrawMarket),
        new LessonSlide(DataBook.Text("HubLesson.05", "Снаряжение"), DataBook.Text("HubLesson.06", "Оружие усиливает атаки, одежда даёт сердца."),
            DataBook.Text("HubLesson.07", "После победы вещи изнашиваются."),
            DataBook.Text("HubLesson.08", "При поражении потеряешь всё, что взял."), card => LessonCard.Icon(card, HubArt.Weapon(2)), true),
        new LessonSlide(DataBook.Text("HubLesson.09", "Рюкзак"), DataBook.Text("HubLesson.10", "Бери зелья и бомбы с собой."),
            DataBook.Text("HubLesson.11", "В бою нажми на предмет, чтобы его применить."),
            DataBook.Text("HubLesson.12", "Новый слот останется с тобой навсегда."), card => LessonCard.Icon(card, HubArt.Bag)),
        new LessonSlide(DataBook.Text("HubLesson.13", "Страховка"), DataBook.Text("HubLesson.14", "Положи страховку в рюкзак до вылазки."),
            DataBook.Text("HubLesson.15", "Если проиграешь, она спасёт твои вещи."),
            DataBook.Text("HubLesson.16", "Страховка сработает один раз."), card => LessonCard.Icon(card, HubArt.Icon(Expedition.Item("insurance"))))
    };

    private static void DrawMarket(RectTransform card)
    {
        var board = LessonCard.Example(card);
        for (int i = 0; i < 3; i++)
        {
            GuideIllustration.Picture(board, "Shop" + i, HubArt.Stall(i), new Vector2((i - 1) * 248, 0), 237);
        }
        var pointer = LessonCursor.Draw(board);
        GuideIllustration.Loop(board, 2.45f, time =>
        {
            pointer.Press(new Vector2(280, -30), Vector2.zero, Mathf.InverseLerp(.3f, 1.91f, time));
        });
    }

    public static void Show(Transform canvas)
    {
        if (!BootStrap.GameInfoManager.HasRead("ShopLesson"))
        {
            Present(canvas, true);
        }
    }

    public static void Replay(Transform canvas) => Present(canvas, false);

    private static void Present(Transform canvas, bool first)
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
        if (first)
        {
            LessonCard.Show(page, Slides(), Close);
        }
        else
        {
            LessonBook.Show(page, null, Close);
        }

        void Close()
        {
            if (events)
            {
                events.sendNavigationEvents = navigation;
            }
            if (first)
            {
                BootStrap.GameInfoManager.MarkRead("ShopLesson");
            }
            page.gameObject.SetActive(false);
            Object.Destroy(page.gameObject);
        }
    }
}
