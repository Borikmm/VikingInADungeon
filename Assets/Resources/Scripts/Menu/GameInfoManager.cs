using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

public class GameInfoManager
{
#if UNITY_EDITOR
    public static string SaveDirectory => DeveloperMode.Enabled ? Path.Combine(ProfileRoot, "Developer") : ProfileRoot;
#elif UNITY_WEBGL
    [DllImport("__Internal")] private static extern string VikingCloudSlot();
    [DllImport("__Internal")] private static extern string VikingCloudRestore(string profiles);
    [DllImport("__Internal")] private static extern void VikingCloudChanged(string key, string json);

    // AchievementsManager.Awake can be the first reader, before BootStrap creates the profile.
    private static string _saveDirectory;
    public static string SaveDirectory => _saveDirectory ??= RestoreWebProfile(ProfileRoot, VikingCloudSlot(), VikingCloudRestore);
#else
    public static string SaveDirectory => ProfileRoot;
#endif

#if UNITY_WEBGL || UNITY_EDITOR
    private static readonly string[] ProfileKeys = { "gameInfo", "achievements", "achievementsOpen", "rewards" };

    private static Dictionary<string, string> ReadProfile(string directory)
    {
        var files = new Dictionary<string, string>();
        foreach (string key in ProfileKeys)
        {
            string path = Path.Combine(directory, key + ".json");
            files[key] = File.Exists(path) ? File.ReadAllText(path) : null;
        }
        return files;
    }

    internal static string RestoreWebProfile(string root, string slot, System.Func<string, string> restore)
    {
        if (slot is "." or ".." || (!string.IsNullOrEmpty(slot) && Path.GetFileName(slot) != slot))
        {
            throw new InvalidDataException("Недопустимый каталог профиля.");
        }

        string directory = string.IsNullOrEmpty(slot) ? root : Path.Combine(root, slot);
        var local = ReadProfile(directory);
        var profiles = new Dictionary<string, Dictionary<string, string>>
        {
            ["local"] = local,
            ["guest"] = directory == root ? local : ReadProfile(root)
        };
        string selected = restore(JsonConvert.SerializeObject(profiles));
        if (string.IsNullOrEmpty(selected))
        {
            return directory;
        }

        var files = JsonConvert.DeserializeObject<Dictionary<string, string>>(selected);
        if (files == null || System.Array.Exists(ProfileKeys, key => !files.ContainsKey(key)))
        {
            throw new InvalidDataException("Неполный набор файлов профиля.");
        }

        Directory.CreateDirectory(directory);
        foreach (string key in ProfileKeys)
        {
            if (local[key] == files[key]) continue;
            string path = Path.Combine(directory, key + ".json");
            if (files[key] == null) File.Delete(path);
            else File.WriteAllText(path, files[key]);
        }
        return directory;
    }
#endif

    internal static void WriteProfileFile(string path, string json)
    {
        File.WriteAllText(path, json);
#if UNITY_WEBGL && !UNITY_EDITOR
        VikingCloudChanged(Path.GetFileNameWithoutExtension(path), json);
#endif
    }

    private static string ProfileRoot
    {
        get
        {
#if UNITY_EDITOR
            if (System.Guid.TryParse(System.Environment.GetEnvironmentVariable("VIKING_TEST_PROFILE"), out var session))
            {
                return Path.Combine(Application.temporaryCachePath, "VikingTests", session.ToString("N"));
            }
#elif UNITY_STANDALONE
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-vikingPlaytest") >= 0)
            {
                return Path.Combine(Application.temporaryCachePath, "VikingPlaytest");
            }
#endif
            return Application.persistentDataPath;
        }
    }

    private string savePath = "gameInfo.json";

    private Dictionary<string, object> _gamePropertys = new Dictionary<string, object>();

    public ExpeditionPack Pack { get; private set; } = new();
    public PlayerClasses PlayerClassNow = PlayerClasses.viking;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Init()
    {
        Directory.CreateDirectory(SaveDirectory);
        savePath = Path.Combine(SaveDirectory, savePath);

        LoadProgress();
        if (_gamePropertys.TryGetValue("pack", out var value) && value is string json)
        {
            try
            {
                Pack = JsonUtility.FromJson<ExpeditionPack>(json) ?? new();
                Pack.Restore();
            }
            catch (System.ArgumentException)
            {
                File.Copy(savePath, savePath + ".invalid", true);
                Debug.LogWarning("Не удалось прочитать инвентарь. Остальные достижения сохранены.");
                Pack = new ExpeditionPack();
            }
        }
        Expedition.Reload();
    }


    private void SaveProgress()
    {
        string json = JsonConvert.SerializeObject(_gamePropertys, Formatting.Indented);
        WriteProfileFile(savePath, json);
    }

    private void LoadProgress()
    {
        _gamePropertys = ReadValues<object>(savePath);
        if (!_gamePropertys.TryGetValue("newGame", out var flag) || flag is not bool)
        {
            _gamePropertys["newGame"] = true;
            SaveProgress();
        }
    }

    public static Dictionary<string, T> ReadValues<T>(string path)
    {
        if (File.Exists(path))
        {
            try
            {
                return JsonConvert.DeserializeObject<Dictionary<string, T>>(File.ReadAllText(path)) ?? new();
            }
            catch (JsonException)
            {
                File.Copy(path, path + ".invalid", true);
                Debug.LogWarning("Не удалось прочитать сохранение " + Path.GetFileName(path));
            }
        }
        return new();
    }


    public bool HasRead(string page)
    {
        return _gamePropertys.TryGetValue("guide." + page, out var value) && value is true;
    }

    public void MarkRead(string page)
    {
        if (!HasRead(page))
        {
            ChangeProperty("guide." + page, true);
        }
    }

    public bool HasEncountered(EnemyType enemy)
    {
        return _gamePropertys.TryGetValue("almanac." + enemy, out var value) && value is true;
    }

    public void RecordEncounter(EnemyType enemy)
    {
        if (!HasEncountered(enemy))
        {
            ChangeProperty("almanac." + enemy, true);
        }
    }

    public bool HasSpecial(string id)
    {
        return _gamePropertys.TryGetValue("almanac.special." + id, out var value) && value is true;
    }

    public void RecordSpecial(string id)
    {
        if (!HasSpecial(id))
        {
            ChangeProperty("almanac.special." + id, true);
        }
    }

    public void ResetTutorial()
    {
        foreach (string key in new List<string>(_gamePropertys.Keys))
        {
            if (key.StartsWith("guide.", System.StringComparison.Ordinal) ||
                key.StartsWith("almanac.", System.StringComparison.Ordinal))
            {
                _gamePropertys.Remove(key);
            }
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        // A receipt still awaiting consumption may be redelivered after a progress reset.
        var receipts = Pack.PurchaseReceipts;
#endif
        Pack = new ExpeditionPack();
        _gamePropertys.Remove("pack");
#if UNITY_WEBGL && !UNITY_EDITOR
        if (receipts is { Count: > 0 })
        {
            Pack.PurchaseReceipts.AddRange(receipts);
            _gamePropertys["pack"] = JsonUtility.ToJson(Pack);
        }
#endif
        PlayerClassNow = PlayerClasses.viking;
        ChangeProperty("newGame", true);
    }

    internal bool SavePurchase(string token, bool gems, int amount)
    {
        bool Grant(ExpeditionPack target)
        {
            if (target.PurchaseReceipts.Contains(token)) return true;
            int balance = gems ? target.Journey.Gems : target.Gold;
            if (balance > int.MaxValue - amount) return false;
            target.PurchaseReceipts.Add(token);
            if (gems) target.Journey.Gems += amount;
            else target.Deposit(amount);
            return true;
        }

        return SaveBetweenTurns(Grant);
    }

    internal int SaveQuestGold(string id, int amount)
    {
        int earned = 0;
        SaveBetweenTurns(target =>
        {
            earned = target.Journey.Income.CreditQuest(target, id, amount);
            return true;
        });
        return earned;
    }

    // Quest progress and SDK orders persist immediately. Apply the same award to the
    // last complete turn without saving a partial move or losing it on a reload.
    private bool SaveBetweenTurns(System.Func<ExpeditionPack, bool> grant)
    {
        var durable = Pack;
        if (RunCheckpoint.DeferSave())
        {
            durable = _gamePropertys.TryGetValue("pack", out var value) && value is string json
                ? JsonUtility.FromJson<ExpeditionPack>(json) : new ExpeditionPack();
            durable.PurchaseReceipts ??= new List<string>();
            durable.Journey ??= new CampaignRecord();
            if (!grant(durable)) return false;
        }
        if (!grant(Pack)) return false;
        ChangeProperty("pack", JsonUtility.ToJson(durable));
        return true;
    }

    public object GetProperty(string key)
    {
        return _gamePropertys[key];
    }

    public void ChangeProperty(string name, object new_value)
    {
        _gamePropertys[name] = new_value;
        SaveProgress();
    }
}
