using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class TacticsLesson
{
    internal static LessonSlide Throw => new(DataBook.Text("TacticsLesson.01", "Бросок топора"), DataBook.Text("TacticsLesson.02", "Нажми «Бросок», затем на врага."),
        DataBook.Text("TacticsLesson.03", "Топор долетит на две клетки."), DataBook.Text("TacticsLesson.04", "После броска шагни на топор и подбери его."), DrawThrow);

    internal static LessonSlide Danger => new(DataBook.Text("TacticsLesson.05", "Дальность атаки"), DataBook.Text("TacticsLesson.06", "Нажми на врага, чтобы увидеть его цели."),
        DataBook.Text("TacticsLesson.07", "Оранжевые клетки под ударом."), DataBook.Text("TacticsLesson.08", "Снова нажми на героя, чтобы пойти."), DrawRange);

    private static void DrawThrow(RectTransform card)
    {
        var board = LessonCard.Example(card);
        for (int i = -1; i <= 1; i++)
        {
            for (int row = i == 0 ? -1 : 0; row <= 1; row += 2)
            {
                var cell = SagaHud.Image(board, "ThrowTile", SagaArt.Item(0));
                SagaHud.Place(cell.transform, .5f, .5f, 183, 128, i * 136 + 123, row * 62);
            }
        }
        var hero = new Vector2(-13, 21);
        var enemy = new Vector2(259, 17);
        var fighter = GuideIllustration.Picture(board, "Fighter", SagaArt.Actor(0), hero, 154);
        var target = GuideIllustration.Picture(board, "Target", SagaArt.Actor(2), enemy, 149);
        var skull = GuideIllustration.Picture(board, "Skull", DeathArt.Skull, enemy, 54);
        skull.GetComponent<Image>().useSpriteMesh = true;
        var bone = GuideIllustration.Picture(board, "Bone", DeathArt.Bone, enemy, 49);
        var grip = GuideIllustration.Palm(HeroPath.None, 154) + GuideIllustration.Handle(92);
        var launch = hero + grip + Vector2.right * (17 * (2.56f - 2.42f) / .21f);
        var axe = GuideIllustration.Picture(board, "ThrownAxe", SagaArt.Item(3), hero + grip, 92);
        var hit = GuideIllustration.Picture(board, "Impact", DeathArt.Spark, enemy, 172);
        var select = new Vector2(-302, 0);
        var button = SagaHud.Image(board, "ThrowButton", SagaArt.Plate(2)).rectTransform;
        SagaHud.Place(button, .5f, .5f, 274, 126, select.x, select.y);
        GuideIllustration.Picture(button, "Icon", SagaArt.Symbol(2), new Vector2(-70, 0), 98);
        var title = SagaHud.Text(button, DataBook.Text("TacticsLesson.09", "Бросок"), 34);
        LessonCard.Readable(title, 34);
        SagaHud.Place(title.transform, .5f, .5f, 128, 57, 48, 0);
        var focus = SagaFocus.Create(button);
        focus.rectTransform.sizeDelta = new Vector2(-14, -13);
        var cursor = LessonCursor.Draw(board);
        var targetArt = target.GetComponent<Image>();
        GuideIllustration.Loop(board, 4.7f, time =>
        {
            float Phase(float start, float length) => Mathf.InverseLerp(start, start + length, time);
            if (time < 1.27f)
            {
                cursor.Press(select + new Vector2(-34, -102), select, Phase(.1f, 1.04f));
            }
            else
            {
                cursor.Press(select, enemy, Phase(1.27f, 1.16f));
            }
            cursor.gameObject.SetActive(time < 2.56f);
            focus.enabled = time >= .97f && time < 2.67f;
            targetArt.color = time >= 1.02f && time < 2.37f ? new Color32(255, 128, 97, 255) : Color.white;
            float lean = Phase(2.42f, .21f) - Phase(2.66f, .21f);
            fighter.anchoredPosition = hero + Vector2.right * (17 * lean);
            float flight = Phase(2.56f, .57f);
            float fall = Phase(3.13f, .36f);
            axe.anchoredPosition = Vector2.Lerp(flight == 0 ? fighter.anchoredPosition + grip : launch, enemy, flight) +
                Vector2.up * (239 * flight * (1 - flight) - 53 * fall);
            axe.localRotation = Quaternion.Euler(0, 0, -720 * flight - 31 * fall);
            float flash = Phase(3.05f, .4f);
            hit.localScale = Vector3.one * Mathf.Abs(Mathf.Sin(Mathf.PI * flash));
            target.localScale = Vector3.one * (1 - Phase(3.13f, .09f));
            float split = Phase(3.13f, .56f);
            skull.anchoredPosition = enemy + new Vector2(78 * split, 261 * split * (1 - split));
            bone.anchoredPosition = enemy + new Vector2(-80 * split, 162 * split * (1 - split));
            skull.localRotation = Quaternion.Euler(0, 0, 184 * split);
            bone.localRotation = Quaternion.Euler(0, 0, -157 * split);
            bone.gameObject.SetActive(split > 0);
            skull.gameObject.SetActive(split > 0);
        });
    }

    private static void DrawRange(RectTransform card)
    {
        var board = LessonCard.Example(card);
        var cells = new System.Collections.Generic.List<Image>();
        int range = Mathf.Max(1, DataBook.Int("archer.range", 3));
        float scale = Mathf.Min(1, 2.25f / range);
        for (int x = -range; x <= range; x++)
        {
            for (int y = -2 * range + Mathf.Abs(x); y <= 2 * range - Mathf.Abs(x); y += 2)
            {
                var cell = SagaHud.Image(board, "Cell", SagaArt.Item(0));
                SagaHud.Place(cell.transform, .5f, .5f, 100 * scale, 68 * scale, x * 74 * scale, y * 32 * scale);
                if (y != 0 && (x == 0 || Mathf.Abs(x) == Mathf.Abs(y)))
                {
                    cells.Add(cell);
                    cell.name = "DangerTile";
                }
            }
        }
        var centre = new Vector2(0, 13);
        var archer = GuideIllustration.Picture(board, "Archer", EnemyAlmanac.Illustration(EnemyType.archer), centre, 110 * scale);
        var cursor = LessonCursor.Draw(board);
        GuideIllustration.Loop(board, 3.78f, time =>
        {
            cursor.Press(new Vector2(299, -34), centre, Mathf.InverseLerp(.14f, 1.45f, time));
            cursor.gameObject.SetActive(time < 1.74f);
            float reveal = Mathf.SmoothStep(0, 1, (time - 1.12f) / .32f) -
                Mathf.SmoothStep(0, 1, (time - 3.48f) / .3f);
            archer.localScale = Vector3.one * (1 + .21f * Mathf.Sin(reveal * Mathf.PI));
            foreach (var tile in cells)
            {
                tile.color = Color.Lerp(Color.white, new Color(1f, .53f, .1f), reveal);
            }
        });
    }
}
