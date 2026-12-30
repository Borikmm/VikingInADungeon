using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// These are pictures, not live entities. The board remains paused until acknowledgement.
internal static class EncounterGuide
{
    internal static void Announce(Transform parent)
    {
        var strip = SagaHud.Image(parent, "NewInAlmanac", SagaArt.Frame(0)).rectTransform;
        SagaHud.Place(strip, .5f, 1, 858, 105, 0, -64);
        Label(strip, "Notice", DataBook.Text("EncounterGuide.01", "Новый враг в альманахе!"), 46, 0, SagaMenu.Cream, 683);
        strip.DOAnchorPosY(65, .34f).From().SetEase(Ease.OutBack).SetLink(parent.gameObject);
    }

    internal static void Show(RectTransform page, EnemyType type, Player hero, System.Action close, bool isReplay = false)
    {
        var shade = SagaMenu.Art(page, null, true);
        shade.color = new Color(.004f, .022f, .035f, .965f);
        if (!isReplay)
        {
            Announce(page);
        }

        var card = SagaHud.Image(page, "EncounterCard", SagaArt.Card(true)).rectTransform;
        SagaHud.Place(card, .5f, .5f, 1226, 898, 0, -49);
        var (title, behavior, tip) = EnemyAlmanac.ReadEntry(type);
        Label(card, "EnemyTitle", title, 69, 323, SagaMenu.Gold, 759);
        Draw(card, type, hero);
        bool hasTip = !string.IsNullOrWhiteSpace(tip) && tip.Trim() is not ("—" or "–" or "-");
        var description = Label(card, "Behavior", behavior, 48, hasTip ? -103 : -124, SagaMenu.Cream, 1060);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.rectTransform.sizeDelta = new Vector2(1060, hasTip ? 148 : 192);
        description.lineSpacing = -14;
        Label(card, "Tip", tip, hasTip ? 47 : 28, hasTip ? -217 : -236, new Color32(123, 255, 202, 255), 1020);
        Button button = null;
        button = SagaHud.Button(card, "EncounterOK", DataBook.Text("EncounterGuide.02", "Понятно"), 0, () =>
        {
            if (!button.interactable) return;
            button.interactable = false;
            BootStrap.MusicManager.PlaySound("Button");
            page.GetComponent<CanvasGroup>().DOFade(0, .14f).OnComplete(() => close()).SetLink(page.gameObject);
        });
        SagaHud.Place(button.transform, .5f, .5f, 445, 112, 0, -319);
        button.interactable = false;
        var group = page.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        group.DOFade(1, .24f).SetLink(page.gameObject);
        card.DOScale(.8f, .34f).From().SetEase(Ease.OutBack).SetLink(page.gameObject)
            .OnComplete(() => button.interactable = true);
    }

    private static TMP_Text Label(Transform parent, string name, string text, float size, float y, Color tint, float width)
    {
        var rect = SagaMenu.Create(parent, name);
        SagaHud.Place(rect, .5f, .5f, width, size * 1.65f, 0, y);
        var label = SagaMenu.Label(rect, text, size, tint);
        label.alignment = TextAlignmentOptions.Midline;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    private static void Draw(RectTransform card, EnemyType type, Player hero)
    {
        var board = SagaMenu.Create(card, "EncounterExample");
        SagaHud.Place(board, .5f, .5f, 1030, 301, 0, 123);
        Vector2 At(int x, int row = 0) => new(144 * x, 66 * row);
        RectTransform Picture(string id, Sprite sprite, Vector2 at, float size)
        {
            var image = SagaHud.Image(board, id, sprite);
            image.preserveAspect = true;
            SagaHud.Place(image.transform, .5f, .5f, size, size, at.x, at.y);
            return image.rectTransform;
        }

        bool ranged = type is EnemyType.archer or EnemyType.mag;
        bool windup = type is EnemyType.brute or EnemyType.Boss;
        int distance = type == EnemyType.archer || type == EnemyType.killer ? 3 : windup ? 1 : 2;
        Vector2 start = type == EnemyType.archer ? At(-1, -2) : At(-1);
        Vector2 home = At(distance - 1, distance % 2);
        var warning = new Color32(255, 89, 49, 255);
        Image target = null;
        for (int col = -2; col <= 2; col++)
        {
            bool line = type == EnemyType.archer;
            if (line && col == -2) continue;
            for (int row = line ? col - 1 : (col % 2 == 0 ? -1 : 0); row <= 1; row += 2)
            {
                if (line && row != col - 1) continue;
                var point = At(col, row);
                bool pit = type == EnemyType.archer && point == At(0, -1);
                var tile = SagaHud.Image(board, "Tile", SagaArt.Item(pit ? 1 : 0));
                SagaHud.Place(tile.transform, .5f, .5f, 196, 137, point.x, point.y);
                tile.color = point == home || pit ? Color.white : new Color32(189, 199, 186, 255);
                if (point == start) target = tile;
            }
        }
        if (type == EnemyType.archer)
        {
            board.anchoredPosition += new Vector2(-72, 25);
        }

        var height = Vector2.up * 16;
        var player = Picture("Hero", hero is PlayerArcher ? SagaArt.Actor(1) : SagaArt.Viking(hero ? hero.Build.Path : HeroPath.None),
            start + height, 146);
        var enemy = Picture("Foe", EnemyAlmanac.Illustration(type), home + height, type == EnemyType.Boss ? 178 : 147);
        var weapon = Picture("Projectile", type == EnemyType.archer ? SagaArt.Item(6) :
            type == EnemyType.mag ? MageFlame.Frame(0) : SagaArt.Item(3), Vector2.zero, type == EnemyType.mag ? 152 : 96);
        var projectile = weapon.GetComponent<Image>();
        var flash = Picture("Impact", DeathArt.Spark, Vector2.zero, 119);
        var charge = Picture("Charge", EnemyArt.Windup, home + new Vector2(108, 36), 108);
        var playerView = player.GetComponent<Image>();
        var enemyView = enemy.GetComponent<Image>();
        RectTransform plate = null;
        TMP_Text health = null;
        if (type == EnemyType.tank)
        {
            plate = EnemyStatPlate.Create(board, 1, 2, 1);
            health = plate.Find("Health").GetComponent<TMP_Text>();
            SagaHud.Place(plate, .5f, .5f, 162, 46, home.x, home.y - 60);
        }
        else if (type == EnemyType.killer)
        {
            for (int i = 1; i <= 2; i++)
            {
                var label = Label(board, "Step" + i, i.ToString(), 52, 0, Color.black, 76);
                label.rectTransform.anchoredPosition = i == 1 ? At(1) : At(0, 1);
            }
        }
        const float duration = 3.25f;
        void Pose(float time)
        {
            float Phase(float delay, float length) => Mathf.SmoothStep(0, 1, (time - delay) / length);
            var foe = home;
            var fighter = start;
            float hit = 0;
            float prep = 0;
            bool fired = false;
            bool charging = false;
            float flight = 0;
            if (ranged)
            {
                prep = Phase(.22f, .42f) - Phase(1.63f, .3f);
                flight = Phase(1.04f, .58f);
                fired = flight > 0 && flight < 1;
                hit = Phase(1.56f, .1f) - Phase(1.66f, .35f);
                weapon.anchoredPosition = Vector2.Lerp(home, start, flight) + height;
                weapon.localRotation = Quaternion.Euler(0, 0, type == EnemyType.archer ? 205 : 180);
                if (fired && type == EnemyType.mag)
                {
                    projectile.sprite = MageFlame.Frame(time - 1.04f);
                    weapon.localScale = Vector3.one * Mathf.Lerp(.5f, 1.25f, flight);
                }
            }
            else if (windup)
            {
                prep = Phase(.18f, .54f) - Phase(1.85f, .35f);
                charging = type == EnemyType.brute && time > .53f && time < 1.86f;
                fighter = Vector2.Lerp(start, At(-2, -1), Phase(1.38f, .43f) - Phase(2.84f, .41f));
                if (type == EnemyType.Boss)
                    foe = Vector2.Lerp(home, start, Phase(1.9f, .25f) - Phase(2.18f, .4f));
            }
            else
            {
                float back = Phase(2.71f, .54f);
                if (type == EnemyType.killer)
                {
                    foe = Vector2.Lerp(home, At(1), Phase(.44f, .3f));
                    foe = Vector2.Lerp(foe, At(0, 1), Phase(.86f, .3f));
                }
                else
                {
                    foe = Vector2.Lerp(home, At(0, 1), Phase(.57f, .54f));
                }
                foe = Vector2.Lerp(foe, home, back);
                fighter = Vector2.Lerp(start, foe, .5f * (Phase(1.46f, .22f) - Phase(1.71f, .24f)));
                hit = Phase(1.61f, .1f) - Phase(1.74f, .35f);
                if (type == EnemyType.tank)
                {
                    plate.anchoredPosition = foe + Vector2.down * 57;
                    health.text = time is > 1.69f and < 2.91f ? "1" : "2";
                }
            }

            player.anchoredPosition = fighter + height;
            enemy.anchoredPosition = foe + height + Vector2.up * (charging ? 5 * Mathf.Sin(time * 29) : 0);
            enemy.localRotation = Quaternion.Euler(0, 0, windup ? -18 * prep : 0);
            target.color = Color.Lerp(Color.white, warning, prep);
            charge.gameObject.SetActive(charging);
            if (charging) charge.localScale = Vector3.one * (1.1f + .1f * Mathf.Sin(time * 13));
            playerView.color = Color.Lerp(Color.white, warning, ranged ? hit : 0);
            enemyView.color = Color.Lerp(Color.white, warning, ranged ? 0 : hit);
            flash.anchoredPosition = (ranged ? fighter : foe) + height;
            flash.localScale = Vector3.one * hit;
            weapon.gameObject.SetActive(fired);
        }
        Pose(0);
        DOVirtual.Float(0, duration, duration, Pose).SetEase(Ease.Linear).SetLoops(-1)
            .SetLink(card.gameObject, LinkBehaviour.KillOnDisable);
    }
}
