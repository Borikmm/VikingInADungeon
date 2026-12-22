using DG.Tweening;
using TMPro;
using UnityEngine;

// The example is a miniature game board. It never spawns actors or consumes a turn.
internal static class GuideIllustration
{
    private const float Step = 142f;
    private const float Rise = 66f;
    private static readonly Color Target = new Color32(255, 68, 51, 255);
    private static readonly Color Walk = new Color32(110, 255, 167, 255);

    public static void Draw(Transform card, Player player)
    {
        var board = SagaMenu.Create(card, "Example");
        SagaHud.Place(board, .5f, .5f, 930, 326, 0, 124);
        var path = player.Build.Path;
        bool archer = player is PlayerArcher;
        bool throwing = path == HeroPath.Thrower;
        float offset = archer ? 0 : Step / 2;
        Vector2 At(int column, int row = 0) => new(column * Step + offset, row * Rise);
        var hero = throwing ? At(-2, -1) : At(-1);
        var enemy = archer || throwing ? At(1) : At(0, -1);

        // Align the centre of the composition with the gap between the two combatants.
        for (int column = archer ? -2 : -3; column <= 2; column++)
        {
            if (column % 2 == 0)
            {
                Tile(At(column, 1));
                Tile(At(column, -1));
            }
            else
            {
                Tile(At(column));
            }
        }

        if (path == HeroPath.Scout)
        {
            Number(board, "1", At(0, -1));
            Number(board, "2", At(1));
            Picture(board, "Arrow", SagaArt.Item(6), At(1) + Vector2.up * 67, 112);
            var pursuer = Picture(board, "Pursuer", SagaArt.Actor(2), At(-2, 1) + Vector2.up * 17, 116);
            pursuer.localScale = new Vector3(-1, 1, 1);
        }
        else
        {
            if (path == HeroPath.Berserker)
            {
                Picture(board, "SecondTarget", SagaArt.Actor(2), At(0, 1) + Vector2.up * 15, 117);
            }
            int foe = path == HeroPath.Sniper ? 4 : throwing ? 3 : 2;
            Picture(board, "Target", SagaArt.Actor(foe), enemy + Vector2.up * 14, 122);
        }

        var actor = archer ? SagaArt.Actor(1) : SagaArt.Viking(path);
        Picture(board, "Fighter", actor, hero + Vector2.up * 29, 169);
        if (!archer && !throwing)
        {
            Vector3 hand = SagaArt.AxeOffset(path);
            Picture(board, "Weapon", SagaArt.Item(3), hero + (Vector2)hand * 134, 87);
        }
        if (throwing)
        {
            var axe = Picture(board, "ThrownAxe", SagaArt.Item(3), new Vector2(0, 32), 120);
            axe.localRotation = Quaternion.Euler(0, 0, -28);
            axe.DORotate(new Vector3(0, 0, -360), 1.65f, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear).SetLoops(-1).SetLink(board.gameObject);
        }
        else if (archer && path != HeroPath.Scout)
        {
            Picture(board, "Shot", SagaArt.Item(6), Vector2.up * 33, 125);
            if (path == HeroPath.Sniper)
            {
                Number(board, "+4", Vector2.up * 86);
            }
        }
        else if (path == HeroPath.Guardian)
        {
            var shield = Picture(board, "Block", SagaArt.Item(5), At(-2, 1), 88);
            Number(board, "1/1", At(-2, -1));
            shield.DOScale(1.1f, .68f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                .SetLink(board.gameObject);
        }
        else if (path == HeroPath.Berserker)
        {
            var heart = Picture(board, "Heal", SagaArt.Item(8), At(-2, 1), 76);
            Number(board, "+2", At(-2, -1));
            heart.DOAnchorPosY(88, .8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                .SetLink(board.gameObject);
        }

        void Tile(Vector2 point)
        {
            var tile = SagaHud.Image(board, "Hex", SagaArt.Item(0));
            SagaHud.Place(tile.transform, .5f, .5f, 193, 136, point.x, point.y);
            tile.color = new Color32(180, 191, 186, 255);
            if (point == hero)
            {
                tile.color = Color.white;
            }
            else if (path == HeroPath.Scout && (point == At(0, -1) || point == At(1)))
            {
                tile.color = Walk;
            }
            else if ((path != HeroPath.Scout && point == enemy) ||
                (path == HeroPath.Berserker && point == At(0, 1)))
            {
                tile.color = Target;
            }
        }
    }

    private static RectTransform Picture(Transform parent, string name, Sprite art, Vector2 centre, float size)
    {
        var image = SagaHud.Image(parent, name, art);
        image.preserveAspect = true;
        SagaHud.Place(image.transform, .5f, .5f, size, size, centre.x, centre.y);
        return image.rectTransform;
    }

    private static void Number(Transform parent, string value, Vector2 centre)
    {
        var label = SagaHud.Text(parent, value, 64);
        label.color = new Color32(2, 36, 34, 255);
        label.alignment = TextAlignmentOptions.Midline;
        SagaHud.Place(label.transform, .5f, .5f, 122, 96, centre.x, centre.y);
    }
}
