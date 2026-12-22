using UnityEngine;



public enum Rarity
{
    Common, // 100
    Unusual, // 80
    Rare, // 50
    Epic, // 20
    Legendary // 5
}

public abstract class BaseReward : ScriptableObject
{
    [SerializeField] protected string _name;
    [SerializeField] protected string _description;
    [SerializeField] protected Sprite _sprite;
    [SerializeField] protected Color _cardColor;
    [SerializeField] protected Rarity _rarity;
    [SerializeField] protected int _waitingTime;


    public Color CardColor => _cardColor;
    public string Name => _name;
    public string Description => _description;
    public Sprite Sprite => _sprite;
    public Rarity Rarity => _rarity;
    public int WaitingTime => _waitingTime;



    public abstract void Action();
}

