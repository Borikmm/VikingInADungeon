using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static RewardFire.Tile;
using static RewardFire;

// One scaled clock for the header, cards and two effects passes. Never grants a reward.
internal sealed class RewardStage
{
    private readonly Image _shade;
    private readonly RectTransform _banner;
    private readonly RectTransform[] _axes = new RectTransform[2];
    private readonly CanvasGroup[] _actions = new CanvasGroup[3];
    private readonly CanvasGroup _heading;
    private readonly RewardFire _back;
    private readonly RewardFire _front;
    private RewardCard[] _cards;
    private bool _hidden;
    private bool _reduced;
    private float _opened;
    private float _confirmed;
    private float _time;
    private float _picked;
    private float _scale;
    private float _nextFrame;
    private Vector2 _home;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern int VikingReducedMotion();
#endif

    internal RewardStage(Image shade, RectTransform grid, Image banner, Button eye, Button reroll, Button heal)
    {
        _shade = shade;
        _banner = banner.rectTransform;
        _heading = banner.gameObject.AddComponent<CanvasGroup>();
        _axes[0] = RewardArt.Part(_banner, "LeftAxe", "heading/axe", 100, 75, 150, 150).rectTransform;
        _axes[1] = RewardArt.Part(_banner, "RightAxe", "heading/axe", 804, 75, 150, 150).rectTransform;
        _axes[1].localScale = new Vector3(-1, 1, 1);
        _back = RewardFire.Create(grid.parent, "ForgeBack", DrawBack);
        _back.transform.SetSiblingIndex(shade.transform.GetSiblingIndex() + 1);
        _front = RewardFire.Create(grid.parent, "ForgeFront", DrawFront);
        _front.transform.SetSiblingIndex(_banner.GetSiblingIndex() + 1);
        _actions[0] = eye.targetGraphic.gameObject.AddComponent<CanvasGroup>();
        _actions[1] = reroll.targetGraphic.gameObject.AddComponent<CanvasGroup>();
        _actions[2] = heal.targetGraphic.gameObject.AddComponent<CanvasGroup>();
        foreach (var action in _actions)
        {
            action.blocksRaycasts = false;
        }
        Hide();
    }

    internal void Fit(float scale, bool heal)
    {
        _scale = scale;
        _home = new Vector2(0, (450 - (heal ? 70 : 78.5f)) * scale);
        foreach (var pass in new[] { _back, _front })
        {
            SagaHud.Place(pass.transform, .5f, .5f, 1600, 900);
            pass.transform.localScale = Vector3.one * scale;
        }
    }

    internal void Deal(Button[] buttons)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        _reduced = VikingReducedMotion() != 0;
#endif
        _hidden = false;
        _confirmed = float.NegativeInfinity;
        _opened = Time.time;
        _cards = new RewardCard[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            _cards[i] = buttons[i].GetComponent<RewardCard>();
        }
        Tick(true);
    }

    internal void Confirm()
    {
        _confirmed = Time.time;
        // A quick tap or keyboard submission still shows the response on the final layout.
        _opened = Min(_opened, _confirmed - 2.8f);
        Tick(true);
    }

    internal void Inspect(bool inspect)
    {
        _hidden = inspect;
        if (inspect)
        {
            _back.enabled = _front.enabled = false;
            return;
        }
        _opened = Min(_opened, Time.time - 2.8f);
        Tick(true);
    }

    internal void Hide()
    {
        _cards = null;
        _hidden = true;
        _back.enabled = _front.enabled = false;
        _shade.color = Color.white;
        Header(1, true);
    }

    internal void Tick(bool immediate = false)
    {
        if (_hidden || _cards == null || !immediate && Time.time < _nextFrame)
        {
            return;
        }
        _nextFrame = Time.time + 1f / 60;
        _time = Time.time - _opened;
        _picked = Time.time - _confirmed;
        // During the first reward lesson the spotlight replaces the heading and shrinks the grid.
        bool still = _reduced || !_banner.gameObject.activeSelf;
        if (still)
        {
            _opened = Min(_opened, Time.time - 2.8f);
        }
        _back.enabled = _front.enabled = !still;
        _shade.color = new Color(1, 1, 1, still ? 1 : SmoothStep(0, 1, _time / .28f));
        Header(_time, still);
        foreach (var card in _cards)
        {
            card.Animate(_time, _cards.Length, _picked, still);
        }
        if (!still)
        {
            _back.SetVerticesDirty();
            _front.SetVerticesDirty();
        }
    }

    private void Header(float t, bool still)
    {
        float entry = still ? 0 : Pow(1 - Clamp01(t / .45f), 3);
        float land = Max(0, t - .26f);
        float shift = still ? 0 : entry * 148 - 12 * Sin(19 * land) * Exp(-6 * land);
        _banner.anchoredPosition = _home + Vector2.up * (shift * _scale);
        _heading.alpha = still ? 1 : SmoothStep(0, 1, t / .18f);
        float spin = still ? 0 : 72 * entry + 15 * Sin(17 * land) * Exp(-5 * land) + 3 * Sin(2 * t);
        _axes[0].localRotation = Quaternion.Euler(0, 0, spin);
        _axes[1].localRotation = Quaternion.Euler(0, 0, -spin);
        for (int i = 0; i < _actions.Length; i++)
        {
            var action = _actions[i];
            action.alpha = still ? 1 : SmoothStep(0, 1, (t - .05f) / .32f);
            ((RectTransform)action.transform).anchoredPosition =
                Vector2.right * (entry * (i == 0 ? 180 : i == 1 ? -180 : 0));
        }
    }

    private Vector2 Axis(int side)
    {
        var pos = _back.transform.InverseTransformPoint(_axes[side].position);
        return new Vector2(800 + pos.x, 450 - pos.y);
    }

    private void DrawBack(RewardFire fire)
    {
        float t = _time;
        float fade = SmoothStep(0, 1, t / .38f);
        float pulse = .5f + .5f * Sin(t * 2.3f);
        fire.Stamp(Sky, 800, 48, 1700, 450, fade * (.45f + .13f * pulse));
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? 1 : -1;
            float x = i * 1600;
            fire.Stamp(Sky, x, 865, 670, 960, fade * (.68f + .2f * pulse));
            fire.Stamp(Hot, x, 904, 620, 190, fade * (.47f + .22f * pulse));
            fire.Stamp(Rays, x, 920, 900, 900, fade * .25f, t * .11f + i);
            var axe = Axis(i);
            fire.Stamp(Heat, axe.x, axe.y, 434, 324, .46f + .15f * Sin(t * 3));
            for (int j = 0; j < 42; j++)
            {
                float u = Repeat(t * (.42f + .5f * Noise(j + 9)) + Noise(j * 2) + i * .37f, 1);
                float start = Noise(j + 1) * 234;
                float px = x + side * (start + 18 * Sin(j + 6 * u));
                float py = 912 - u * (204 - start * .74f);
                float a = fade * Sin(u * PI) * (1 - start / 250);
                float radius = (1 - u) * 30 + 4;
                fire.Stamp(Heat, px, py, radius * 3.4f, radius * 4, a * .63f);
                fire.Stamp(Hot, px, py + 6, radius * 1.4f, radius * 2.6f, a * .74f);
            }
        }
        for (int i = 0; i < 100; i++)
        {
            float u = Repeat(Noise(i + 61) + (.07f + .17f * Noise(i * 3)) * t, 1);
            float x = Noise(i + 164) * 1600 + 40 * Sin(u * 5 + i);
            float d = 7 + 19 * Noise(i + 55);
            fire.Stamp(Ember, x, 926 - u * 970, d, d * 1.5f, fade * Sin(PI * u) * (.54f + .4f * Sin(i + t * 2)));
        }
        if (_cards != null)
        {
            var left = Axis(0);
            var right = Axis(1);
            foreach (var card in _cards)
            {
                var pos = _back.transform.InverseTransformPoint(card.transform.position);
                card.Backlight(fire, new Vector2(800 + pos.x, 450 - pos.y), left, right);
            }
        }
    }

    private void DrawFront(RewardFire fire)
    {
        float t = _time;
        float pulse = Repeat(t / 2.95f, 1);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            var axe = Axis(i);
            float glint = Pow(Sin(PI * Repeat(t * .56f + i * .54f, 1)), 4);
            fire.Stamp(Star, axe.x + 31 * side, axe.y - 35, 62, 62, glint, t * .65f);
            fire.Burst(axe.x, axe.y, t - .33f, .83f, 29, i * 37);
            fire.Burst(axe.x, axe.y, _picked - .24f, 1.22f, 38, i * 37);
            float x = 800 + side * 305 * (1 - 2 * pulse);
            fire.Stamp(Hot, x, axe.y - 50, 190, 22, .75f * Sin(PI * pulse));
            fire.Stamp(Star, x, axe.y - 50, 36, 36, .94f * Sin(PI * pulse));
        }
    }
}
