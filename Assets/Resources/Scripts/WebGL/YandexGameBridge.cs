using System;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
#endif

public sealed partial class YandexGameBridge : MonoBehaviour
{
#if UNITY_EDITOR
    internal static Action<Action<bool>> TestVideo;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int VikingBind(string receiver);
    [DllImport("__Internal")] private static extern void VikingMenuReady();
    [DllImport("__Internal")] private static extern void VikingTutorial(int active);
    [DllImport("__Internal")] private static extern int VikingCanOfferHeal();
    [DllImport("__Internal")] private static extern void VikingOfferHeal();

    private static Action<bool> _onAdClosed;
    private static bool _isPaused;
    private float _previousScale;
    private float _previousVolume;
    private bool _wasMuted;
    private EventSystem _suspendedInput;

    private void Awake()
    {
        Input.simulateMouseWithTouches = true;
        SetPaused(VikingBind(gameObject.name) != 0);
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
    }

    private static void OnActiveSceneChanged(Scene previous, Scene next)
    {
        VikingTutorial(next.name == "TutorScene" ? 1 : 0);
    }

    private IEnumerator Start()
    {
        // BootStrap is created once in Menu. Wait for all Start calls and the first rendered frame.
        yield return null;
        VikingMenuReady();
    }

    [Preserve]
    public void OnWebPause(string paused)
    {
        SetPaused(paused == "1");
    }

    private void SetPaused(bool paused)
    {
        if (_isPaused == paused)
        {
            return;
        }

        _isPaused = paused;
        if (paused)
        {
            _previousScale = Time.timeScale;
            _previousVolume = AudioListener.volume;
            _wasMuted = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.volume = 0f;
            AudioListener.pause = true;
            _suspendedInput = EventSystem.current;
            if (_suspendedInput)
            {
                _suspendedInput.enabled = false;
            }
        }
        else
        {
            Time.timeScale = _previousScale;
            AudioListener.pause = _wasMuted;
            AudioListener.volume = _previousVolume;
            if (_suspendedInput)
            {
                _suspendedInput.enabled = true;
                _suspendedInput = null;
            }
        }
    }

    [Preserve]
    public void OnWebRewardClosed(string earned)
    {
        var callback = _onAdClosed;
        _onAdClosed = null;
        callback?.Invoke(earned == "1");
    }
#endif

    public static bool CanOfferHeal
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return !_isPaused && _onAdClosed == null && VikingCanOfferHeal() != 0;
#elif UNITY_EDITOR
            return TestVideo != null;
#else
            return false;
#endif
        }
    }

    public static void OfferHeal(Action<bool> onClosed)
    {
        if (onClosed == null)
        {
            throw new ArgumentNullException(nameof(onClosed));
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        if (CanOfferHeal)
        {
            _onAdClosed = onClosed;
            VikingOfferHeal();
            return;
        }
#elif UNITY_EDITOR
        if (TestVideo != null)
        {
            TestVideo(onClosed);
            return;
        }
#endif
        onClosed(false);
    }
}
