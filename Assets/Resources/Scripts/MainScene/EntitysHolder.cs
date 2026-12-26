

using System.Collections.Generic;
using UnityEngine;

public class EntitysHolder : MonoBehaviour
{
    [SerializeField] private List<BaseEntityAsset> _baseEntitiesList;
    public static Dictionary<string, BaseEntityAsset> BaseEntities = new();


    // A resumed cleared floor needs the stair prefab in MSManager.Start.
    private void Awake()
    {
        if (BaseEntities.Count > 0) return;
        foreach (var entity in _baseEntitiesList)
        {
            BaseEntities.Add(entity.name, entity);

        }
    }
}
