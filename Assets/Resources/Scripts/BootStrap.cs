using System.Threading;
using Cysharp.Threading.Tasks;
using Patterns.EventBus;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class BootStrap : MonoBehaviour
{
    public static EventBus EventBus;
    public static ObjectsPool ObjectsPool;
    public static GameInfoManager GameInfoManager;
    public static GameObject Achivements;
    public static BootStrap Instance;
    public static MusicManager MusicManager;

    private bool _isLoading;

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
        if (!Instance._isLoading)
        {
            Instance.LoadSceneAsync(sceneId, Instance.destroyCancellationToken).Forget();
        }
    }

    private async UniTask LoadSceneAsync(int sceneId, CancellationToken cancellationToken)
    {
        _isLoading = true;
        LoadingScreen screen = null;
        AsyncOperation load = null;
        try
        {
            screen = LoadingScreen.Show();
            EventSystem.current?.SetSelectedGameObject(null);
            // Render a frame before Unity starts reading the scene, including Menu → Menu for the hub.
            await UniTask.NextFrame(cancellationToken);
            load = SceneManager.LoadSceneAsync(sceneId);
            load.allowSceneActivation = false;
            // Unity reserves the last 10% for activation. Ease fast loads without outrunning real progress.
            const float activation = .9f;
            const float sweepSeconds = .25f;
            float start = Time.unscaledTime;
            float progress;
            do
            {
                progress = Mathf.Min(load.progress, activation * (Time.unscaledTime - start) / sweepSeconds);
                screen.Display(progress);
                await UniTask.NextFrame(cancellationToken);
            } while (progress < activation);

            // Leave the old scene's services intact until the new scene can take over.
            PrepareScene();
            SceneManager.sceneLoaded += OnSceneLoaded;
            load.allowSceneActivation = true;
            while (!load.isDone)
            {
                await UniTask.NextFrame(cancellationToken);
            }
            screen.Display(1f);
            await UniTask.NextFrame(cancellationToken);
        }
        finally
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (load != null && !load.isDone)
            {
                load.allowSceneActivation = true;
            }
            if (screen)
            {
                screen.Close();
            }
            _isLoading = false;
        }
    }

    private static void PrepareScene()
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
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ObjectsPool.Clear();

        var canvas = GameObject.Find("Canvas");
        Achivements.transform.SetParent(canvas.transform, false);
    }
}

