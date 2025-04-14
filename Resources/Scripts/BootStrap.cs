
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
        Achivements.transform.parent = null;

        DontDestroyOnLoad(Achivements);


        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.LoadScene(sceneId);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnSceneLoaded; // Отписка от события, чтобы не срабатывать повторно

        var canvas = GameObject.Find("Canvas");

        Achivements.gameObject.transform.SetParent(canvas.transform, true);
        
    }
}

