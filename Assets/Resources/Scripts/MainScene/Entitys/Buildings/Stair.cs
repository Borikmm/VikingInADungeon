using DG.Tweening;
using UnityEngine;

public class Stair : BaseBuilding
{
    private static Sprite _pointer;

    private void Start()
    {
        SagaArt.Fit(GetComponent<SpriteRenderer>(), SagaArt.Item(2), .82f, .79f, 12);
        // Keep the exit and its hit area still. Only the surrounding marker and pointer move.
        var ring = CellMarker.Create(transform, true);
        ring.name = "Exit pulse";
        ring.sortingOrder = 11;
        DOTween.Sequence().SetLink(gameObject)
            .Append(ring.transform.DOScale(ring.transform.localScale * 1.33f, 1.16f).SetEase(Ease.OutCubic))
            .Join(ring.DOFade(0, 1.16f).SetEase(Ease.InQuad))
            .SetLoops(-1);

        var arrow = new GameObject("Exit arrow").AddComponent<SpriteRenderer>();
        arrow.transform.SetParent(transform, false);
        if (!_pointer)
        {
            _pointer = DrawArrows();
        }
        // Keep both arrows inside the opening, clear of the HUD above the top row.
        SagaArt.Fit(arrow, _pointer, .46f, .39f, 13);
        float unit = 1 / transform.lossyScale.y;
        arrow.transform.localPosition = Vector3.up * (.1f * unit);
        arrow.transform.DOLocalMoveY(-.065f * unit, .55f)
            .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
    }

    private static Sprite DrawArrows()
    {
        const int width = 112;
        const int height = 94;
        var pixels = new Color32[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            int x = Mathf.Abs(i % width - width / 2);
            int y = i / width - x / 2;
            int edge = Mathf.Max(x - 52, Mathf.Min(Mathf.Abs(y - 16), Mathf.Abs(y - 52)) - 16);
            pixels[i] = edge switch
            {
                > 0 => default,
                > -6 => new Color32(16, 11, 5, 255),
                > -11 => new Color32(255, 169, 21, 255),
                _ => new Color32(255, 249, 183, 255)
            };
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { filterMode = FilterMode.Point };
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f,
            100, 0, SpriteMeshType.FullRect);
    }

    public override void Interact()
    {
        if ((bool)BootStrap.GameInfoManager.GetProperty("newGame"))
        {
            DOTween.KillAll();
            BootStrap.GameInfoManager.ChangeProperty("newGame", false);
            AchievementsManager.Instance.AddProgress("Training", 1);
            BootStrap.LoadScene(1);
            return;
        }
        MainGameLoopMechanic.CanIter = false;
        BootStrap.EventBus.Raise(new GiveRewards());
    }
}
