using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static RewardFire.Tile;
using static RewardFire;

public partial class RewardCard
{
    private RectTransform _visual;
    private RectTransform _crop;
    private CanvasGroup _opacity;
    private Image _left;
    private Image _right;
    private RewardFire _glow;
    private RewardFire _rim;
    private RewardFire _focus;
    private RewardFire _shine;
    private Vector2 _center;
    private float _size;
    private float _width;
    private int _index;
    private int _rank;
    private bool _compact;
    private string _identity;
    private Vector2[] _seam;
    private float _perimeter;
    private bool _focused;
    private bool _muted;
    private bool _still;
    private float _from;
    private float _lift;
    private float _changed;
    private float _time;
    private float _hover;
    private float _land;
    private float _picked;

    private float Flare => _chosen ? 1 : _lift;
    private float Travel => _compact ? .62f : 1;

    private void SetMotion(RunReward card, int index, float width, bool compact)
    {
        _identity = card.Id;
        _rank = card.IsPath ? 0 : (int)card.Rarity + 1;
        _index = index;
        _width = width;
        _compact = compact;
        _size = compact ? 127 : width < 400 ? 218 : 228;
        _center = compact ? new Vector2(95, 78.5f) : new Vector2(width / 2, 158);
        float k = _size / 300;
        Put(_medal, _center.x, _center.y, 212 * k, 212 * k);
        Put(_left, 0, 0, 94 * k, 122 * k);
        Put(_right, 0, 0, 94 * k, 122 * k);
        _left.rectTransform.pivot = _right.rectTransform.pivot = new Vector2(.88f, .5f);
        _right.transform.localScale = new Vector3(-1, 1, 1);
        SagaHud.Place(_crop, 0, 1, _center.x * 2 - 16, compact ? 92 : 148);
        _seam = compact
            ? new Vector2[] { new(25, 4), new(462, 4), new(483, 25), new(483, 293), new(462, 314),
                new(25, 314), new(4, 293), new(4, 25) }
            : new Vector2[] { new(12, 20), new(width - 12, 20), new(width - 12, 600),
                new(width / 2, 665), new(12, 600) };
        _perimeter = 0;
        for (int i = 0; i < _seam.Length; i++)
        {
            _perimeter += Vector2.Distance(_seam[i], _seam[(i + 1) % _seam.Length]);
        }
        ResetMotion();
    }

    private void ResetMotion()
    {
        _chosen = _muted = _focused = _pressed = false;
        _from = _lift = _time = 0;
        _picked = _land = _hover = 99;
        _changed = Time.time;
        _focus.enabled = false;
        _choice.sprite = RewardArt.Get("Select/normal");
        _check.gameObject.SetActive(false);
        _opacity.alpha = 1;
        _bg.raycastTarget = true;
        RestPose();
    }

    private void RestPose()
    {
        _visual.anchoredPosition = Vector2.zero;
        _visual.localScale = Vector3.one;
        _visual.localRotation = Quaternion.identity;
        if (_size > 0)
        {
            Parts(0, 0, 0, true);
        }
    }

    internal void Animate(float time, int count, float picked, bool still)
    {
        _time = time;
        bool settle = still && !_still;
        _still = still;
        _picked = _chosen ? picked : 99;
        float age = time - .18f - .145f * _index;
        float elapsed = Time.time - _changed;
        _hover = _focused && !still ? elapsed : 99;
        _lift = SmoothStep(_from, _focused ? 1 : 0, elapsed / (_focused ? .15f : .17f));
        _land = still || _chosen || _muted ? 99 : age - .35f;
        _bg.raycastTarget = still || age >= .13f;
        _glow.enabled = _rim.enabled = _shine.enabled = !still;
        if (still)
        {
            if (settle)
            {
                _lift = 0;
                RestPose();
            }
            _lift = _focused ? 1 : 0;
            _opacity.alpha = _muted ? .55f : 1;
            return;
        }

        float entry = Clamp01(age / .35f);
        float t = Max(0, _land);
        float recoil = Exp(-_picked * 6) * Sin(_picked * 24);
        float offset = _index - (count - 1) * .5f;
        float y = (1 - entry * entry) * 288 + 23 * Sin(26 * t) * Exp(-8 * t);
        float squash = 1 + .066f * Sin(32 * t) * Exp(-9 * t);
        float angle = (offset == 0 ? 1 : offset) * (.051f * (1 - entry) - .042f * Sin(t * 18) * Exp(-6 * t));
        float zoom = 1 + .021f * _lift + (_chosen ? .022f : 0) - (_pressed ? .022f : 0) + .058f * recoil;
        _visual.anchoredPosition = Vector2.up * ((y + 8 * Flare - (_pressed ? 4 : 0) + 9 * recoil) * Travel);
        _visual.localRotation = Quaternion.Euler(0, 0, angle * Rad2Deg);
        _visual.localScale = new Vector3(zoom, zoom * squash, 1);
        _opacity.alpha = (_chosen ? 1 : SmoothStep(0, 1, age / .19f)) * (_muted ? .55f : 1);

        float wave = Sin(time * 3.2f + _index * 1.83f);
        float bounce = Sin(t * 17) * Exp(-4.3f * t);
        float kick = _hover < 1 ? Pow(Sin(PI * _hover), 2) : 0;
        Parts(wave, bounce, kick, false);
        _glow.SetVerticesDirty();
        _rim.SetVerticesDirty();
        _shine.SetVerticesDirty();
        if (_focus.enabled)
        {
            _focus.SetVerticesDirty();
        }
    }

    private void Parts(float wave, float bounce, float kick, bool reset)
    {
        float bob = (_compact ? .55f : 1) * (2.5f * wave - 6 * bounce - 3 * _lift);
        var center = new Vector2(_center.x, -_center.y - bob);
        _image.rectTransform.anchoredPosition = _medal.rectTransform.anchoredPosition = center;
        _crop.anchoredPosition = center + Vector2.up * (_compact ? 0 : 4);
        float k = _size / 300;
        float tilt = 3.1f * wave - 6 * _lift - 12 * bounce - 9 * kick;
        _left.rectTransform.anchoredPosition = center + new Vector2(-67.28f, 29) * k;
        _right.rectTransform.anchoredPosition = center + new Vector2(67.28f, 29) * k;
        _left.transform.localRotation = Quaternion.Euler(0, 0, tilt);
        _right.transform.localRotation = Quaternion.Euler(0, 0, -tilt);
        _choice.transform.localScale = Vector3.one * (1 + .045f * _lift + (_chosen ? .028f : 0));
        _image.transform.localScale = Vector3.one * (1 + .048f * wave + .105f * _lift +
            (_chosen ? .085f : 0) + .16f * bounce);
        float theta = _time * 3.2f + _index * 1.83f;
        float angle = 3 * Sin(theta * .85f) + bounce * 12;
        if (_identity is "speed1" or "speed2")
        {
            angle += 360 * SmoothStep(0, 1, (_hover - .06f) / .96f);
        }
        else
        {
            angle += _identity == "feat.Split" ? kick * 21 * Sin(_hover * 13) : -19 * kick * Cos(_hover * 6);
        }
        _image.transform.localRotation = reset ? Quaternion.identity : Quaternion.Euler(0, 0, -angle);

        for (int i = 0; i < _rank; i++)
        {
            float age = _land + .12f - i * .082f;
            float pop = age > 0 ? Exp(-4 * age) * Sin(20 * age) : 0;
            float sparkle = reset ? 0 : Pow(Max(0, Sin(theta * 1.42f - i * .8f)), 5);
            _stars[i].transform.localScale = Vector3.one * SmoothStep(0, 1, (age + .12f) / .12f)
                * (1 + .44f * pop + .12f * sparkle);
            _stars[i].transform.localRotation = Quaternion.Euler(0, 0, 12 * pop - 6 * sparkle);
        }
    }

    private Vector2 SeamPoint(float phase)
    {
        float distance = Repeat(phase, 1) * _perimeter;
        for (int i = 0; i < _seam.Length; i++)
        {
            var a = _seam[i];
            var b = _seam[(i + 1) % _seam.Length];
            float length = Vector2.Distance(a, b);
            if (distance <= length)
            {
                return Vector2.Lerp(a, b, distance / length);
            }
            distance -= length;
        }
        return _seam[0];
    }

    private void DrawOutline(RewardFire fire)
    {
        for (int i = 0; i < _seam.Length; i++)
        {
            var corner = _seam[i];
            fire.Line(corner, _seam[(i + 1) % _seam.Length], 3.2f, 1);
            fire.Stamp(Hot, corner.x, corner.y, 76, 76, .64f);
            float d = _still ? 27 : 32 + 6 * Sin(_time * 4);
            fire.Stamp(Star, corner.x, corner.y, d, d, 1, _still ? 0 : _time);
        }
    }

    private void DrawRim(RewardFire fire)
    {
        for (int i = 0; i < 2; i++)
        {
            float phase = i * .5f + _time * .235f + _index * .27f;
            var p = SeamPoint(phase);
            float power = .33f + .65f * Flare + .05f * _rank;
            for (int j = 0; j < 11; j++)
            {
                float k = 1 - j / 11f;
                fire.Line(SeamPoint(phase - j * .005f), SeamPoint(phase - (j + 1) * .005f), 1 + 4 * k, k * power);
            }
            fire.Stamp(Star, p.x, p.y, 29 + 20 * Flare, 29 + 20 * Flare, power, _time * 2);
            int side = i == 0 ? -1 : 1;
            float x = i == 0 ? 15 : _width - 15;
            float top = _compact ? 8 : 20;
            fire.Burst(x, top, _land, Travel, 41, side * 97 + _index * 5, -88);
            fire.Burst(_center.x + side * 70, _center.y, _hover, .72f * Travel, 21, side * 4, -45);
            if (_chosen)
            {
                float y = _compact ? 308 : 599;
                fire.Burst(x, top, _picked, Travel, 42, 35 + side, -68);
                fire.Burst(x, y, _picked, Travel * 1.45f, 62, 47 + side, -178);
                fire.Stamp(Hot, x, y, 220, 220, Exp(-3.2f * _picked));
            }
        }
        if (!_compact)
        {
            fire.Streak(_width, 20, 25, _land / .65f, .85f);
            fire.Streak(_width, 20, 25, _hover / .65f, .92f);
        }
    }

    private void DrawShine(RewardFire fire)
    {
        var rect = _choice.rectTransform.rect;
        fire.Streak(rect.width, rect.height / 2, rect.height - 12, _hover / .64f, .57f);
        fire.Streak(rect.width, rect.height / 2, rect.height - 12, (_land - .17f) / .7f, .49f);
        fire.Streak(rect.width, rect.height / 2, rect.height - 12, _picked / .68f, .90f);
    }

    private void DrawMedal(RewardFire fire)
    {
        float x = _center.x - 8;
        float y = _compact ? 46 : 78;
        float k = _size * .288f / 69;
        float power = .56f + .07f * _rank + .36f * _lift + (_chosen ? .25f : 0);
        float t = _time + _index * 1.51f;
        for (int i = 0; i < 3; i++)
        {
            float angle = t * (1.5f + i * .35f) + PI * 2 * i / 3;
            float d = (73 + 7 * i + 2 * Sin(t * 3)) * 2.85f * k;
            fire.Stamp(Arc, x, y, d, d, power, angle);
        }
        for (int i = 0; i < 22; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float u = Repeat(Noise(i * 13) + t * (.45f + .32f * Noise(i)), 1);
            float px = x + side * (65 + Noise(17 + i) * 94 + 8 * Sin(i + u * 5)) * k;
            float py = y + (82 - u * 148) * k;
            float alpha = Sin(PI * u) * power;
            fire.Stamp(Ember, px, py, 23 * k, 27 * k, alpha);
            if (i < 4 + 2 * _rank)
            {
                float d = k * (18 + 15 * Noise(i + 3) + Flare * 8);
                fire.Stamp(Star, px, py, d, d, alpha, t + i);
            }
            if (i < 2)
            {
                fire.Stamp(Heat, x + side * 76 * k, y, 144 * k, 152 * k, .22f * power + .1f * Sin(t * 3.1f));
            }
        }
        fire.Flash(x, y, 80 * k, _land / .65f, .85f);
        fire.Flash(x, y, 67 * k, _hover / .5f, .54f);
        fire.Flash(x, y, 111 * k, _picked / .75f, 1.48f);
    }

    internal void Backlight(RewardFire fire, Vector2 center, Vector2 left, Vector2 right)
    {
        if (Flare == 0)
        {
            return;
        }
        float y = center.y - (_compact ? 160 : 335);
        fire.Stamp(Heat, center.x, center.y, _width * 1.86f, _compact ? 602 : 1260, Flare * .97f);
        fire.Stamp(Rays, center.x, y + _center.y, _width * 3, _width * 3, Flare * .54f, _time * .24f);
        if (!_chosen)
        {
            return;
        }
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            var end = i == 0 ? left : right;
            var start = new Vector2(center.x + side * (_width / 2 - 17), y + 18);
            float t = Clamp01(_picked / .94f);
            float alpha = Pow(Max(0, Sin(PI * t)), .58f);
            float head = 1 - (1 - t) * (1 - t);
            Vector2 Point(float a)
            {
                float p = Max(0, a);
                return Vector2.Lerp(start, end, p) + new Vector2(side * 48, -58 + 8 * Sin(18 * p)) * Sin(PI * p);
            }
            for (int j = 0; j < 20; j++)
            {
                float p = head - j * .013f;
                fire.Line(Point(p), Point(p - .013f), 4, alpha * (1 - j / 20f));
            }
            var tip = Point(head);
            fire.Stamp(Star, tip.x, tip.y, 65, 65, alpha, _picked * 4);
        }
    }
}
