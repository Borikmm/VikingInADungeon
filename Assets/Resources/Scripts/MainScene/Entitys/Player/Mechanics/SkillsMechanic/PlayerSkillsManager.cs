using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;



public enum SkillsMap
{
    VikingDefense
}

public class PlayerSkillsManager : MonoBehaviour
{
    [SerializeField] Image _BG;
    private Dictionary<SkillsMap, Skill> _skills = new Dictionary<SkillsMap, Skill>();


    private Player _player;

    public void Init(Player player)
    {
        var obj = transform.GetChild(0);

        for (int i = 0; i < obj.childCount; i++)
        {
            var skill = obj.GetChild(i);
            AddNewSkill(skill.GetComponent<Skill>());
        }


        _player = player;
    }

    public T GetSkill<T>(SkillsMap skill) where T : Skill
    {
        return (T)_skills[skill];
    }

    public void AddNewSkill(Skill skill)
    {
        _skills[skill.TypeSkill] = skill;
    }

    public void OnnSkill(SkillsMap skill)
    {
        if (!_BG.enabled)
        {
            _BG.enabled = true;
        }


        var skillScript = _skills[skill];
        skillScript.gameObject.SetActive(true);
        skillScript.Init();
        if (skill == SkillsMap.VikingDefense)
            ((BerserkDefenseSkill)skillScript).InitPlayer((PlayerViking)_player);
    }

    public void OffSkill(SkillsMap skill)
    {
        if (_skills.ContainsKey(skill))
        {
            var skillScript = _skills[skill];
            skillScript.gameObject.SetActive(false);
            skillScript.OffSkill();
        }
    }

    internal void UpSkill(SkillsMap vikingDefense, string key)
    {
        var skill = _skills[vikingDefense];
        switch (vikingDefense)
        {
            case SkillsMap.VikingDefense:
                var def = (BerserkDefenseSkill)skill;

                if (key == "2")
                {
                    def.UpgradeToInvisible();
                }
                else if (key == "1")
                {
                    def.UpgradeToObratka();
                }

                break;
        }
    }
}
