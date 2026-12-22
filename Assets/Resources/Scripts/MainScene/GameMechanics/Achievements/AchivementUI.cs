
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AchivementUI
{
    private AchievementTypeInfoHolder _infoAboutAchCanvas;

    private Transform _content; // Контейнер в ScrollView

    private Dictionary<string, AchievementUIItem> uiItems = new Dictionary<string, AchievementUIItem>();
    private Dictionary<string, AchievementDataHelper> _achievements; // Все доступные достижения
    private Dictionary<string, bool> _isOpen;

    private AchTypeButtonsManager _man;


    private Dictionary<AchievementType, bool> _accessTypes = new Dictionary<AchievementType, bool>() {
        {AchievementType.Warrior, false },
        {AchievementType.Archer, false },
        {AchievementType.Common, false },
    }
    ;


    public void Init(Dictionary<string, AchievementDataHelper> achievements, Transform contentGrid, Dictionary<string, bool> isOpen, AchTypeButtonsManager man)
    {
        _content = contentGrid;
        _achievements = achievements;
        _isOpen = isOpen;
        _man = man;
    }


    public void ChangeTypeAch(AchievementTypeInfoHolder newType)
    {
        _infoAboutAchCanvas = newType;
    }

    public void RefreshUI(Dictionary<string, float> progress)
    {
        // Ставим фон canvas
        //_content.parent.GetComponentInParent<Image>().sprite = _infoAboutAchCanvas.BackGround;

        foreach (var item in uiItems.Values)
        {
            GameObject.Destroy(item.gameObject);
        }
        uiItems.Clear();

        // Сортируем достижения: сначала "New", потом остальные
        List<AchievementDataHelper> sortedAchievements = _achievements.Values
            .OrderByDescending(a => progress[a.value.id] / a.value.maxProgress != 1) // true → 1, false → 0
            .ToList();


        foreach (var achievement in sortedAchievements)
        {
            if (!_isOpen[achievement.value.id]) continue;

            if (achievement.isHidden) continue;

            if (achievement.value.type.ToString() != _infoAboutAchCanvas.name) continue;
            else
            {
                _accessTypes[achievement.value.type] = true;
            }


            GameObject arche = null;
            bool _isBar = false;
            if (achievement.value.maxProgress > 1)
            {
                arche = GameObject.Instantiate(_infoAboutAchCanvas.AchivementWithBarPrefub, _content);
                _isBar = true;
            }
            else if (achievement.value.maxProgress == 1)
            {
                arche = GameObject.Instantiate(_infoAboutAchCanvas.AchivementPrefub, _content);
            }


            AchievementUIItem uiItem = arche.GetComponent<AchievementUIItem>();
            uiItem.Setup(achievement.value, progress.ContainsKey(achievement.value.id) ? progress[achievement.value.id] : 0f, _isBar);
            uiItems[achievement.value.id] = uiItem;
        }

        foreach (var uiItem in _accessTypes)
        {
            if (!uiItem.Value)
            {
                //_man.Buttons[uiItem.Key.ToString()].gameObject.SetActive(false);
            }
            else
            {
                _man.Buttons[uiItem.Key.ToString()].gameObject.SetActive(true);
            }
        }

    }
}

