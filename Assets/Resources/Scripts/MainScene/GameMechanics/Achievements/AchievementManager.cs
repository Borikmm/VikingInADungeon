using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
public class AchievementsManager : MonoBehaviour
{
    public static AchievementsManager Instance { get; private set; }
    public event System.Action ProgressChanged;
    private AchTypeButtonsManager _achTypeManager;
    private List<AchievementData> achievements;
    [SerializeField] private Notification _notification; // Все доступные достижения
    private Dictionary<string, AchievementDataHelper> achievementsDict; // Все доступные достижения
    [SerializeField] private Transform _achievementsViewContentGrid; // Все доступные достижения
    [SerializeField] private AchTypeButtonsManager _achTypeButtonsManager;
    /// <summary>
    /// Прогресс достижений, загружается из файла
    /// </summary>
    private Dictionary<string, float> progress = new Dictionary<string, float>();

    /// <summary>
    /// доступны ли достижения игроку. Тоесть, открыты они у него или нет
    /// </summary>
    private Dictionary<string, bool> isOpen = new Dictionary<string, bool>();

    /// <summary>
    /// награда и доступны ли они вообще
    /// </summary>
    private Dictionary<string, bool> rewards = new Dictionary<string, bool>();




    private string savePath;
    private string savePathOpen;
    private string savePathRewards;
    private AchivementUI _UIManager;

    private bool _initialized;

    private void Awake()
    {
        if (Instance == null)
        {
            LoadAchievements();
            Instance = this;
            BootStrap.Achivements = gameObject;
            achievementsDict = new Dictionary<string, AchievementDataHelper>();
            BindProfile();
            _UIManager = new AchivementUI();
            _UIManager.Init(achievementsDict, _achievementsViewContentGrid, isOpen, _achTypeButtonsManager);


            _achTypeButtonsManager.Init(this);
            _initialized = true;


        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void ShowTypeAch(AchievementTypeInfoHolder type)
    {
        _UIManager.ChangeTypeAch(type);
        UpdateUI();
    }

    public void EnablePanel(bool value)
    {
        _achievementsViewContentGrid.parent.parent.parent.gameObject.SetActive(value);
    }


    private void LoadAchievements()
    {
        achievements = new();

        // Загружаем все объекты AchivementReward из папки "Resources/Achievements"
        AchievementData[] loadedAchievements = Resources.LoadAll<AchievementData>("Assets/Achivements");

        foreach (AchievementData achievement in loadedAchievements)
        {
            if (achievement != null)
            {
                var configured = Instantiate(achievement);
                configured.ApplyBook();
                achievements.Add(configured);
            }
        }
    }

    /// <summary>
    /// Эту функцию надо вызвать один раз, или можно написать штуку которая будет всегда проверять открытые достижения и открывать 
    /// соответствующие награды
    /// </summary>
    private void LoadRewards()
    {
        rewards = new Dictionary<string, bool>();

        // Загружаем все объекты AchivementReward из папки "Resources/Achievements"
        AchivementReward[] loadedRewards = Resources.LoadAll<AchivementReward>("Assets/Achivements/Rewards");

        foreach (AchivementReward reward in loadedRewards)
        {
            rewards.Add(reward.id, false);
        }
    }


    public void ResetProgress()
    {
        ClearNotifications();
        // Инициализируем достижения нулями
        foreach (var achievement in achievements)
        {
            progress[achievement.id] = 0f;
            isOpen[achievement.id] = achievement.startArchivement;

        }
        LoadRewards();

        SaveProgress();

        RefreshVisibility();
        UpdateUI();
        BootStrap.GameInfoManager.ResetTutorial();
        ProgressChanged?.Invoke();
    }

    internal void BindProfile()
    {
        string directory = GameInfoManager.SaveDirectory;
        Directory.CreateDirectory(directory);
        savePath = Path.Combine(directory, "achievements.json");
        savePathOpen = Path.Combine(directory, "achievementsOpen.json");
        savePathRewards = Path.Combine(directory, "rewards.json");
        LoadRewards();
        LoadProgress();
        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        achievementsDict.Clear();
        foreach (var item in achievements)
        {
            bool hiddenOrNot = progress[item.id] / item.maxProgress == 1 ? false : item.hiddenArchivement;
            achievementsDict.Add(item.id, new AchievementDataHelper(item, hiddenOrNot));
        }
    }

    internal IReadOnlyList<AchievementData> Catalog => achievements;

    internal void CompleteForTest(System.Predicate<string> match)
    {
        if (!DeveloperMode.Enabled)
        {
            return;
        }
        foreach (var item in achievements)
        {
            if (match(item.id))
            {
                progress[item.id] = item.maxProgress;
                Grant(item);
                achievementsDict[item.id].isHidden = false;
            }
        }
        SaveProgress();
        ProgressChanged?.Invoke();
    }

    public IReadOnlyList<AchievementGoal> GetRecommended(Player player, int floor)
    {
        if (!player || player.IsTutor)
        {
            return System.Array.Empty<AchievementGoal>();
        }
        return AchievementGoal.Recommend(achievements, progress, isOpen, player is PlayerArcher, player.Build.Path, floor);
    }

    public void RecordSkill(string id) => AddProgress(id, 1);

    public void PathKill(HeroPath path, bool hasAxe, bool boss)
    {
        if (path == HeroPath.None)
        {
            return;
        }
        RecordSkill(path + "Kills");
        if (path == HeroPath.Berserker && hasAxe)
        {
            RecordSkill("BerserkerAxe");
        }
        if (boss)
        {
            RecordSkill(path + "Boss");
        }
    }

    public void AddProgress(string id, float amount)
    {
        if (amount <= 0 || !CheckAccessAchievement(id) || !achievementsDict.TryGetValue(id, out var item))
        {
            return;
        }
        var achievement = item.value;
        if (achievement.type != AchievementType.Common)
        {
            bool archer = BootStrap.GameInfoManager.PlayerClassNow == PlayerClasses.archer;
            if (achievement.type != (archer ? AchievementType.Archer : AchievementType.Warrior) ||
                archer && !CheckReward("PlayerArcher"))
            {
                return;
            }
        }
        if (progress[id] >= achievement.maxProgress)
        {
            return;
        }
        progress[id] = Mathf.Min(progress[id] + amount, achievement.maxProgress);
        if (progress[id] >= achievement.maxProgress)
        {
            // Grant also runs when restoring a profile. Only crossing the goal here earns coins.
            int earned = achievement.GoldReward > 0
                ? BootStrap.GameInfoManager.SaveQuestGold(achievement.GoldReward)
                : 0;
            Grant(achievement);
            item.isHidden = false;
            _notification.Show(achievement, earned);
        }
        else if (!item.isHidden && Campaign.CurrentFloor >= 2)
        {
            _notification.QuestProgress(achievement, (int)progress[id]);
        }
        SaveProgress();
        if (_achievementsViewContentGrid.gameObject.activeInHierarchy)
        {
            UpdateUI();
        }
        ProgressChanged?.Invoke();
    }

    public bool IsRevealing => _notification && _notification.IsRevealing;

    public void ClearNotifications()
    {
        _notification.Clear();
    }

    /// <summary>
    /// Возвращает, доступна ли награда
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public void SyncArcher()
    {
        bool unlocked = Fellowship.Recruited(1);
        // Two counters in early saves also counted Viking kills before rescue.
        bool repaired = !unlocked && (progress["Kill25Archers"] > 0 || progress["Kill50Range"] > 0);
        if (repaired)
        {
            progress["Kill25Archers"] = 0;
            progress["Kill50Range"] = 0;
        }
        bool knifeQuest = unlocked || CheckAchievement("Kill10Range");
        if (!repaired && rewards["PlayerArcher"] == unlocked && isOpen["ArcherKnife"] == knifeQuest)
        {
            return;
        }
        rewards["PlayerArcher"] = unlocked;
        isOpen["ArcherKnife"] = knifeQuest;
        SaveProgress();
        ProgressChanged?.Invoke();
    }

    public bool CheckReward(string name)
    {
        return rewards.TryGetValue(name, out bool value) && value;
    }

    /// <summary>
    /// Возвращает, открыто ли достижение (не серое, но доступно)
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public bool CheckAchievement(string name)
    {
        return achievementsDict.TryGetValue(name, out var item) && progress[name] >= item.value.maxProgress;
    }

    /// <summary>
    /// Возвращает, доступно ли вообще достижение игроку
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public bool CheckAccessAchievement(string name)
    {
        return isOpen.TryGetValue(name, out bool open) && open;
    }

    private void Grant(AchievementData achievement)
    {
        if (achievement.nextArchivements.Count > 0)
        {
            foreach (var item in achievement.nextArchivements)
            {
                isOpen[item.id] = true;
            }
        }

        foreach (var item in achievement.rewards)
        {
            rewards[item.id] = true;
        }

        isOpen[achievement.id] = true;

    }

    private void SaveProgress()
    {
        string json = JsonConvert.SerializeObject(progress, Formatting.Indented);
        File.WriteAllText(savePath, json);

        SaveIsOpen();
        SaveRewards();
    }

    private void SaveIsOpen()
    {
        string jsonOpen = JsonConvert.SerializeObject(isOpen, Formatting.Indented);
        File.WriteAllText(savePathOpen, jsonOpen);
    }

    private void SaveRewards()
    {
        string jsonRew = JsonConvert.SerializeObject(rewards, Formatting.Indented);
        File.WriteAllText(savePathRewards, jsonRew);
    }

    private void LoadProgress()
    {
        progress = GameInfoManager.ReadValues<float>(savePath);
        // AchivementUI сохраняет ссылку при смене профиля.
        isOpen.Clear();
        foreach (var entry in GameInfoManager.ReadValues<bool>(savePathOpen))
        {
            isOpen[entry.Key] = entry.Value;
        }
        foreach (var item in GameInfoManager.ReadValues<bool>(savePathRewards))
        {
            if (rewards.ContainsKey(item.Key))
            {
                rewards[item.Key] = item.Value;
            }
        }
        foreach (var item in achievements)
        {
            progress.TryGetValue(item.id, out float value);
            progress[item.id] = Mathf.Clamp(value, 0, item.maxProgress);
            isOpen.TryGetValue(item.id, out bool unlocked);
            isOpen[item.id] = unlocked || item.startArchivement;
        }
        // Old saves counted kills in consecutive batches. Keep earned unlocks and fill new links.
        if (progress["Kill20"] > 0 || rewards["SkipCycle"])
        {
            progress["FirstBlood"] = 1;
        }
        // Earlier profiles unlocked the same throw reward on floor five. Restore it silently.
        if (rewards["AxeRangeAttack"] || (RunFloors.ThrowFloor <= 5 && progress["Stage5"] >= 1))
        {
            progress["Stage4"] = 1;
        }
        // Профиль героя читается в Start меню, после Awake обеих систем.
        foreach (var item in achievements)
        {
            if (progress[item.id] >= item.maxProgress)
            {
                Grant(item);
            }
        }
        SaveProgress();
    }

    public void UpdateUI()
    {
        // Awake selects the default tab before BootStrap necessarily owns this profile.
        // Build cards on demand. Presentation must never update persisted counters.
        if (!_initialized || !BootStrap.Instance || BootStrap.GameInfoManager?.Pack == null)
        {
            return;
        }

        var hub = achievementsDict["HubGold"].value;
        hub.maxProgress = Expedition.HubThreshold;
        hub.description = DataBook.Format("tasks17.saveGold", $"Накопи {Expedition.HubThreshold} монет");
        var shown = new Dictionary<string, float>(progress)
        {
            ["HubGold"] = Campaign.Unlocked ? hub.maxProgress : Mathf.Min(Expedition.Gold, hub.maxProgress),
            ["Finall"] = Campaign.BossReward ? 1 : progress["Finall"]
        };
        _UIManager.RefreshUI(shown);
    }
}
