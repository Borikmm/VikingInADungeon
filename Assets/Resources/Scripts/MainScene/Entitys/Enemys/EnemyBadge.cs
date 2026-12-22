using TMPro;
using UnityEngine;

internal sealed class EnemyBadge
{
    private readonly Transform _root;
    private readonly TextMeshPro _health;

    public EnemyBadge(Enemy enemy, SpriteRenderer actor)
    {
        // The row pitch is 0.918. Keep the face and both numbers within their own row.
        bool tank = enemy is TankSkeleton;
        var sprite = actor.sprite;
        float width = tank ? 0.8f : 0.74f * sprite.rect.width / sprite.rect.height;
        SagaArt.Fit(actor, sprite, width, 0.74f, 40);
        actor.transform.localPosition = new Vector3(enemy is Archer ? -0.05f : 0, 0.084f);

        _root = new GameObject("Enemy badge").transform;
        _root.SetParent(enemy.transform, false);
        if (tank)
        {
            actor.color = new Color32(148, 208, 255, 255);
            Place("Tower shield", EnemyArt.Shield, 0.22f, 0.05f, 0.45f, 0.5f, 41);
        }

        // Draw above adjacent actors' tall hats, below projectiles and transient pickup notices.
        Place("Rank " + enemy.Rank, EnemyArt.Plate(enemy.Rank), 0, -0.28f, 1, 0.296875f, 66);
        Place("Heart", SagaArt.Item(8), -0.373f, -0.28f, 0.193f, 0.17f, 67);
        _health = Number("Health", -0.203f, enemy.XP);
        Number("Damage", 0.368f, enemy.Damage);
    }

    public void SetHealth(int value)
    {
        _health.text = value.ToString();
    }

    public void Hide()
    {
        _root.gameObject.SetActive(false);
    }

    private void Place(string name, Sprite sprite, float x, float y, float width, float height, int order)
    {
        var view = new GameObject(name).AddComponent<SpriteRenderer>();
        view.transform.SetParent(_root, false);
        SagaArt.Fit(view, sprite, width, height, order);
        view.transform.localPosition = new Vector3(x, y);
    }

    private TextMeshPro Number(string name, float x, int value)
    {
        var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshPro>();
        label.transform.SetParent(_root, false);
        label.transform.localPosition = new Vector3(x, -0.28f);
        label.rectTransform.sizeDelta = new Vector2(0.18f, 0.25f);
        label.font = SagaHud.Font;
        label.fontSize = 3.2f;
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.alignment = TextAlignmentOptions.Midline;
        label.sortingOrder = 68;
        label.color = new Color32(255, 247, 215, 255);
        label.text = value.ToString();
        return label;
    }
}
