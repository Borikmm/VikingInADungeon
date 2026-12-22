using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
public class AchievementsManager : MonoBehaviour
{
    public static AchievementsManager Instance { get; private set; }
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




    private string savePath = "achievements.json";
    private string savePathOpen = "achievementsOpen.json";
    private string savePathRewards = "rewards.json";

    private string folderPathAchivements = "Assets\\Resources\\Assets\\Achivements"; // Папка с ScriptableObject
    private string folderPathRewards = "Assets\\Resources\\Assets\\Achivements\\Rewards"; // Папка с ScriptableObject

    private AchivementUI _UIManager;

    private void Awake()
    {
        if (Instance == null)
        {
            LoadAchievements();
            LoadRewards();

            Instance = this;
            BootStrap.Achivements = gameObject;
            savePath = Path.Combine(Application.persistentDataPath, savePath);
            savePathOpen = Path.Combine(Application.persistentDataPath, savePathOpen);
            savePathRewards = Path.Combine(Application.persistentDataPath, savePathRewards);

            LoadProgress();

            achievementsDict = new Dictionary<string, AchievementDataHelper>();
            foreach (var item in achievements)
            {
                bool hiddenOrNot = progress[item.id] / item.maxProgress == 1 ? false : item.hiddenArchivement;
                achievementsDict.Add(item.id, new AchievementDataHelper(item, hiddenOrNot));
            }


            _UIManager = new AchivementUI();
            _UIManager.Init(achievementsDict, _achievementsViewContentGrid, isOpen, _achTypeButtonsManager);


            _achTypeButtonsManager.Init(this);
            //UpdateUI(); Тут я не обновляю, потому что это делается строчкой выше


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
        //achievements = new();
        //string[] assetPaths = Directory.GetFiles(folderPathAchivements, "*.asset", SearchOption.AllDirectories);
        //foreach (string path in assetPaths)
        //{
        //    AchievementData achievement = AssetDatabase.LoadAssetAtPath<AchievementData>(path);
        //    if (achievement != null)
        //    {
        //        achievements.Add(achievement);
        //    }
        //}
        achievements = new();

        // Загружаем все объекты AchivementReward из папки "Resources/Achievements"
        AchievementData[] loadedAchievements = Resources.LoadAll<AchievementData>("Assets\\Achivements");

        foreach (AchievementData achievement in loadedAchievements)
        {
            if (achievement != null)
            {
                achievements.Add(achievement);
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
        AchivementReward[] loadedRewards = Resources.LoadAll<AchivementReward>("Assets\\Achivements\\Rewards");

        foreach (AchivementReward reward in loadedRewards)
        {
            rewards.Add(reward.id, false);
        }
    }


    public void ResetProgress()
    {
        // Инициализируем достижения нулями
        foreach (var achievement in achievements)
        {
            progress[achievement.id] = 0f;
            isOpen[achievement.id] = achievement.startArchivement;

        }
        LoadRewards();

        SaveProgress();

        achievementsDict.Clear();
        foreach (var item in achievements)
        {
            bool hiddenOrNot = progress[item.id] / item.maxProgress == 1 ? false : item.hiddenArchivement;
            achievementsDict.Add(item.id, new AchievementDataHelper(item, hiddenOrNot));
        }
        UpdateUI();

        BootStrap.GameInfoManager.ChangeProperty("newGame", true);
    }

    public void AddProgress(string id, float amount)
    {
        if (!progress.ContainsKey(id)) return;

        if (isOpen[id] == false)
        {
            return;
        }
        float currentProgress = progress[id];
        AchievementData achievement = achievementsDict.Values.FirstOrDefault(a => a.value.id == id).value;
        if (achievement == null) return;
        if (currentProgress >= achievement.maxProgress) return;
        currentProgress += amount;
        if (currentProgress >= achievement.maxProgress)
        {
            currentProgress = achievement.maxProgress;
            UnlockAchievement(achievement);
        }

        progress[id] = currentProgress;

        //if (achievement.hiddenArchivement)
        //{
        //    isOpen[achievement.id] = true;
        //    achievementsDict[achievement.id].IsOpen = true;
        //    achievementsDict[achievement.id].NeedSee = true;
        //    SaveIsOpen();
        //}


        SaveProgress();
        UpdateUI();
    }


    private void NotificationNewAchivement(string name)
    {
        var achievement = achievements.Where(a => a.id == name).FirstOrDefault();
        _notification.ShowNotification(achievement.icon, achievement.description);
    }


    /// <summary>
    /// Возвращает, доступна ли награда
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public bool CheckReward(string name)
    {
        if (!rewards.ContainsKey(name))
        {
            Debug.LogWarning($"Внимание, данной награды не обнаружено! {name}");
        }

        return rewards[name];
    }

    /// <summary>
    /// Возвращает, открыто ли достижение (не серое, но доступно)
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public bool CheckAchievement(string name)
    {
        return progress[name] / achievements.FirstOrDefault(a => a.id == name).maxProgress == 1;
    }

    /// <summary>
    /// Возвращает, доступно ли вообще достижение игроку
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    public bool CheckAccessAchievement(string name)
    {
        return isOpen[name];
    }

    private void UnlockAchievement(AchievementData achievement)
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
        // Показываем, если было скрыто
        achievementsDict[achievement.id].isHidden = false;
        SaveIsOpen();
        SaveRewards();
        NotificationNewAchivement(achievement.id);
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
        if (File.Exists(savePath) && File.Exists(savePathOpen) && File.Exists(savePathRewards))
        {
            string json = File.ReadAllText(savePath);
            string jsonOpen = File.ReadAllText(savePathOpen);
            string jsonRew = File.ReadAllText(savePathRewards);

            progress = JsonConvert.DeserializeObject<Dictionary<string, float>>(json);
            isOpen = JsonConvert.DeserializeObject<Dictionary<string, bool>>(jsonOpen);
            var old_rewards = JsonConvert.DeserializeObject<Dictionary<string, bool>>(jsonRew);


            foreach (var item in achievements)
            {
                if (!progress.ContainsKey(item.id))
                {
                    progress[item.id] = 0.0f;
                }

                if (!isOpen.ContainsKey(item.id))
                {
                    isOpen[item.id] = item.startArchivement;
                }
            }

            foreach (var item in old_rewards)
            {
                if (rewards.ContainsKey(item.Key))
                {
                    rewards[item.Key] = item.Value;
                }
            }

            SaveProgress();

        }
        else
        {
            // Инициализируем достижения нулями
            foreach (var achievement in achievements)
            {
                progress[achievement.id] = 0f;
                isOpen[achievement.id] = achievement.startArchivement;
            }
            SaveProgress();
        }
    }

    public void UpdateUI()
    {
        // Обновляем UI достижений
        //Dictionary<string, float> need = new Dictionary<string, float>();

        //foreach (var item in achievements)
        //{
        //    if (isOpen[item.id] == true)
        //    {
        //        need[item.id] = progress[item.id];
        //    }
        //}
        _UIManager.RefreshUI(progress);
    }
}

