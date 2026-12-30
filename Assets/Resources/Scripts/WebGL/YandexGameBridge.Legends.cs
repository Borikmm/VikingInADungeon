using System;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine.Scripting;
#endif

[Serializable]
internal sealed class LegendPage
{
    [Serializable]
    internal struct Entry
    {
        public int rank, hero;
        public long score;
        public string name;
    }

    public int request, rank;
    public string status;
    public Entry[] entries;
}

public sealed partial class YandexGameBridge
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void VikingPublish(int floor, int hero, int developer, double gold);
    [DllImport("__Internal")] private static extern void VikingLegends(int request, int login, int developer, int gold);

    private static int _request;
    private static Action<LegendPage> _onRanking;
    private static int _lastScore;
    private static long _lastGold;
    private static int _lastHero = -1;
    private static bool _lastDeveloper;

    [Preserve]
    public void OnWebLegends(string json)
    {
        var result = JsonUtility.FromJson<LegendPage>(json);
        if (result == null || result.request != _request) return;
        var callback = _onRanking;
        _onRanking = null;
        callback?.Invoke(result);
    }
#endif

    internal static void PublishRecord(bool refresh = false)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!Campaign.LegendsOpen) return;
        var pack = BootStrap.GameInfoManager.Pack;
        int score = Math.Max(Campaign.Last, pack.Journey.BestFloor);
        int favorite = pack.Stats.FavoriteArcher ? 1 : 0;
        bool developer = DeveloperMode.Enabled;
        if (!refresh && score == _lastScore && pack.Stats.Gold == _lastGold &&
            favorite == _lastHero && _lastDeveloper == developer) return;
        _lastScore = score;
        _lastGold = pack.Stats.Gold;
        _lastHero = favorite;
        _lastDeveloper = developer;
        VikingPublish(score, favorite, developer ? 1 : 0, _lastGold);
#endif
    }

    internal static void ReadLegends(Action<LegendPage> loaded, bool login, bool gold)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        _onRanking = loaded;
        PublishRecord(true);
        VikingLegends(++_request, login ? 1 : 0, DeveloperMode.Enabled ? 1 : 0, gold ? 1 : 0);
#else
        loaded(new LegendPage { status = "offline" });
#endif
    }

    internal static void CloseLegends()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        _onRanking = null;
        _request++;
#endif
    }
}
