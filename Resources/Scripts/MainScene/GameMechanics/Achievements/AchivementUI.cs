
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AchivementUI
{
    private GameObject _achievementPrefab;
    private GameObject _achievementBarPrefab;
    private Transform _content; // Контейнер в ScrollView
    private Dictionary<string, AchievementUIItem> uiItems = new Dictionary<string, AchievementUIItem>();
    private Dictionary<string, AchievementDataHelper> _achievements; // Все доступные достижения
    private Dictionary<string, bool> _isOpen;

    public void Init(Dictionary<string, AchievementDataHelper> achievements, Transform contentGrid, GameObject prefub, GameObject prefub2, Dictionary<string, bool> isOpen)
    {
        _content = contentGrid;
        _achievementPrefab = prefub;
        _achievements = achievements;
        _achievementBarPrefab = prefub2;
        _isOpen = isOpen;
    }

    public void RefreshUI(Dictionary<string, float> progress)
    {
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


            GameObject arche = null;
            bool _isBar = false;
            if (achievement.value.maxProgress > 1)
            {
                arche = GameObject.Instantiate(_achievementBarPrefab, _content);
                _isBar = true;
            }
            else if (achievement.value.maxProgress == 1)
            {
                arche = GameObject.Instantiate(_achievementPrefab, _content);
            }
            AchievementUIItem uiItem = arche.GetComponent<AchievementUIItem>();
            uiItem.Setup(achievement.value, progress.ContainsKey(achievement.value.id) ? progress[achievement.value.id] : 0f, _isBar);
            uiItems[achievement.value.id] = uiItem;
        }
    }
}

