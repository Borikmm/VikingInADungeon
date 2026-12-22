using System;
using System.Collections.Generic;
using System.Linq;

public readonly struct AchievementGoal
{
    private const int GoalCount = 3;
    private const int PriorityWeight = 2;
    private const int ProgressWeight = 6;
    private const int MaxDistancePenalty = 3;

    public string Id { get; }
    public string Title { get; }
    public string Description { get; }
    public int Current { get; }
    public int Target { get; }
    public int Priority { get; }
    private float Score { get; }

    private AchievementGoal(AchievementData data, float current, int floor)
    {
        Id = data.id;
        Title = data.GoalTitle;
        Description = data.description;
        Current = (int)current;
        Target = (int)data.maxProgress;
        Priority = data.Priority;
        int distance = Math.Clamp(data.RecommendedFloor - floor, 0, MaxDistancePenalty);
        Score = PriorityWeight * Priority + ProgressWeight * current / data.maxProgress - distance;
    }

    internal static IReadOnlyList<AchievementGoal> Recommend(IEnumerable<AchievementData> achievements,
        IReadOnlyDictionary<string, float> progress, IReadOnlyDictionary<string, bool> access,
        bool isArcher, HeroPath path, int floor)
    {
        // The boss arena has its own objective and no ordinary enemies or objects.
        if (floor < 1 || floor >= 20)
        {
            return Array.Empty<AchievementGoal>();
        }

        bool Completed(string id) => progress.TryGetValue(id, out float value) && value >= 1;
        bool CanPursue(string id) => id switch
        {
            // Both discoveries have the same staircase. Keep only one reminder for that action.
            "Stage4" => !isArcher && floor <= 3,
            "RewardScroll" => floor <= 3 && (isArcher || Completed("Stage4")),
            "ArcherKnife" => isArcher,
            "DoubleStrike" => !isArcher && path == HeroPath.Berserker,
            "Kill10Range" => isArcher || Completed("Stage4"),
            "Kill50Range" => (isArcher || Completed("Stage4")) && progress["Kill10Range"] >= 10,
            "Kill25Archers" => floor >= 5,
            "Kill50" => progress["Kill20"] >= 20,
            "Kill100" => progress["Kill50"] >= 50,
            "BreakCrate" or "FirstLoot" or "Break10Crates" or "Power5" or "Shield5" => floor >= 2,
            _ => true
        };

        return achievements.Where(data => data.Priority > 0 && !data.hiddenArchivement &&
                !string.IsNullOrEmpty(data.GoalTitle) && access.TryGetValue(data.id, out bool unlocked) &&
                unlocked && progress[data.id] < data.maxProgress && CanPursue(data.id))
            .Select(data => new AchievementGoal(data, progress[data.id], floor))
            .OrderByDescending(goal => goal.Score)
            .ThenByDescending(goal => goal.Priority)
            .ThenBy(goal => goal.Id, StringComparer.Ordinal)
            .Take(GoalCount)
            .ToArray();
    }
}
