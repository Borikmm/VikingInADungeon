
using UnityEngine;

[CreateAssetMenu(fileName = "BaseEntityAsset", menuName = "MyAssets/BaseEntityAsset")]
public class BaseEntityAsset : ScriptableObject
{
    [SerializeField] private string _name;
    [SerializeField] private Sprite _sprite;
    [SerializeField] private GameObject _prefubWithScript;



    public Sprite Sprite => _sprite;
    public string Name => _name;
    public GameObject PrefubWithScript => _prefubWithScript;

}

