
using UnityEngine;


public class Bow : MonoBehaviour, IWeapon
{
    private int _damage;
    private int _rangeDamage;
    private float _rangeDistance;
    public int Damage { get => _damage; set => _damage = value; }
    public int RangeDamage { get => _rangeDamage; set => _rangeDamage = value; }
    public float RangeDistance { get => _rangeDistance; set => _rangeDistance = value; }
}

