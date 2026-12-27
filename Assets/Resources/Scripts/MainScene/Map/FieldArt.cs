using DG.Tweening;
using UnityEngine;

internal static class FieldArt
{
    internal static Sprite Barrel => Icon(0);
    internal static Sprite Ice => Icon(1);
    internal static Sprite Horn => Icon(2);
    internal static Sprite Chandelier => Icon(3);
    internal static Sprite Chain => Icon(4);
    internal static Sprite Fire => Icon(5);
    internal static Sprite Push => Feats.Icon(Feat.Push);
    internal static Sprite Forge => HubArt.Stall(0);

    private static Sprite Icon(int index) => SagaArt.Slice("FieldRelics", index,
        new Rect(index % 4 * 256, index < 4 ? 256 : 0, 256, 256), 1024, 512);

    internal static SpriteRenderer Place(MapCell cell, Sprite icon, float size, int order = 3)
    {
        var item = new GameObject(icon.name).AddComponent<SpriteRenderer>();
        item.transform.SetParent(cell.transform, false);
        SagaArt.Fit(item, icon, size, size * icon.rect.height / icon.rect.width, order);
        return item;
    }

    internal static GameObject Flame(Transform parent)
    {
        var fire = new GameObject("Linked fire").AddComponent<SpriteRenderer>();
        fire.transform.SetParent(parent, false);
        SagaArt.Fit(fire, Fire, .44f, .49f, 9);
        fire.transform.position += new Vector3(.28f, .2f);
        fire.transform.DOScaleY(fire.transform.localScale.y * 1.18f, .25f)
            .SetLoops(-1, LoopType.Yoyo).SetLink(fire.gameObject);
        fire.transform.DOLocalRotate(new Vector3(0, 0, -13), .38f)
            .SetLoops(-1, LoopType.Yoyo).SetLink(fire.gameObject);
        return fire.gameObject;
    }
}
