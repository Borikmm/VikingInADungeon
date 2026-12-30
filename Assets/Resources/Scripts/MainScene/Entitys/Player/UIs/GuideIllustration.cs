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

    internal static void Draw(RectTransform card, HeroPath path, bool archer, bool second)
    {
        var board = LessonCard.Example(card);
        bool throwing = path == HeroPath.Thrower;
        bool scoutSteps = path == HeroPath.Scout && !second;
        float offset = archer ? 0 : Step / 2;
        Vector2 At(int column, int row = 0) => new(column * Step + offset, row * Rise);
        var hero = throwing ? At(-2, -1) : At(-1);
        var enemy = archer || throwing ? At(1) : At(0, -1);
        var drop = At(-2, 1);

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

        void Tile(Vector2 point)
        {
            var tile = SagaHud.Image(board, "Hex", SagaArt.Item(0));
            SagaHud.Place(tile.transform, .5f, .5f, 193, 136, point.x, point.y);
            tile.color = new Color32(180, 191, 186, 255);
            if (point == hero)
            {
                tile.color = Color.white;
            }
            else if (scoutSteps && (point == At(0, -1) || point == At(1)) ||
                (path == HeroPath.Guardian || path == HeroPath.None && !archer) && point == drop)
            {
                tile.color = Walk;
            }
            else if (point == enemy || path == HeroPath.Berserker && point == At(0, 1))
            {
                tile.color = Target;
            }
        }

        var actor = archer ? SagaArt.Actor(1) : SagaArt.Viking(path);
        var fighter = Picture(board, "Fighter", actor, hero + Vector2.up * 29, 169);
        var foe = Picture(board, "Target", SagaArt.Actor(throwing ? 3 : 2),
            (scoutSteps ? At(-2, 1) : enemy) + Vector2.up * 14, 122);
        if (throwing)
        {
            PlayThrow(board, fighter, foe, hero);
            if (second)
            {
                var pointer = LessonCursor.Draw(board);
                Loop(board, 4.07f, time =>
                {
                    pointer.Press(new Vector2(hero.x - 125, 53), new Vector2(hero.x, 106),
                        Mathf.InverseLerp(2.07f, 2.63f, time));
                    pointer.gameObject.SetActive(time > 2.04f && time < 2.92f);
                });
            }
            return;
        }

        if (archer)
        {
            Archery(board, path, second, fighter, foe);
            return;
        }

        Vector2 hand = Palm(path, 169);
        var weapon = Picture(fighter, "Weapon", SagaArt.Item(3), hand + Handle(87), 87);
        if (path == HeroPath.Guardian)
        {
            Guard(board, fighter, foe, drop, second);
        }
        else if (path == HeroPath.None && second)
        {
            var origin = fighter.anchoredPosition;
            var ground = Picture(board, "DroppedAxe", SagaArt.Item(3), drop, 96);
            ground.localRotation = Quaternion.Euler(0, 0, -34);
            Loop(board, 2.65f, t =>
            {
                fighter.anchoredPosition = Vector2.Lerp(origin, drop + Vector2.up * 29,
                    Phase(t, .84f, .63f) - Phase(t, 2.31f, .34f));
                ground.gameObject.SetActive(t < 1.36f);
                weapon.gameObject.SetActive(t >= 1.36f);
            });
        }
        else
        {
            var victim = path == HeroPath.Berserker
                ? Picture(board, "SecondTarget", SagaArt.Actor(2), At(0, 1) + Vector2.up * 15, 117) : null;
            var heart = Picture(board, "Heal", SagaArt.Item(8), drop, 76);
            heart.gameObject.SetActive(second);
            var recovered = Floating(board, "+2", new Color32(129, 255, 162, 255));
            recovered.gameObject.SetActive(second);
            var flash = Picture(board, "Flash", DeathArt.Spark, enemy + Vector2.up * 18, 151);
            var stance = fighter.anchoredPosition;
            Loop(board, 3, t =>
            {
                float stroke = Phase(t, .59f, .43f);
                float lean = stroke - Phase(t, 1.06f, .34f);
                float swing = Phase(t, .32f, .27f) - 2 * stroke + Phase(t, 1.1f, .38f);
                fighter.anchoredPosition = stance + Vector2.right * (44 * lean);
                weapon.localRotation = Quaternion.Euler(0, 0, 59 * swing);
                weapon.anchoredPosition = hand + (Vector2)(weapon.localRotation * Handle(87));
                flash.localScale = Vector3.one * (Phase(t, .86f, .12f) - Phase(t, 1.02f, .28f));
                foe.localScale = Vector3.one * (1 - Phase(t, .93f, .21f) + Phase(t, 2.6f, .35f));
                if (victim)
                {
                    victim.localScale = foe.localScale;
                }
                if (second)
                {
                    Float(recovered, drop + new Vector2(0, -111), t - 1.04f);
                    heart.localScale = Vector3.one * (1 + .25f * lean);
                }
            });
        }
    }

    private static void Guard(Transform board, RectTransform fighter, RectTransform foe, Vector2 drop, bool counter)
    {
        var body = fighter.GetComponent<Image>();
        var target = foe.GetComponent<Image>();
        body.useSpriteMesh = true;
        var armed = body.sprite;
        var bare = GuardianShield.Illustration;
        var disc = Picture(board, "Block", GuardianShield.Icon, drop, 88);
        disc.GetComponent<Image>().useSpriteMesh = true;

        var flash = Picture(board, "Flash", DeathArt.Spark, Vector2.zero, 137);
        var playerLoss = Floating(board, "−1", new Color32(255, 98, 79, 255));
        playerLoss.gameObject.SetActive(counter);
        var result = Floating(board, counter ? "32" : "+1", counter
            ? new Color32(255, 197, 67, 255) : new Color32(94, 243, 255, 255));
        var stance = fighter.anchoredPosition;
        var start = foe.anchoredPosition;
        var cursor = counter ? null : LessonCursor.Draw(board);
        if (counter)
        {
            var caption = Floating(board, DataBook.Text("GuideIllustration.01", "Пример"), SagaMenu.Gold);
            caption.anchoredPosition = new Vector2(297, -68);
        }

        Loop(board, 4.1f, time =>
        {
            float strike = Phase(time, .49f, .32f) - Phase(time, .85f, .35f);
            float hit = Phase(time, .7f, .12f) - Phase(time, .92f, .24f);
            float punch = Phase(time, 1.36f, .25f) - Phase(time, 1.67f, .3f);
            float reply = Phase(time, 1.53f, .1f) - Phase(time, 1.66f, .23f);
            float travel = Phase(time, 2.46f, .45f) - Phase(time, 3.64f, .46f);
            foe.anchoredPosition = Vector2.Lerp(start, stance, .5f * strike);
            fighter.anchoredPosition = counter ? Vector2.Lerp(stance, start, .46f * punch)
                : Vector2.Lerp(stance, drop + Vector2.up * 29, travel);
            bool unarmed = counter || time >= .78f && time < 2.78f;
            body.sprite = unarmed ? bare : armed;
            flash.anchoredPosition = counter && reply > 0 ? start : stance;
            flash.localScale = Vector3.one * (counter ? Mathf.Max(reply, hit) : hit);
            disc.gameObject.SetActive(!counter && unarmed);
            if (counter)
            {
                body.color = Color.Lerp(Color.white, Target, hit);
                target.color = Color.Lerp(Color.white, Target, reply);
                Float(playerLoss, stance + new Vector2(-15, 39), time - .79f);
                Float(result, start + new Vector2(40, 76), time - 1.55f);
            }
            else
            {
                float roll = Mathf.InverseLerp(.78f, 1.42f, time);
                disc.anchoredPosition = Arc(stance + new Vector2(-40, -25), drop, roll, 67);
                disc.localRotation = Quaternion.Euler(0, 0, 360 * roll);
                cursor.Press(drop - new Vector2(136, 107), drop, Phase(time, 1.63f, .71f));
                cursor.gameObject.SetActive(time > 1.56f && time < 2.66f);
                Float(result, drop + new Vector2(-123, -46), time - 2.8f);
            }
        });
    }

    private static void Archery(Transform board, HeroPath path, bool second, RectTransform fighter, RectTransform foe)
    {
        var stance = fighter.anchoredPosition;
        var to = foe.anchoredPosition;
        bool walking = path == HeroPath.Scout;
        bool reload = walking != second;
        bool aim = path == HeroPath.Sniper && !second;
        var arrow = Picture(board, "Shot", SagaArt.Item(6), Vector2.zero, 119);
        var wait = Picture(board, "Wait", SagaArt.Symbol(3), new Vector2(-325, -62), 110);
        wait.gameObject.SetActive(!walking && (aim || reload));
        var label = Floating(board, aim ? $"+{RunBuild.AimDamage}" : "+1", new Color32(108, 255, 170, 255));
        label.gameObject.SetActive(aim || reload);
        if (walking && !second)
        {
            Number(board, "1", new Vector2(0, -Rise));
            Number(board, "2", new Vector2(Step, 0));
        }

        var view = foe.GetComponent<Image>();
        Loop(board, 3.6f, time =>
        {
            var from = walking && second ? new Vector2(-Step, 29) : stance;
            float walk = Phase(time, .38f, .59f);
            float movement = Phase(time, 1.16f, .55f);
            float reset = Phase(time, 3.05f, .55f);
            if (walking)
            {
                var first = new Vector2(0, 29 - Rise);
                var last = new Vector2(Step, 29);
                from = second ? Vector2.Lerp(first, stance, walk)
                    : Vector2.Lerp(Vector2.Lerp(stance, first, walk), last, movement);
                fighter.anchoredPosition = Vector2.Lerp(from, second ? first : stance, reset);
            }
            float flight = Phase(time, 1.36f, .46f);
            if (reload)
            {
                var launch = fighter.anchoredPosition + new Vector2(92, -25);
                arrow.anchoredPosition = launch;
                arrow.gameObject.SetActive(time is > 1.55f and < 3.08f);
                Float(label, launch + Vector2.up * 24, time - 1.55f);
            }
            else
            {
                arrow.anchoredPosition = Vector2.Lerp(from, to, flight);
                arrow.gameObject.SetActive(flight > 0 && flight < 1);
                view.color = Color.Lerp(Color.white, Target, Phase(time, 1.74f, .11f) - Phase(time, 1.93f, .36f));
                if (aim)
                {
                    Float(label, to + new Vector2(0, 51), time - 1.76f);
                }
            }
            wait.localScale = Vector3.one * Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Min(1, time / 1.84f)));
        });
    }

    private static float Phase(float time, float start, float length) =>
        Mathf.SmoothStep(0, 1, (time - start) / length);

    internal static void Loop(Transform board, float seconds, TweenCallback<float> draw)
    {
        draw(0);
        DOVirtual.Float(0, seconds, seconds, draw).SetEase(Ease.Linear).SetLoops(-1)
            .SetLink(board.gameObject, LinkBehaviour.KillOnDisable);
    }

    private static RectTransform Floating(Transform board, string value, Color tint)
    {
        bool caption = value.Length > 3;
        float width = caption ? 192 : 112;
        var plaque = SagaHud.Image(board, "Float" + value, SagaArt.Plate(4)).rectTransform;
        SagaHud.Place(plaque, .5f, .5f, width, 71);
        var label = SagaHud.Text(plaque, value, caption ? 34 : 51);
        label.color = tint;
        LessonCard.Readable(label, caption ? 34 : 51);
        SagaHud.Place(label.transform, .5f, .5f, width - 18, 59, 0, 1);
        return plaque;
    }

    private static void Float(RectTransform label, Vector2 at, float elapsed)
    {
        label.anchoredPosition = at + Vector2.up * (59 * Mathf.Clamp01(elapsed));
        label.localScale = Vector3.one *
            (Phase(elapsed, 0, .13f) - Phase(elapsed, .75f, .35f));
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
        var palm = Palm(HeroPath.Thrower, 169);
        var hand = stance + palm + Handle(87);
        var lunge = new Vector2(20, 7);
        var launch = stance + lunge + (Vector2)(Quaternion.Euler(0, 0, -12) * palm) + Handle(87);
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
        var label = SagaHud.Text(wait, DataBook.Text("GuideIllustration.02", "ЖДАТЬ"), 27);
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
                turn = 32 * back;
                axe.anchoredPosition = fighter.anchoredPosition + (Vector2)(fighter.localRotation * palm)
                    + (Vector2)(Quaternion.Euler(0, 0, turn) * Handle(87));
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

    internal static Vector2 Palm(HeroPath path, float size)
    {
        var frame = SagaArt.Viking(path).rect;
        return SagaArt.TutorialPalm(path) * (size * Mathf.Min(1, frame.height / frame.width));
    }

    // The single-bladed lesson axe in Objects has a diagonal handle.
    internal static Vector2 Handle(float size) => new Vector2(.155f, .20f) * size;

    internal static RectTransform Picture(Transform parent, string name, Sprite art, Vector2 centre, float size)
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
