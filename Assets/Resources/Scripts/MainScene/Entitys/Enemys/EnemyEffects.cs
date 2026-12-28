using DG.Tweening;
using UnityEngine;

internal static class EnemyEffects
{
    internal static Transform Stars(Transform enemy)
    {
        var root = new GameObject("Stunned").transform;
        root.SetParent(enemy, false);
        root.localPosition = Vector3.up * .50f;
        for (int i = 0; i < 3; i++)
        {
            var star = Mark(root, "Star", HubArt.Star, .18f);
            float offset = i * (2 * Mathf.PI / 3);
            DOVirtual.Float(0, 2 * Mathf.PI, .92f, angle =>
            {
                float phase = angle + offset;
                star.localPosition = new Vector3(.31f * Mathf.Cos(phase), .076f * Mathf.Sin(phase));
                star.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
            }).SetEase(Ease.Linear).SetLoops(-1).SetLink(root.gameObject);
        }
        return root;
    }

    internal static Transform Disarm(Transform enemy)
    {
        var root = new GameObject("Disarmed").transform;
        root.SetParent(enemy, false);
        root.localPosition = new Vector3(-.39f, .20f);
        Mark(root, "Horn", FieldArt.Horn, .35f);
        var slash = Mark(root, "Slash", SagaArt.Trim(0), .42f, .055f, 76);
        slash.GetComponent<SpriteRenderer>().color = new Color32(255, 54, 41, 255);
        slash.localRotation = Quaternion.Euler(0, 0, 46);
        root.DOLocalMoveY(.31f, .36f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetLink(root.gameObject);
        return root;
    }

    private static Transform Mark(Transform parent, string name, Sprite icon, float width, float height = 0, int layer = 75)
    {
        var image = new GameObject(name).AddComponent<SpriteRenderer>();
        image.transform.SetParent(parent, false);
        SagaArt.Fit(image, icon, width, height > 0 ? height : width, layer);
        return image.transform;
    }
}
