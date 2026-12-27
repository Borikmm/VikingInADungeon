using TMPro;
using UnityEngine;

internal sealed class EnemyBadge
{
    private readonly Transform _root;
    private readonly TextMeshPro _health;
    private float _rise;

    public EnemyBadge(Enemy enemy, SpriteRenderer actor)
    {
        _root = new GameObject("Enemy badge").transform;
        _root.SetParent(enemy.transform, false);
        // The figure and its equipment retain the same scale and origin on every step.
        const float height = 1.02f;
        var sprite = actor.sprite;
        float width = Mathf.Min(1.03f, height * sprite.rect.width / sprite.rect.height);
        SagaArt.Fit(actor, sprite, width, height, 40);
        actor.transform.localPosition = new Vector3(enemy is Archer ? -0.015f : 0f, 0.115f);
        PlaceAboveNeighbour(enemy);

        // Draw above adjacent actors' tall hats, below projectiles and transient pickup notices.
        bool wide = enemy.FullHealth >= 100 || enemy.Damage >= 100;
        var plate = EnemyArt.Plate(enemy.Rank, wide);
        Place("Rank " + enemy.Rank, plate, 0, -0.28f, plate.rect.width / 256, plate.rect.height / 256, 66);
        Place("Heart", SagaArt.Item(8), wide ? -0.486f : -0.373f, -0.28f,
            wide ? 0.137f : 0.193f, wide ? 0.12f : 0.17f, 67);
        _health = Number("Health", wide ? -0.267f : -0.203f, enemy.XP);
        Number("Damage", wide ? 0.397f : 0.368f, enemy.Damage);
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
    }

    public void SetHealth(int value)
    {
        SetNumber(_health, value);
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
        label.font = SagaHud.Font;
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.alignment = TextAlignmentOptions.Midline;
        label.sortingOrder = 68;
        label.color = new Color32(255, 247, 215, 255);
        SetNumber(label, value);
        return label;
    }

    private static void SetNumber(TextMeshPro label, int value)
    {
        label.text = ForgeHud.Compact(value);
        label.fontSize = label.text.Length switch
        {
            1 => 3.2f,
            2 => 2.45f,
            _ => 6.6f / label.text.Length
        };
        label.rectTransform.sizeDelta = new Vector2(value >= 100 ? .31f : value >= 10 ? .28f : .18f, .25f);
    }
}
