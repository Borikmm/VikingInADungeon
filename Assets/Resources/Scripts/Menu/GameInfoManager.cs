using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GameInfoManager
{
#if UNITY_EDITOR || VIKING_PLAYTEST
    public static string SaveDirectory => DeveloperMode.Enabled ? Path.Combine(ProfileRoot, "Developer") : ProfileRoot;
#else
    public static string SaveDirectory => ProfileRoot;
#endif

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
        File.WriteAllText(savePath, json);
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
        Pack = new ExpeditionPack();
        _gamePropertys.Remove("pack");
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
