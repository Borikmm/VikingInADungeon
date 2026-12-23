using TMPro;
using UnityEngine;

// Same bronze, silver or gold plate as on the field. The sword is part of the frame.
internal static class EnemyStatPlate
{
    public static RectTransform Create(Transform parent, int rank, int health, int damage)
    {
        var plate = SagaHud.Image(parent, "Rank " + rank, EnemyArt.Plate(rank)).rectTransform;
        var heart = SagaHud.Image(plate, "Heart", SagaArt.Item(8));
        SagaMenu.Place(heart.transform, .03f, .21f, .224f, .79f);
        heart.preserveAspect = true;
        Number(plate, "Health", health, .21f);
        Number(plate, "Damage", damage, .785f);
        return plate;
    }

    private static void Number(Transform parent, string name, int value, float left)
    {
        var number = SagaMenu.Create(parent, name);
        var label = SagaMenu.Label(SagaMenu.Place(number, left, .127f, left + .164f, .873f),
            value.ToString(), 100, SagaMenu.Cream);
        label.alignment = TextAlignmentOptions.Midline;
        label.fontStyle = FontStyles.Bold;
    }

    public static void Highlight(RectTransform plate, bool damage)
    {
        // Leave the active number bright, dim the other half of the enlarged example.
        var shade = SagaHud.Image(plate, "Dim", null);
        shade.color = new Color(0, .025f, .025f, .75f);
        SagaMenu.Place(shade.transform, damage ? .01f : .61f, .045f, damage ? .39f : .99f, .955f);
    }
}
