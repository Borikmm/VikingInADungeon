using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GameInfoManager
{
    private string savePath = "gameInfo.json";

    private Dictionary<string, object> _gamePropertys = new Dictionary<string, object>();

    public PlayerClasses PlayerClassNow = PlayerClasses.viking;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Init()
    {
        savePath = Path.Combine(Application.persistentDataPath, savePath);

        LoadProgress();
    }


    private void SaveProgress()
    {
        string json = JsonConvert.SerializeObject(_gamePropertys, Formatting.Indented);
        File.WriteAllText(savePath, json);
    }

    private void LoadProgress()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            _gamePropertys = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
        }
        else
        {
            _gamePropertys["newGame"] = true;
            SaveProgress();
        }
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

