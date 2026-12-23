using DG.Tweening;
using TMPro;
using UnityEngine;

internal static class CombatFloat
{
    internal static void Damage(BaseEntity target, int loss)
    {
        if (loss <= 0 || !target || !target.ThisMapSell)
        {
            return;
        }
        var root = Root(target, "HitNumber", -.34f);
        Backing(root, loss >= 10 ? .92f : .69f, .52f);
        var label = Label(root, "−" + loss, 5.2f, target is Player ? new Color32(255, 103, 90, 255) : Color.white);
        Rise(root, label, -.16f);
    }

    internal static void Coin(Enemy target, int amount)
    {
        if (amount <= 0 || !target || !target.ThisMapSell)
        {
            return;
        }
        var root = Root(target, "GoldEarned", .56f);
        Backing(root, amount >= 10 ? 1.15f : .98f, .46f);
        var coin = new GameObject("Coin").AddComponent<SpriteRenderer>();
        coin.transform.SetParent(root, false);
        SagaArt.Fit(coin, HubArt.Coin, .39f, .39f, 118);
        coin.transform.localPosition = Vector3.left * .29f;
        var label = Label(root, "+" + amount, 3.8f, new Color32(255, 221, 78, 255));
        label.transform.localPosition = Vector3.right * .24f;
        Rise(root, label, .18f);
    }

    private static Transform Root(BaseEntity target, string name, float x)
    {
        var root = new GameObject(name).transform;
        root.SetParent(target.ThisMapSell.transform, true);
        root.position = target.ThisMapSell.transform.position + new Vector3(x, .35f);
        return root;
    }

    private static void Backing(Transform parent, float width, float height)
    {
        var plate = new GameObject("Contrast").AddComponent<SpriteRenderer>();
        plate.transform.SetParent(parent, false);
        SagaArt.Fit(plate, SagaArt.Plate(4), width, height, 117);
        plate.color = new Color(1f, 1f, 1f, .94f);
    }

    private static TextMeshPro Label(Transform root, string value, float size, Color ink)
    {
        var text = new GameObject("Number", typeof(RectTransform)).AddComponent<TextMeshPro>();
        text.transform.SetParent(root, false);
        text.rectTransform.sizeDelta = new Vector2(1.7f, .72f);
        text.font = SagaHud.Readable;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = size;
        text.color = ink;
        text.outlineColor = new Color32(52, 16, 5, 255);
        text.outlineWidth = .29f;
        text.sortingOrder = 119;
        text.text = value;
        return text;
    }

    private static void Rise(Transform root, TextMeshPro label, float drift)
    {
        Vector3 full = root.localScale;
        root.localScale = full * .34f;
        DOTween.Sequence().SetLink(root.gameObject, LinkBehaviour.KillOnDisable)
            .Append(root.DOScale(full, .14f).SetEase(Ease.OutBack))
            .Insert(0, root.DOMove(root.position + new Vector3(drift, .72f), .85f).SetEase(Ease.OutQuad))
            .Insert(.57f, label.DOFade(0, .28f))
            .Insert(.64f, root.DOScale(Vector3.zero, .23f))
            .OnKill(() =>
            {
                if (root)
                {
                    Object.Destroy(root.gameObject);
                }
            });
    }
}
