using System.Collections.Generic;
using UnityEngine;

internal enum QuestDifficulty
{
    Easy = 1,
    Medium,
    Hard
}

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
    [SerializeField, Range(0, 5)] private int _priority;
    [SerializeField, Min(1)] private int _recommendedFloor = 1;
    public string GoalTitle => _goalTitle;
    public HeroPath Path => _path;
    public int Priority => _priority;
    public int RecommendedFloor => _recommendedFloor;
    [SerializeField] public Sprite icon; // Иконка достижения
    [SerializeField] public float maxProgress = 1f; // Максимальное значение прогресса
    [SerializeField] public List<AchievementData> nextArchivements; // какие следующие награды
    [SerializeField] public bool startArchivement; // будет ли эта награда в самом начале
    [SerializeField] public bool hiddenArchivement; // будет ли эта награда скрытная

    internal QuestDifficulty Difficulty { get; private set; }
    internal int GoldReward { get; private set; }
    internal bool Available => HeroRoster.Archer || (type != AchievementType.Archer && id != "ArcherPlayerClass");
    internal bool OpensQuest => nextArchivements != null &&
        nextArchivements.Exists(next => next && next.Available && !next.startArchivement && !next.hiddenArchivement);

    private int QuestGold()
    {
        // Hidden legacy entries and every real unlock have no coin payout.
        if (!Available || hiddenArchivement || id is "Finall" or "HubGold" || rewards?.Count > 0 ||
            unlockPages?.Length > 0 || OpensQuest)
        {
            return 0;
        }

        return Difficulty switch
        {
            QuestDifficulty.Hard => DataBook.Int("gold.quest.hard", 100),
            QuestDifficulty.Medium => DataBook.Int("gold.quest.medium", 50),
            _ => DataBook.Int("gold.quest.easy", 10)
        };
    }

    internal void ApplyBook()
    {
        string key = "ach." + id + ".";
        Difficulty = (QuestDifficulty)DataBook.Int(key + "difficulty", (int)QuestDifficulty.Easy);
        GoldReward = QuestGold();
        description = DataBook.Text(key + "description", description);
        _goalTitle = DataBook.Text(key + "goal", _goalTitle);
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
