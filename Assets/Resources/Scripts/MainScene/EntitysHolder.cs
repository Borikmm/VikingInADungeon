

using System.Collections.Generic;
using UnityEngine;

public class EntitysHolder : MonoBehaviour
{
    [SerializeField] private List<BaseEntityAsset> _baseEntitiesList;
    public static Dictionary<string, BaseEntityAsset> BaseEntities = new();


    private void Start()
    {
        if (BaseEntities.Count > 0) return;
        foreach (var entity in _baseEntitiesList)
        {
            BaseEntities.Add(entity.name, entity);

        }
    }
}

