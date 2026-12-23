using DG.Tweening;
using UnityEngine;

// The actor falls in place. Its logical cell and any weapon already on the ground stay intact.
internal static class HeroFall
{
    internal static Sequence Play(Player hero)
    {
        var actor = hero.transform.Find("Saga").GetComponent<SpriteRenderer>();
        var body = actor.transform;
        var origin = hero.transform.position;
        var start = body.position;
        actor.sortingOrder = 85;
        var fall = DOTween.Sequence().SetLink(hero.gameObject, LinkBehaviour.KillOnDisable);
        fall.Append(body.DOMove(start + new Vector3(-.08f, .14f), .13f).SetEase(Ease.OutQuad))
            .Join(body.DORotate(new Vector3(0, 0, 14), .13f))
            .Join(actor.DOColor(new Color(1, .52f, .31f), .11f))
            .Append(body.DOMove(origin + new Vector3(-.14f, -.06f), .34f).SetEase(Ease.InQuad))
            .Join(body.DORotate(new Vector3(0, 0, 83), .34f).SetEase(Ease.InCubic))
            .Join(actor.DOColor(new Color(.82f, .74f, .68f), .27f))
            .Append(body.DOMoveY(origin.y + .025f, .09f).SetLoops(2, LoopType.Yoyo))
            .Join(body.DORotate(new Vector3(0, 0, 73), .09f).SetLoops(2, LoopType.Yoyo))
            .Append(actor.DOColor(new Color(.43f, .52f, .56f, .7f), .22f));
        if (hero.HasAxe && hero.GetComponentInChildren<AxeThrow>() is AxeThrow weapon)
        {
            fall.Insert(.08f, weapon.transform.DOJump(origin + new Vector3(.42f, -.13f), .22f, 1, .46f))
                .Insert(.08f, weapon.transform.DORotate(new Vector3(0, 0, -104), .46f).SetEase(Ease.InQuad));
        }

        // Brief gold sparks at the point of contact, clear of the result card.
        for (int i = 0; i < 7; i++)
        {
            var spark = new GameObject("Ember").AddComponent<SpriteRenderer>();
            spark.transform.SetParent(hero.transform, false);
            spark.transform.position = origin + Vector3.down * .31f;
            spark.sprite = SparkSprite();
            spark.sortingOrder = 88;
            spark.color = new Color(1f, .77f, .22f, 0);
            float angle = (.12f + i * .125f) * Mathf.PI;
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
            spark.transform.rotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
            spark.transform.localScale = new Vector3(.16f, .052f, 1f);
            var end = spark.transform.position + direction * (i % 2 == 0 ? .8f : .52f);
            fall.Insert(.45f, spark.DOFade(1, .04f))
                .Insert(.45f, spark.transform.DOMove(end, .31f).SetEase(Ease.OutCubic))
                .Insert(.50f, spark.DOFade(0, .24f));
        }
        return fall;
    }

    private static Sprite _spark;

    private static Sprite SparkSprite()
    {
        if (!_spark)
        {
            var white = Texture2D.whiteTexture;
            _spark = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
                Vector2.one * .5f, white.width, 0, SpriteMeshType.FullRect);
        }
        return _spark;
    }
}
