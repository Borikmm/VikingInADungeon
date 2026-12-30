using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GuideIllustration;

// Иллюстрация на бумажном поле. Переставляет только картинки и не обращается к настоящим фигурам.
internal static class DeepScene
{
    internal static void Draw(RectTransform card, DeepTrial trial, Feat? feat, int power)
    {
        var board = LessonCard.Example(card);
        var body = card.Find("Effect").GetComponent<TMP_Text>();
        body.textWrappingMode = TextWrappingModes.Normal;
        body.fontSizeMax = 34;
        SagaHud.Place(body.transform, .5f, .5f, 930, 123, 0, -145);
        var action = card.Find("Action").GetComponent<TMP_Text>();
        action.fontSizeMax = 36;
        SagaHud.Place(action.transform, .5f, .5f, 937, 51, 0, -56);
        var tip = card.Find("Tip").GetComponent<TMP_Text>();
        tip.color = SagaMenu.Gold;
        tip.fontSizeMax = 34;
        SagaHud.Place(tip.transform, .5f, .5f, 946, 55, 0, -237);

        Vector2 At(int i) => new(138 * (i - 2), i % 2 == 0 ? 13 : -45);
        Vector2 Actor(int i) => At(i) + Vector2.up * 18;
        RectTransform ImageAt(string name, Sprite art, int index, float size) =>
            Picture(board, name, art, Actor(index), size);
        var tiles = new Image[5];
        for (int i = 0; i < tiles.Length; i++)
        {
            tiles[i] = SagaHud.Image(board, "Hex", SagaArt.Item(0));
            SagaHud.Place(tiles[i].transform, .5f, .5f, 189, 121, At(i).x, At(i).y);
        }
        int start = feat == Feat.SmokeTrail || trial == DeepTrial.Rain ? 1 : 0;
        var hero = ImageAt("Fighter", SagaArt.Viking(HeroPath.None), start, 138);
        Picture(hero, "Weapon", SagaArt.Item(3), Palm(HeroPath.None, 138) + Handle(73), 73);
        var foe = ImageAt("Target", SagaArt.Actor(feat == Feat.SmokeTrail ? 3 : 2), 4, 121);
        var other = ImageAt("Other", SagaArt.Actor(2), 2, 114);
        other.gameObject.SetActive(trial == DeepTrial.Bearer ||
            feat is Feat.HuntSeal or Feat.ThunderRing or Feat.FlameLegacy or Feat.ReturnBanner);
        var symbol = feat.HasValue ? Feats.Icon(feat.Value) : DeepRules.Icon(trial);
        var badge = ImageAt("Symbol", symbol, 3, 73);
        var count = SagaHud.Text(board, "", 39);
        LessonCard.Readable(count, 39);
        count.color = SagaMenu.Gold;
        count.outlineWidth = .24f;
        count.outlineColor = new Color32(16, 8, 24, 255);
        SagaHud.Place(count.transform, .5f, .5f, 265, 55, 0, 130);

        void Move(RectTransform actor, int from, int to, float t, float begin)
        {
            float p = Mathf.SmoothStep(0, 1, (t - begin) * 2);
            actor.anchoredPosition = Vector2.Lerp(Actor(from), Actor(to), p) + Vector2.up * (80 * p * (1 - p));
        }
        void Mark(int i, float t, string value)
        {
            count.text = value;
            count.rectTransform.anchoredPosition = new Vector2(At(i).x, 117 + 15 * Mathf.Sin(t * 3));
        }
        void Hit(RectTransform target, float t, float begin)
        {
            target.GetComponent<Image>().color = Color.Lerp(Color.red, Color.white, Mathf.Clamp01(Mathf.Abs(t - begin) * 3));
        }

        if (trial == DeepTrial.Bearer)
        {
            other.anchoredPosition = Actor(3);
            var shield = ImageAt("Shield", GuardianShield.Icon, 3, 75);
            badge.anchoredPosition = Actor(4) + Vector2.up * 73;
            Loop(board, 4, t =>
            {
                bool defending = t < 2;
                foe.localScale = badge.localScale = shield.localScale = Vector3.one * Mathf.Clamp01((2 - t) * 3);
                Mark(3, t, t < .7f || t > 2 && t < 2.7f ? "" : "−" + (defending ? DeepRules.Guard(8) : 8));
                Hit(other, t, defending ? .7f : 2.7f);
            });
        }
        else if (trial == DeepTrial.Rain)
        {
            var a = ImageAt("Warning", symbol, 1, 80);
            var b = ImageAt("Warning", symbol, 2, 80);
            var fire = ImageAt("Meteor", Feats.Icon(Feat.FlameLegacy), 3, 105);
            Loop(board, 4, t =>
            {
                Move(hero, 1, 0, t, .85f);
                Move(foe, 4, 3, t, 1.65f);
                fire.anchoredPosition = Actor(3) + Vector2.up * Mathf.Clamp01((2.85f - t) * 2) * 149;
                fire.gameObject.SetActive(t > 2.35f && t < 3.27f);
                badge.gameObject.SetActive(t < 2.85f);
                a.gameObject.SetActive(t < 2.85f);
                b.gameObject.SetActive(t < 2.85f);
                Hit(foe, t, 2.85f);
            });
        }
        else if (trial == DeepTrial.Hunt)
        {
            Loop(board, 4, t =>
            {
                if (t < 1.8f) Move(foe, 4, 3, t, .4f);
                else if (t < 2.45f) Move(foe, 3, 2, t, 1.8f);
                else Move(foe, 2, 1, t, 2.45f);
                badge.anchoredPosition = foe.anchoredPosition + new Vector2(57, 48);
                Mark(2, t, t < 1 ? "<" : "<<");
            });
        }
        else if (feat == Feat.HuntSeal)
        {
            badge.anchoredPosition = Actor(4) + new Vector2(-61, 43);
            Loop(board, 4, t =>
            {
                other.localScale = Vector3.one * Mathf.Clamp01((1.7f - t) * 3);
                Mark(4, t, t < 1.7f ? "III" : t < 2.7f ? "−" + power : "II");
                Hit(foe, t, 1.7f);
            });
        }
        else if (feat == Feat.ThunderRing)
        {
            other.anchoredPosition = Actor(3) + Vector2.up * 105;
            var bolt = ImageAt("Lightning", symbol, 4, 87);
            Loop(board, 4, t =>
            {
                for (int i = 1; i <= 3; i++)
                    tiles[i].color = t >= .68f * i && t < 2.75f ? HubUi.Frost : Color.white;
                int step = Mathf.Clamp((int)(t / .68f), 0, 2);
                Move(hero, step, step + 1, t, .2f + step * .68f);
                badge.anchoredPosition = other.anchoredPosition;
                badge.gameObject.SetActive(t > 2.2f && t < 2.75f);
                bolt.gameObject.SetActive(t > 2.2f && t < 2.75f);
                Mark(2, t, t > 2.2f ? "−" + power : step + "/3");
                Hit(foe, t, 2.53f);
                Hit(other, t, 2.53f);
            });
        }
        else if (feat == Feat.SmokeTrail)
        {
            var arrow = ImageAt("Arrow", SagaArt.Item(6), 4, 86);
            arrow.localRotation = Quaternion.Euler(0, 0, 180);
            badge.anchoredPosition = Actor(1);
            Loop(board, 4, t =>
            {
                Move(hero, 1, 0, t, .41f);
                badge.gameObject.SetActive(t > .9f && t < 2.4f);
                arrow.gameObject.SetActive(t > 1.2f && t < 2.8f);
                arrow.anchoredPosition = Vector2.Lerp(Actor(4), Actor(0), Mathf.Clamp01((t - 1.2f) / 1.6f));
                arrow.localScale = Vector3.one * (t > 2.4f ? .5f : 1);
                Mark(1, t, t > 2.4f ? "−" + power : "");
            });
        }
        else if (feat == Feat.ReturnBanner)
        {
            badge.anchoredPosition = Actor(0);
            Loop(board, 4, t =>
            {
                Move(hero, 1, 0, t, 2.2f);
                other.localScale = Vector3.one * Mathf.Clamp01((1.6f - t) * 3);
                badge.gameObject.SetActive(t < 2.7f);
                tiles[0].color = t > 1.6f ? HubUi.Mint : Color.white;
                Mark(0, t, t < 1.6f ? "2/3" : t < 2.7f ? "3/3" : "+" + power);
            });
        }
        else
        {
            var next = ImageAt("Follower", SagaArt.Actor(2), 3, 111);
            badge.anchoredPosition = Actor(3);
            other.anchoredPosition = Actor(3);
            Loop(board, 4, t =>
            {
                other.localScale = Vector3.one * Mathf.Clamp01((1.2f - t) * 3);
                badge.gameObject.SetActive(t > 1.2f && t < 2.6f);
                Move(next, 2, 3, t, 2.1f);
                Mark(3, t, t > 2.6f ? "−" + power : "");
                Hit(foe, t, 2.6f);
                Hit(next, t, 2.6f);
            });
        }
    }
}
