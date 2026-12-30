using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

internal static class TempleMotion
{
    private static readonly float[] Heights = { .70f, .78f, .85f, .90f, .95f, 1 };

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern int VikingReducedMotion();
#endif

    internal static Image Building(RectTransform parent, bool square)
    {
        HubUi.Art(parent, "Ground", TempleArt.Ground, 0, 0, 1, 1, false);
        var facade = HubUi.Art(parent, square ? "Stall" : "Temple", TempleView.Icon, 0, 0, 1, 1);
        SetStage(facade, Temple.Level, square);
        return facade;
    }

    internal static void SetStage(Image facade, int level, bool square = false)
    {
        float height = (square ? 239 : 466) * Heights[level];
        float x = square ? 108.5f : 446.5f;
        float y = square ? 160 : 796;
        var ground = facade.transform.parent.Find("Ground");
        SagaHud.Place(ground, 0, 1, height * 1.18f, height * .206f, x, 12 - y);
        facade.sprite = TempleArt.Stage(level);
        var rect = facade.rectTransform;
        SagaHud.Place(rect, 0, 1, height * 1.18f, height, x, -y);
        rect.pivot = new Vector2(.5f, 0);
    }

    internal static void Celebrate(RectTransform square, Action finished)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (VikingReducedMotion() != 0)
        {
            BootStrap.MusicManager.PlaySound("Pickup");
            finished();
            return;
        }
#endif
        // The entire page is retired when the counter reopens. Leave its controls disabled throughout.
        square.gameObject.AddComponent<CanvasGroup>().interactable = false;
        var temple = square.Find(HubGround.Names[HubGround.Shrine]);
        var stall = temple.Find("Stall").GetComponent<Image>();
        var ground = temple.Find("Ground") as RectTransform;
        int level = Temple.Level;
        SetStage(stall, level - 1, true);
        temple.Find("Sign").SetParent(square, true);
        var shade = HubUi.Art(square, "TempleUpgrade", null, 960, 540, 1920, 1080);
        shade.color = new Color32(0, 9, 17, 137);
        shade.raycastTarget = true;
        var glow = HubUi.Art(square, "Glow", TempleArt.Glow, 960, 688, 640, 640);
        temple.SetAsLastSibling();

        var sparks = HubUi.Box(square, "Sparks", 960, 705, 576, 520);
        var ring = sparks.gameObject.AddComponent<CanvasGroup>();
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30 * Mathf.Deg2Rad;
            float size = i % 2 == 0 ? .65f : 1;
            HubUi.Art(sparks, "Spark", TempleArt.Spark, 288 + 263 * Mathf.Cos(angle),
                260 + 232 * Mathf.Sin(angle), 40 * size, 44 * size);
        }

        // _Color is a material property. A private instance keeps the flash off other UI images.
        var flash = new Material(stall.material);
        stall.material = flash;
        bool swapped = false;
        void Frame(float t)
        {
            if (!swapped && t >= .25f)
            {
                swapped = true;
                SetStage(stall, level, true);
                BootStrap.MusicManager.PlaySound("Pickup");
            }
            if (swapped)
            {
                float scale = t <= .65f ? Mathf.Lerp(.89f, 1.56f, EaseAt((t - .25f) / .4f, true))
                    : Mathf.Lerp(1.56f, 1, EaseAt((t - .65f) / .6f, true));
                ground.localScale = stall.transform.localScale = Vector3.one * scale;
                ground.anchoredPosition = new Vector2(108.5f, scale * 12 - 160);
                float light = 2 - EaseAt(t - .25f, true);
                flash.color = new Color(light, light, light, 1);
            }
            glow.canvasRenderer.SetAlpha(t < .58f ? EaseAt((t - .38f) / .2f) : 1 - EaseAt((t - .58f) / .8f));
            float progress = (t - .45f) / 1.01f;
            sparks.localScale = Vector3.one * Mathf.Lerp(.24f, 1.28f, EaseAt(progress));
            ring.alpha = progress <= .25f ? EaseAt(progress / .25f) : 1 - EaseAt((progress - .25f) / .75f);
        }
        Frame(0);
        DOVirtual.Float(0, 1.35f, 1.35f, Frame).SetEase(Ease.Linear)
            .SetLink(square.gameObject, LinkBehaviour.KillOnDisable)
            .OnComplete(() => finished()).OnKill(() => UnityEngine.Object.Destroy(flash));
    }

    // Invert the x coordinate of the cubic Bézier tracks in Kit/Motion/Motion.json.
    private static float EaseAt(float t, bool raise = false)
    {
        if (t <= 0 || t >= 1) return Mathf.Clamp01(t);
        float low = 0, high = 1;
        for (int i = 0; i < 12; i++)
        {
            float mid = (low + high) / 2;
            if (Cubic(mid, raise ? .22f : 0, raise ? .46f : .58f) < t) low = mid;
            else high = mid;
        }
        return Cubic((low + high) / 2, raise ? .62f : 0, 1);
    }

    private static float Cubic(float t, float a, float b) =>
        3 * t * (1 - t) * (a * (1 - t) + b * t) + t * t * t;
}
