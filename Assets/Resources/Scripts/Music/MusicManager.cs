using System.Collections.Generic;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    private const float MusicGain = .12f;

    [SerializeField] private List<SerialSound> _soundsList;
    private readonly Dictionary<string, AudioSource> _sources = new();
    private readonly Dictionary<string, int> _lastFrames = new();
    private AudioSource _soundtrack;
    private float _volume;
    private bool _defeated;

    public void Init()
    {
        _volume = Mathf.Clamp01(PlayerPrefs.GetFloat("SoundVolume", 1f));
        foreach (var sound in _soundsList)
        {
            sound.ActiveSource = Register(sound.Name, sound.AudioClip);
        }
        foreach (var clip in Resources.LoadAll<AudioClip>("Music/Saga"))
        {
            Register(clip.name, clip);
        }

        _soundtrack = CreateSource(Resources.Load<AudioClip>("Music/Runelight"), MusicGain);
        _soundtrack.loop = true;
        _soundtrack.Play();
    }

    public void BeginDefeat()
    {
        if (_defeated)
        {
            return;
        }
        _defeated = true;
        _soundtrack.Pause();
        PlaySound("HeroFall", .46f, oneSound: true);
    }

    public void ResumeAdventure()
    {
        if (!_defeated)
        {
            return;
        }
        _defeated = false;
        _sources["HeroFall"].Stop();
        _sources["DefeatSong"].Stop();
        _soundtrack.UnPause();
    }

    public void SetVolume(float volume)
    {
        _volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat("SoundVolume", _volume);
        PlayerPrefs.Save();

        // Keep the loop in time while muted. AudioListener handles platform pauses.
        _soundtrack.volume = _volume * MusicGain;
        foreach (var source in _sources.Values)
        {
            source.volume = _volume;
            if (_volume == 0f)
            {
                source.Stop();
            }
        }
    }

    public void PlaySound(string name, float volumeMultiplier = 1f, bool isDestroyed = false, bool oneSound = false)
    {
        if (_volume == 0f || volumeMultiplier <= 0f || AudioListener.pause)
        {
            return;
        }
        if (!_sources.TryGetValue(name, out var source))
        {
            Debug.LogWarning($"Не найден звук «{name}».");
            return;
        }

        // A single swing can defeat two skeletons in the same frame.
        if (_lastFrames.TryGetValue(name, out var frame) && frame == Time.frameCount)
        {
            return;
        }
        _lastFrames[name] = Time.frameCount;
        if (oneSound)
        {
            source.Stop();
        }
        // BootStrap outlives the actor. Detached sounds also follow the volume setting.
        float gain = name switch
        {
            "Punch" => .32f,
            "DropAxe" => .26f,
            _ => 1f
        };
        source.PlayOneShot(source.clip, Mathf.Clamp01(volumeMultiplier * gain));
    }

    private AudioSource Register(string key, AudioClip clip)
    {
        var source = CreateSource(clip, 1f);
        _sources.Add(key, source);
        return source;
    }

    private AudioSource CreateSource(AudioClip clip, float gain)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.volume = _volume * gain;
        return source;
    }
}
