using System;
using System.Collections.Generic;
using UnityEngine;

public class ObjectsPool
{
    public Dictionary<Type, Queue<GameObject>> EntityObjectPool;

    public void Init()
    {
        EntityObjectPool = new Dictionary<Type, Queue<GameObject>>();
    }

    public void Clear()
    {
        EntityObjectPool.Clear();
    }


    public void SetObject(GameObject obj)
    {
        var type = obj.GetComponent<MonoBehaviour>().GetType();


        if (type.IsSubclassOf(typeof(Player)))
        {
            type = typeof(Player);
        }


        if (!EntityObjectPool.ContainsKey(type))
        {
            EntityObjectPool[type] = new Queue<GameObject>();
        }

        EntityObjectPool[type].Enqueue(obj);
        obj.transform.SetParent(null);
        obj.SetActive(false);
    }


    public GameObject GetObject<T>() where T : MonoBehaviour
    {
        var type = typeof(T);


        if (EntityObjectPool.ContainsKey(type))
        {
            var obj = EntityObjectPool[type].Dequeue();

            if (EntityObjectPool[type].Count == 0)
            {
                EntityObjectPool.Remove(type);
            }
            obj.SetActive(true);
            return obj;

        }
        else
        {
            return null;
        }
    }


}

