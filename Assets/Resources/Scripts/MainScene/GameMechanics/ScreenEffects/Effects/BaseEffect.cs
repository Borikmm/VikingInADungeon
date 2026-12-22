using UnityEngine;

[CreateAssetMenu(fileName = "BaseEffect", menuName = "MyAssets/Effects")]
public class BaseEffect : ScriptableObject
{
    [SerializeField] private Sprite _sprite;
    [SerializeField] private string _name;
    [SerializeField] private Color _color;

    public Color Color => _color;
    public Sprite Sprite => _sprite;
    public string Name => _name;
}

