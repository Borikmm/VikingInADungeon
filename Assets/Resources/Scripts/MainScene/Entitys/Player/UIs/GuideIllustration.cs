using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        RectTransform target = null;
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
            target = Picture(board, "Target", SagaArt.Actor(foe), enemy + Vector2.up * 14, 122);
        }

        var actor = archer ? SagaArt.Actor(1) : SagaArt.Viking(path);
        var fighter = Picture(board, "Fighter", actor, hero + Vector2.up * 29, 169);
        if (!archer && !throwing)
        {
            Vector3 hand = SagaArt.AxeOffset(path);
            Picture(board, "Weapon", SagaArt.Item(3), hero + (Vector2)hand * 134, 87);
        }
        if (throwing)
        {
            PlayThrow(board, fighter, target, hero);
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
            var shield = Picture(board, "Block", GuardianShield.Icon, At(-2, 1), 88);
            shield.GetComponent<Image>().useSpriteMesh = true;
            Number(board, $"{player.Build.ArmorPoints}/{player.Build.MaxArmor}", At(-2, -1));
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

    private static void PlayThrow(Transform board, RectTransform fighter, RectTransform enemy, Vector2 hero)
    {
        const float release = 1f;
        const float hit = release + .52f;
        const float recall = hit + 1.33f;
        const float caught = recall + .5f;
        const float duration = caught + .72f;
        const float spins = 2 * 360;
        const float impactAngle = -70;
        const float groundAngle = -26;
        var stance = fighter.anchoredPosition;
        var hand = hero + (Vector2)SagaArt.AxeOffset(HeroPath.Thrower) * 134 + Vector2.right * 9;
        var lunge = new Vector2(20, 7);
        var launch = hand + lunge;
        var target = enemy.anchoredPosition;
        var impact = target - new Vector2(29, 0);
        var ground = target - new Vector2(3, 32);
        var axe = Picture(board, "ThrownAxe", SagaArt.Item(3), hand, 87);
        var flash = Picture(board, "Flash", DeathArt.Spark, impact, 155);
        flash.GetComponent<Image>().color = new Color32(255, 242, 170, 255);
        var skull = Picture(board, "Skull", DeathArt.Skull, target, 42);
        skull.GetComponent<Image>().useSpriteMesh = true;
        var bone = Picture(board, "Bone", DeathArt.Bone, target, 52);
        var shard = Picture(board, "Shard", DeathArt.Bone, target, 40);
        var bow = Picture(board, "Bow", SagaArt.Item(4), target, 91);
        var wait = SagaHud.Image(board, "Wait", SagaArt.Action(3)).rectTransform;
        SagaHud.Place(wait, .5f, .5f, 206, 109, hero.x, 106);
        var label = SagaHud.Text(wait, "ЖДАТЬ", 27);
        SagaHud.Place(label.transform, .5f, .22f, 161, 34);

        // One scaled clock for the whole replay. Reuse the same images on every pass.
        Animate(0);
        DOVirtual.Float(0, duration, duration, Animate)
            .SetEase(Ease.Linear).SetLoops(-1).SetLink(board.gameObject, LinkBehaviour.KillOnDisable);

        void Animate(float time)
        {
            float windUp = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.57f, .83f, time));
            float swing = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.83f, release, time));
            float recover = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(release, release + .26f, time));
            float lean = swing - recover;
            float back = windUp - swing;
            fighter.anchoredPosition = stance + lunge * lean - new Vector2(14, 6) * back;
            fighter.localRotation = Quaternion.Euler(0, 0, 10 * back - 12 * lean);

            float flight = Mathf.InverseLerp(release, hit, time);
            float fall = Mathf.InverseLerp(hit, hit + .26f, time);
            float backToHand = Mathf.InverseLerp(recall, caught, time);
            float turn;
            if (time < release)
            {
                axe.anchoredPosition = hand + fighter.anchoredPosition - stance + Vector2.up * (17 * back);
                turn = 32 * back;
            }
            else if (time < hit)
            {
                axe.anchoredPosition = Arc(launch, impact, flight, 90);
                turn = (impactAngle - spins) * flight;
            }
            else if (time < recall)
            {
                axe.anchoredPosition = Arc(impact, ground, fall, 9);
                turn = Mathf.Lerp(impactAngle, groundAngle, fall);
            }
            else
            {
                axe.anchoredPosition = Arc(ground, hand, backToHand, 72);
                turn = Mathf.Lerp(groundAngle, spins, backToHand);
            }
            axe.localRotation = Quaternion.Euler(0, 0, turn);
            float air = time < recall ? flight : backToHand;
            axe.localScale = Vector3.one * (1 + .34f * Mathf.Sin(Mathf.PI * air));

            float recoil = Mathf.InverseLerp(hit, hit + .1f, time);
            float reset = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(caught + .23f, duration, time));
            enemy.anchoredPosition = target + new Vector2(26, 6) * (recoil - reset);
            enemy.localScale = Vector3.one * (1 - recoil + reset);
            float flare = Mathf.InverseLerp(hit - .015f, hit + .27f, time);
            flash.localScale = Vector3.one * Mathf.Max(0, Mathf.Sin(Mathf.PI * flare));

            float split = Mathf.InverseLerp(hit, hit + .56f, time);
            float fade = 1 - Mathf.InverseLerp(.68f, 1, split);
            float visible = Mathf.Min(recoil * 2, 1);
            Scatter(skull, new(0, 26), new(78, -21), 96, -171, visible * fade);
            Scatter(shard, new(-8, -9), new(-113, -45), 77, 212, visible * fade);
            Scatter(bow, new(-25, 4), new(124, -35), 52, -107, visible * fade);
            Scatter(bone, new(16, 5), new(51, -42), 49, 202, visible * (1 - backToHand));

            float cue = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hit + .56f, hit + .79f, time));
            wait.localScale = Vector3.one * (cue - Mathf.Min(1, backToHand * 4));

            void Scatter(RectTransform part, Vector2 from, Vector2 to, float height, float spin, float scale)
            {
                part.anchoredPosition = target + Arc(from, to, split, height);
                part.localRotation = Quaternion.Euler(0, 0, spin * split);
                part.localScale = Vector3.one * scale;
            }
        }
    }

    private static Vector2 Arc(Vector2 from, Vector2 to, float t, float height) =>
        Vector2.Lerp(from, to, t) + Vector2.up * (4 * height * t * (1 - t));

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
