using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewAchievement", menuName = "Game/Achievement")]
public class AchievementData : ScriptableObject
{
    [SerializeField] public string id; // Уникальный идентификатор
    [SerializeField] public AchievementType type; // тип достижения
    [SerializeField] public List<AchivementReward> rewards;
    [SerializeField] public UnlockPage[] unlockPages;
    [SerializeField] public string description; // Описание
    [SerializeField] private string _goalTitle;
    [SerializeField] private HeroPath _path;
    [SerializeField] private string _notice;
    [SerializeField, Range(0, 5)] private int _priority;
    [SerializeField, Min(1)] private int _recommendedFloor = 1;
    public string GoalTitle => _goalTitle;
    public HeroPath Path => _path;
    public string Notice => _notice;
    public int Priority => _priority;
    public int RecommendedFloor => _recommendedFloor;
    [SerializeField] public Sprite icon; // Иконка достижения
    [SerializeField] public float maxProgress = 1f; // Максимальное значение прогресса
    [SerializeField] public List<AchievementData> nextArchivements; // какие следующие награды
    [SerializeField] public bool startArchivement; // будет ли эта награда в самом начале
    [SerializeField] public bool hiddenArchivement; // будет ли эта награда скрытная

    internal void ApplyBook()
    {
        string key = "ach." + id + ".";
        description = DataBook.Text(key + "description", description);
        _goalTitle = DataBook.Text(key + "goal", _goalTitle);
        _notice = DataBook.Text(key + "notice", _notice);
        _priority = DataBook.Int(key + "priority", _priority);
        _recommendedFloor = DataBook.Int(key + "floor", _recommendedFloor);
        maxProgress = DataBook.Int(key + "target", (int)maxProgress);
        if (unlockPages == null)
        {
            return;
        }
        for (int i = 0; i < unlockPages.Length; i++)
        {
            var page = unlockPages[i];
            string prefix = key + i + ".";
            page.title = DataBook.Text(prefix + "title", page.title);
            page.tip = DataBook.Text(prefix + "tip", page.tip);
            page.bonus = DataBook.Text(prefix + "bonus", page.bonus);
        }
    }
}
