using Patterns.EventBus;
using UnityEngine;
using UnityEngine.SceneManagement;
public class BootStrap : MonoBehaviour
{
    public static EventBus EventBus;
    public static ObjectsPool ObjectsPool;
    public static GameInfoManager GameInfoManager;
    public static GameObject Achivements;
    public static BootStrap Instance;
    public static MusicManager MusicManager;


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        GameInfoManager = new GameInfoManager();
        GameInfoManager.Init();
        EventBus = new EventBus();
        ObjectsPool = new ObjectsPool();
        ObjectsPool.Init();
        DontDestroyOnLoad(gameObject);


        MusicManager = GetComponent<MusicManager>();
        MusicManager.Init();
#if UNITY_WEBGL && !UNITY_EDITOR
        gameObject.AddComponent<YandexGameBridge>();
#endif
    }
    public static void ClearEventBus()
    {
        EventBus = new EventBus();
    }
    public static void CloseGame()
    {
        Application.Quit();
    }


    public static void LoadScene(int sceneId)
    {

        MusicManager.ResumeAdventure();
        ClearEventBus();
        MainGameLoopMechanic.CanIter = true;
        MainGameLoopMechanic.IsTutor = false;
        MSManager.PlayerAxe = null;
        MSManager.MapHollow = false;
        EffectsManager.CanWinter = true;
        ObjectsPool.Clear();

        AchievementsManager.Instance.ClearNotifications();
        Achivements.transform.SetParent(null, false);

        DontDestroyOnLoad(Achivements);


        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.LoadScene(sceneId);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ObjectsPool.Clear();

        SceneManager.sceneLoaded -= OnSceneLoaded; // Отписка от события, чтобы не срабатывать повторно

        var canvas = GameObject.Find("Canvas");

        Achivements.transform.SetParent(canvas.transform, false);
        
    }
}

