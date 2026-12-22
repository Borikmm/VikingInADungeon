using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;


public abstract class PlayerModel
{
    // Урон с руки без оружия
    public int BaseHandDamage;

    // Урон в ближнем бою
    public int HandDamage;

    // Урон в дальнем бою
    public int RangeDamage;

    // Дальность атаки в дальнем бою
    public float RangeAttack;

    // Дальность атаки в ,kb;ytv бою
    public float MileeRangeAttack;


    // Радиус атаки в ближнем бою
    public int RadiusAttack;


    // Скорость
    public int Speed;



    // Дальность атаки в дальнем бою
    public int Armor;

    /// <summary>
    /// Есть ли сейчас у игрока оружие
    /// </summary>
    public bool IsHaveWeapon;


    public PlayerModel() 
    {
        SetStartInfo();
    }


    public void ResetWeapon()
    {
        HandDamage = BaseHandDamage;
        RangeDamage = 0;
        RangeAttack = 0;
        IsHaveWeapon = false;
    }

    public void ResetModel()
    {
        SetStartInfo();
    }




    public void SetWeapon(IWeapon weapon)
    {
        HandDamage = weapon.Damage;
        RangeDamage = weapon.RangeDamage;
        RangeAttack = weapon.RangeDistance;
        IsHaveWeapon = true;
    }


    protected abstract void SetStartInfo();
}

