using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class MapCell : MonoBehaviour
{
    /// <summary>
    /// Свободна ли клетка
    /// </summary>
    public bool Hollow = true;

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


    public int X;
    public int Y;

    /// <summary>
    /// Нужно для ограничения вызывания Кликов
    /// </summary>
    private bool Stop = true;


    private Color _startColor;



    public void Init(Color startColor)
    {
        _startColor = startColor;
    }


    private void OnMouseOver()
    {
        if (Input.GetMouseButtonDown(0) && Stop)
        {
            BootStrap.EventBus.Raise(new OnCellLeftClick(X, Y));
            Stop = false;
        }
        if (Input.GetMouseButtonUp(0) && !Stop)
        {
            Stop = true;
        }

        if (Input.GetMouseButtonUp(1))
        {
            BootStrap.EventBus.Raise(new OnCellRightClick(X, Y));
        }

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
        Hollow = false;

        var ent = go.GetComponent<BaseEntity>();
        if (ent != null)
        {
            EntityInside = ent;
        }
        ContainsObjects.Add(go);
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
            Hollow = true;
        }

    }


    // Превращение клетки в пропасть
    public void MakeAbyss()
    {
        if (IsAbyss) return;

        Material skyboxMaterial = GetComponent<SpriteRenderer>().material;
        // Устанавливаем новый цвет
        if (skyboxMaterial.HasProperty("_Tint")) // Например, если есть _Tint
        {
            skyboxMaterial.SetColor("_Tint", Color.black);
        }
        gameObject.layer = LayerMask.NameToLayer("Abyss");  // Перемещаем в слой пропасти
        Hollow = false;
        IsAbyss = true;
    }


    public void SetStartColor()
    {
        Material skyboxMaterial = GetComponent<SpriteRenderer>().material;
        // Устанавливаем новый цвет
        if (skyboxMaterial.HasProperty("_Tint")) // Например, если есть _Tint
        {
            skyboxMaterial.SetColor("_Tint", _startColor);
        }
    }

    public void SetStandart()
    {
        if (!IsAbyss) return;
        SetStartColor();
        gameObject.layer = LayerMask.NameToLayer("Cells");
        Hollow = true;
        IsAbyss = false;
    }
}

