using System;
using UnityEngine;
using UnityEngine.UI;


public class BerserkDefenseSkill : Skill
{
    private PlayerViking _player;



    private int _upgrade = 1;
    private bool _isObratka = false;


    public void OnMouseUpMy()
    {
        if (CanUse)
        {
            RunSkill();
        }
    }

    public void InitPlayer(PlayerViking player)
    {
        _player = player;
    }


    protected override void SkillAction()
    {
        //
    }

    protected override void RunSkill()
    {

        if (_isObratka)
        {
            _player.SetObratkaMode(true);
        }

        _player.SetArmorToHP(_upgrade);
        base.RunSkill();
    }

    protected override void StopSkill()
    {
        if (_isObratka)
        {
            _player.SetObratkaMode(false);
        }


        _player.SetArmorToHP(0);

        base.StopSkill();
    }

    

    protected override void InitSkill()
    {
        _reload_time = 8;
        Duration = 2;
        TypeSkill = SkillsMap.VikingDefense;
    }

    public void UpgradeToInvisible()
    {
        _upgrade = 100;
    }

    public void UpgradeToObratka()
    {
        _isObratka = true;
    }
}

