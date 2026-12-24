using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MapCell : MonoBehaviour
{
    /// <summary>
    /// Свободна ли клетка
    /// </summary>
    public bool Hollow = true;
    public const float WidthFactor = 1.34f;

    public Color DefaultColor = new Color(0.755f, 0.755f, 0.755f, 0.5f);
    public Color ColorNow = new Color(0.755f, 0.755f, 0.755f, 0.5f);

    public int Number;

    /// <summary>
    /// Обьекты которые находтся в клетке
    /// </summary>
    public List<GameObject> ContainsObjects = new List<GameObject>();


    /// <summary>
    /// 
    /// </summary>
    public BaseEntity EntityInside = null;


    public bool IsAbyss = false;
    public bool IsRock => _rock;
    internal bool Fixture { get; set; }
    public bool IsBlocked => IsAbyss || IsRock || Fixture;
    public FloorPickup Pickup { get; internal set; }
    public bool HasCrate => Pickup && Pickup.Kind == FloorObject.Crate;
    internal AllyUnit Helper { get; set; }
    public bool HasAlly => Helper != null;
    public bool CanHeroEnter => !IsBlocked && (!HasAlly || Helper.CanSwap) && (!EntityInside || !EntityInside.IsAlife);
    internal GuardianShield DroppedShield { get; set; }
    internal bool AvoidIce { get; set; }
    internal bool IsEnemyTerrain => !AvoidIce && !HasAlly && !IsBlocked && !Pickup && !DroppedShield;
    public bool CanEnemyEnter => IsEnemyTerrain && (!EntityInside || !EntityInside.IsAlife);


    public int X;
    public int Y;


    private SpriteRenderer _renderer;
    private SpriteRenderer _stepMarker;
    private SpriteRenderer _rock;


    public void Init(Color startColor)
    {
        GetComponent<SpriteRenderer>().enabled = false;
        _renderer = new GameObject("Stone").AddComponent<SpriteRenderer>();
        _renderer.transform.SetParent(transform, false);
        const float radius = 0.53f;
        float halfWidth = radius * WidthFactor;
        float halfHeight = Mathf.Sqrt(3) * radius * 0.5f;
        SagaArt.Fit(_renderer, SagaArt.Item(0), halfWidth * 2.035f, halfHeight * 2.04f, 0);
        if (TryGetComponent<PolygonCollider2D>(out var polygon))
        {
            var half = new Vector2(halfWidth / transform.lossyScale.x, halfHeight / transform.lossyScale.y);
            polygon.points = new Vector2[]
            {
                new(-half.x, 0), new(-half.x / 2, half.y), new(half.x / 2, half.y),
                new(half.x, 0), new(half.x / 2, -half.y), new(-half.x / 2, -half.y)
            };
        }
        DefaultColor = startColor;
        ColorNow = startColor;
    }

    private void OnMouseOver()
    {
        bool leftDown = Input.GetMouseButtonDown(0);
        bool rightUp = Input.GetMouseButtonUp(1);
        if ((!leftDown && !rightUp) || Time.timeScale == 0f || IsPointerOnInterface())
        {
            return;
        }

        if (leftDown)
        {
            BootStrap.EventBus.Raise(new OnCellLeftClick(X, Y));
        }
        else
        {
            BootStrap.EventBus.Raise(new OnCellRightClick(X, Y));
        }
    }

    private static bool IsPointerOnInterface()
    {
        // OnMouseOver can run before the UI module updates the pointer for this frame.
        var events = EventSystem.current;
        if (events == null)
        {
            return false;
        }
        var pointer = new PointerEventData(events) { position = Input.mousePosition };
        var hits = new List<RaycastResult>();
        events.RaycastAll(pointer, hits);
        foreach (var hit in hits)
        {
            // CanvasBG sits behind the board at a negative sorting order.
            if (hit.module is GraphicRaycaster && hit.sortingOrder >= 0)
            {
                return true;
            }
        }
        return false;
    }

    public List<IPlayerInteraction> GiveInteractAllObjectsInside()
    {
        List<IPlayerInteraction> interactions = new List<IPlayerInteraction>();


        foreach (GameObject obj in ContainsObjects)
        {
            var inter = obj.GetComponent<IPlayerInteraction>();
            if (inter != null)
            {
                interactions.Add(inter);
            }
        }

        return interactions;
    }
    
    public void SetObjectOnCellBaforeAnim(GameObject go)
    {
        Hollow = false;

        var ent = go.GetComponent<BaseEntity>();
        if (ent != null)
        {
            EntityInside = ent;
        }
    }

    public void SetObjectInside(GameObject go)
    {
        SetObjectOnCellBaforeAnim(go);
        ContainsObjects.Add(go);
        Attach(go);
    }

    internal void Attach(GameObject go)
    {
        go.transform.position = transform.position;
        go.transform.SetParent(transform, true);
    }

    public void RemoveObjectInside(GameObject obj)
    {
        var ind = ContainsObjects.IndexOf(obj);

        if (ind != -1)
        {
            if (ContainsObjects[ind].GetComponent<BaseEntity>() != null)
            {
                EntityInside = null;
            }
        }


        ContainsObjects.Remove(obj);

        if (ContainsObjects.Count <= 0)
        {
            Hollow = !HasAlly;
        }

    }


    // Превращение клетки в пропасть
    public void MakeAbyss()
    {
        if (IsBlocked) return;

        if (_stepMarker)
        {
            _stepMarker.enabled = false;
        }
        _renderer.sprite = SagaArt.Item(1);
        _renderer.color = Color.white;
        gameObject.layer = LayerMask.NameToLayer("Abyss");
        Hollow = false;
        IsAbyss = true;
    }

    internal void MakeRock()
    {
        if (IsBlocked)
        {
            return;
        }
        _rock = new GameObject("Rock").AddComponent<SpriteRenderer>();
        _rock.transform.SetParent(transform, false);
        SagaArt.Fit(_rock, SagaArt.Landscape(3), 0.94f, 0.74f, 3);
        Hollow = false;
    }


    public void SetStartColor()
    {
        SetTint(ColorNow);
    }

    internal void SetTint(Color color, bool targetCrate = false, bool stepInDanger = false)
    {
        if (IsBlocked)
        {
            return;
        }
        bool selection = color != DefaultColor && color.g > color.r && color.g > color.b;
        bool attack = targetCrate || (EntityInside is Enemy enemy && enemy.IsAlife);
        bool showStep = (selection || stepInDanger) && !attack;
        if (showStep && !_stepMarker)
        {
            _stepMarker = CellMarker.Create(transform, false);
        }
        if (_stepMarker)
        {
            _stepMarker.enabled = showStep;
        }
        if (selection)
        {
            _renderer.color = attack ? new Color(1f, 0.35f, 0.26f) : new Color(0.71f, 1f, 0.92f);
        }
        else
        {
            _renderer.color = color == DefaultColor ? Color.white : new Color(color.r, color.g, color.b, 1);
        }
    }

    public void SetStandart()
    {
        if (!IsAbyss) return;
        IsAbyss = false;
        _renderer.sprite = SagaArt.Item(0);
        SetStartColor();
        gameObject.layer = LayerMask.NameToLayer("Cells");
        Hollow = true;
        IsAbyss = false;
    }
}
