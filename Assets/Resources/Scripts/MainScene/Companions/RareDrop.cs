using DG.Tweening;
using TMPro;
using UnityEngine;

internal static class RareDrop
{
    private static Sprite _gem;
    internal static Sprite Gem => _gem ? _gem : _gem = CutStone();

    internal static Sprite Crown => SagaArt.Slice("TempleMarks", 1, new Rect(160, 0, 160, 160));

    internal static SpriteRenderer Mark(Transform parent, bool keeper)
    {
        var sign = new GameObject("Rare").AddComponent<SpriteRenderer>();
        sign.transform.SetParent(parent, false);
        float size = keeper ? .49f : .36f;
        SagaArt.Fit(sign, keeper ? Crown : Gem, size, size, 66);
        sign.transform.localPosition = new Vector3(-.34f, .46f);
        sign.transform.DOLocalMoveY(.55f, .59f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetLink(sign.gameObject);
        return sign;
    }

    internal static void Finish(SpriteRenderer sign, bool keeper)
    {
        sign.transform.DOKill();
        if (!keeper && Random.Range(0, 100) >= DataBook.Int("rare.stoneChance", 45))
        {
            sign.gameObject.SetActive(false);
            return;
        }
        int amount = DataBook.Int("rare.stones", 1);
        if (keeper)
        {
            amount = Mathf.Max(1, amount);
            SagaArt.Fit(sign, Gem, .36f, .36f, 66);
        }
        Fellowship.CreditStones(amount, true);
        sign.sortingOrder = 124;
        var count = new GameObject("Gems", typeof(RectTransform)).AddComponent<TextMeshPro>();
        count.transform.SetParent(sign.transform, true);
        count.transform.position = sign.transform.position + Vector3.left * .35f;
        count.rectTransform.sizeDelta = new Vector2(.76f, .38f);
        count.text = "+" + amount;
        count.font = SagaHud.Readable;
        count.fontStyle = FontStyles.Bold;
        count.fontSize = 3.2f;
        count.color = HubUi.Frost;
        count.outlineWidth = .28f;
        count.outlineColor = new Color32(7, 17, 47, 255);
        count.sortingOrder = 124;
        DOTween.Sequence().SetLink(sign.gameObject)
            .Append(sign.transform.DOScale(sign.transform.localScale * 1.65f, .21f).SetEase(Ease.OutBack))
            .Insert(0, sign.transform.DOLocalMoveY(1.15f, 1.14f).SetEase(Ease.OutQuad))
            .Insert(.92f, sign.transform.DOScale(Vector3.zero, .31f))
            .OnComplete(() => sign.gameObject.SetActive(false));
    }

    private static Sprite CutStone()
    {
        const int size = 160;
        var pixels = new Color32[size * size];
        var outline = new Color32(12, 21, 44, 255);
        var gold = new Color32(255, 197, 50, 255);
        for (int i = 0; i < pixels.Length; i++)
        {
            float px = i % size - 79.5f;
            float x = Mathf.Abs(px);
            float y = i / size - 79.5f;
            float rim = Mathf.Max(Mathf.Abs(y) + .615f * x - 76f, x - 62f);
            if (rim > 0)
            {
                continue;
            }

            Color32 fill;
            if (rim >= -14f)
            {
                fill = rim < -5 && rim > -10 ? gold : outline;
            }
            else if (y >= .625f * x)
            {
                fill = px <= 0 ? new Color32(194, 255, 255, 255) : new Color32(45, 237, 255, 255);
            }
            else if (y < -.625f * x)
            {
                fill = px <= 0 ? new Color32(20, 112, 218, 255) : new Color32(28, 54, 158, 255);
            }
            else
            {
                fill = px <= 0 ? new Color32(22, 185, 251, 255) : new Color32(0, 128, 233, 255);
            }
            if (Mathf.Abs(y) + .65f * x < 30 && x < 24)
            {
                fill = new Color32(58, 244, 247, 255);
            }
            if (Mathf.Sqrt(Mathf.Abs(px + 18)) + Mathf.Sqrt(Mathf.Abs(y - 21)) < 4.65f)
            {
                fill = new Color32(255, 255, 255, 255);
            }
            pixels[i] = fill;
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Point };
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
            100, 0, SpriteMeshType.FullRect);
    }
}
