using System;
using System.Collections.Generic;
using System.Linq;

public readonly struct AchievementGoal
{
    private const int GoalCount = 3;
    private const int PriorityWeight = 2;
    private const int ProgressWeight = 6;
    private const int MaxDistancePenalty = 3;

    internal AchievementData Task { get; }
    public string Id { get; }
    public string Title { get; }
    public string Description { get; }
    public int Current { get; }
    public int Target { get; }
    public int Priority { get; }
    private float Score { get; }

    private AchievementGoal(AchievementData data, float current, int floor)
    {
        Task = data;
        Id = data.id;
        Title = data.GoalTitle;
        Description = data.description;
        Current = (int)current;
        Target = (int)data.maxProgress;
        Priority = data.Priority;
        int distance = Math.Clamp(data.RecommendedFloor - floor, 0, MaxDistancePenalty);
        Score = PriorityWeight * Priority + ProgressWeight * current / data.maxProgress - distance;
    }

    internal static (int current, int total) Count(string id, int value, int target, int floor) => id switch
    {
        "Stage4" => (floor - 1, RunFloors.ThrowFloor - 1),
        "RewardScroll" => (floor - 1, 4),
        "Stage5" => (floor, 5),
        "Stage10" => (floor, 10),
        "Stage15" => (floor, 15),
        "Stage20" => (floor, 20),
        _ => (value, target)
    };

    internal static string QuestTitle(string id, string title) => id switch
    {
        "Stage4" => DataBook.Format("QuestPanel.16", $"Дойти до этажа {RunFloors.ThrowFloor}"),
        "BreakCrate" => DataBook.Text("QuestPanel.17", "Разбей ящик"),
        "GuardianBlock" => DataBook.Text("QuestPanel.18", "Отбей 4 удара"),
        "ThrowerReturn" => DataBook.Text("QuestPanel.19", "Верни топор через «Ждать» 5 раз"),
        "ThrowerHit" => DataBook.Text("QuestPanel.20", "Попади 10 раз издали"),
        "ScoutShot" => DataBook.Text("QuestPanel.21", "8 выстрелов после шага"),
        "SniperAim" => DataBook.Text("QuestPanel.22", "6 выстрелов с прицелом"),
        "GuardianShield" => DataBook.Text("QuestPanel.23", "Подбери щит 2 раза"),
        _ => title
    };

    internal static IReadOnlyList<AchievementGoal> Recommend(IEnumerable<AchievementData> achievements,
        IReadOnlyDictionary<string, float> progress, IReadOnlyDictionary<string, bool> access,
        bool isArcher, HeroPath path, int floor)
    {
        // The boss arena has its own objective and no ordinary enemies or objects.
        if (floor < 1 || Campaign.IsBoss(floor))
        {
            return Array.Empty<AchievementGoal>();
        }

        bool Completed(string id) => progress.TryGetValue(id, out float value) && value >= 1;
        bool CanPursue(AchievementData goal) => goal.id switch
        {
            // Introduce throwing before the path reminder.
            "FieldBarrel" or "FieldIce" or "FieldChandelier" =>
                floor == goal.RecommendedFloor - 1,
            "Stage4" => !isArcher && floor < RunFloors.ThrowFloor,
            "RewardScroll" => floor <= 4 && (isArcher || Completed("Stage4")),
            "ArcherKnife" => isArcher,
            "Kill10Range" => isArcher || Completed("Stage4"),
            "Kill50Range" => isArcher && progress["Kill10Range"] >= DataBook.Int("ach.Kill10Range.target", 10),
            "Kill25Archers" => floor >= 5,
            "Kill50" => progress["Kill20"] >= DataBook.Int("ach.Kill20.target", 20),
            "Kill100" => progress["Kill50"] >= DataBook.Int("ach.Kill50.target", 50),
            "BreakCrate" or "FirstLoot" or "Break10Crates" or "Power5" or "Shield5" => floor >= 2,
            _ => true
        };

        return achievements.Where(data => data.Available && (data.type == AchievementType.Common ||
                data.type == (isArcher ? AchievementType.Archer : AchievementType.Warrior)) && data.Path == path && data.Priority > 0 && !data.hiddenArchivement &&
                !string.IsNullOrEmpty(data.GoalTitle) && access.TryGetValue(data.id, out bool unlocked) &&
                unlocked && progress[data.id] < data.maxProgress && CanPursue(data))
            .Select(data => new AchievementGoal(data, progress[data.id], floor))
            .OrderByDescending(goal => goal.Score)
            .ThenByDescending(goal => goal.Priority)
            .ThenBy(goal => goal.Id, StringComparer.Ordinal)
            .Take(GoalCount)
            .ToArray();
    }
}
