using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class ArmorLesson
{
    internal static LessonSlide Slide => new(
        DataBook.Text("ArmorLesson.01", "Синие сердца"),
        DataBook.Text("ArmorLesson.02", "Сначала удар снимает синие сердца."),
        DataBook.Text("ArmorLesson.03", "На каждом этаже доспех восстанавливается полностью."),
        DataBook.Text("ArmorLesson.04", "Оберег и зелье защищают лишь до спуска."),
        Draw);

    private static void Draw(RectTransform card)
    {
        card.Find("Effect").GetComponent<TMP_Text>().color = new Color32(119, 222, 255, 255);
        var board = LessonCard.Example(card);
        var hero = new Vector2(-310, -17);
        var foe = new Vector2(-121, 21);
        foreach (var point in new[] { hero, foe })
        {
            var tile = SagaHud.Image(board, "Hex", SagaArt.Item(0));
            SagaHud.Place(tile.transform, .5f, .5f, 260, 182, point.x, point.y - 41);
        }

        var fighter = GuideIllustration.Picture(board, "Fighter", SagaArt.Actor(0), hero, 202);
        var skeleton = GuideIllustration.Picture(board, "Skeleton", SagaArt.Actor(2), foe, 192);
        var flash = GuideIllustration.Picture(board, "Impact", DeathArt.Spark, hero, 231);
        var panel = SagaHud.Image(board, "Health", SagaArt.Plate(4)).rectTransform;
        SagaHud.Place(panel, .5f, .5f, 424, 228, 213, 6);
        for (int i = -1; i <= 1; i++)
        {
            GuideIllustration.Picture(panel, "Red", SagaArt.Item(8), new Vector2(91 * i, 42), 83);
        }
        GuideIllustration.Picture(panel, "Blue", RewardArt.Armor, new Vector2(-49, -42), 91);
        var lost = GuideIllustration.Picture(panel, "Spent", RewardArt.Armor, new Vector2(49, -42), 91);
        lost.GetComponent<Image>().color = new Color32(103, 134, 168, 180);
        var heart = GuideIllustration.Picture(lost, "Blue", RewardArt.Armor, Vector2.zero, 91);
        var spark = GuideIllustration.Picture(lost, "Flash", DeathArt.Spark, Vector2.zero, 134);
        var change = SagaHud.Text(board, "", 42);
        change.name = "Change";
        LessonCard.Readable(change, 42);
        change.color = new Color32(119, 222, 255, 255);
        var recovered = DataBook.Text("ArmorLesson.05", "Новый этаж");
        GuideIllustration.Loop(board, 4.65f, time =>
        {
            float Phase(float start, float length) => Mathf.InverseLerp(start, start + length, time);
            float attack = Phase(.74f, .31f) - Phase(1.05f, .31f);
            skeleton.anchoredPosition = Vector2.Lerp(foe, hero, attack * .53f);
            fighter.anchoredPosition = hero + Vector2.left * (26 * Mathf.Sin(Mathf.PI * Phase(1, .34f)));
            flash.localScale = Vector3.one * Mathf.Sin(Mathf.PI * Phase(.96f, .41f));

            float hit = Phase(1.1f, .34f);
            float refill = Phase(3.08f, .4f);
            heart.localScale = Vector3.one * (1 - hit + refill + .25f * Mathf.Sin(Mathf.PI * refill));
            spark.localScale = Vector3.one * Mathf.Sin(Mathf.PI * (time < 2.45f ? hit : refill));
            bool nextFloor = time >= 2.45f;
            change.text = nextFloor ? recovered : "−1";
            float reveal = nextFloor ? Phase(2.61f, .21f) - Phase(4.09f, .4f) :
                Phase(1.08f, .21f) - Phase(1.94f, .36f);
            change.transform.localScale = Vector3.one * reveal;
            ((RectTransform)change.transform).anchoredPosition = nextFloor ?
                new Vector2(-214, 145) : new Vector2(358, -59 + 91 * Phase(1.08f, 1.21f));
        });
        SagaHud.Place(change.transform, .5f, .5f, 339, 66);
    }
}
