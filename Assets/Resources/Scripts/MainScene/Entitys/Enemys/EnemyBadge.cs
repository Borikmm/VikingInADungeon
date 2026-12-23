using TMPro;
using UnityEngine;

internal sealed class EnemyBadge
{
    private readonly Transform _root;
    private readonly TextMeshPro _health;
    private readonly Transform _shield;
    private float _rise;

    public EnemyBadge(Enemy enemy, SpriteRenderer actor)
    {
        _root = new GameObject("Enemy badge").transform;
        _root.SetParent(enemy.transform, false);
        if (enemy is TankSkeleton)
        {
            actor.color = new Color32(148, 208, 255, 255);
            _shield = Place("Tower shield", EnemyArt.Shield, 0.245f, 0.065f, 0.54f, 0.6f, 41);
        }
        // The figure and its equipment retain the same scale and origin on every step.
        const float height = 1.02f;
        var sprite = actor.sprite;
        float width = _shield ? 1.03f : Mathf.Min(1.03f, height * sprite.rect.width / sprite.rect.height);
        SagaArt.Fit(actor, sprite, width, height, 40);
        actor.transform.localPosition = new Vector3(enemy is Archer ? -0.015f : 0f, 0.115f);
        PlaceAboveNeighbour(enemy);

        // Draw above adjacent actors' tall hats, below projectiles and transient pickup notices.
        Place("Rank " + enemy.Rank, EnemyArt.Plate(enemy.Rank), 0, -0.28f, 1, 0.296875f, 66);
        Place("Heart", SagaArt.Item(8), -0.373f, -0.28f, 0.193f, 0.17f, 67);
        _health = Number("Health", -0.203f, enemy.XP);
        Number("Damage", 0.368f, enemy.Damage);
    }

    public void PlaceAboveNeighbour(Enemy enemy)
    {
        // The row pitch is 0.918. Only the stat plate yields to the helmet in the row below.
        var cell = enemy.ThisMapSell;
        var lowerCell = cell.Y > 0 ? enemy.Map.GetCellWithXY(cell.X, cell.Y - 1) : null;
        var below = lowerCell ? lowerCell.EntityInside : null;
        // A step reserves its destination before the sprite gets there, sometimes directly below itself.
        bool occupied = below && below.IsAlife && below.ThisMapSell == lowerCell;
        float rise = !occupied ? 0f : below is Player ? 0.31f : 0.16f;
        if (_rise == rise)
        {
            return;
        }
        _rise = rise;
        _root.localPosition = Vector3.up * rise;
        if (_shield)
        {
            _shield.localPosition = new Vector3(0.245f, 0.065f - rise);
        }
    }

    public void SetHealth(int value)
    {
        _health.text = value.ToString();
    }

    public void Hide()
    {
        _root.gameObject.SetActive(false);
    }

    private Transform Place(string name, Sprite sprite, float x, float y, float width, float height, int order)
    {
        var view = new GameObject(name).AddComponent<SpriteRenderer>();
        view.transform.SetParent(_root, false);
        SagaArt.Fit(view, sprite, width, height, order);
        view.transform.localPosition = new Vector3(x, y);
        return view.transform;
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
