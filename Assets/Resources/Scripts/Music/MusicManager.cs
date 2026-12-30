using System.Collections.Generic;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    internal enum Theme { Forge, Siege, Hearth }

    private const float MusicGain = .12f;

    [SerializeField] private List<SerialSound> _soundsList;
    private readonly Dictionary<string, AudioSource> _sources = new();
    private readonly Dictionary<string, int> _lastFrames = new();
    private AudioSource _soundtrack;
    private AudioSource _featured;
    private Theme? _theme;
    private float _themeGain;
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
        _featured = CreateSource(null, 0);
        _featured.loop = true;
    }

    internal void PlayTheme(Theme theme)
    {
        if (_defeated || _theme == theme)
        {
            return;
        }

        // Keep the exact position of Runelight, including through a reroll or an inspection.
        if (_theme == null)
        {
            _soundtrack.Pause();
        }
        _theme = theme;
        _themeGain = theme switch
        {
            Theme.Forge => .32f,
            Theme.Siege => .18f,
            _ => .42f
        };
        _featured.Stop();
        _featured.pitch = 1f;
        _featured.clip = Resources.Load<AudioClip>("Music/" + theme);
        _featured.volume = _volume * _themeGain;
        _featured.Play();
    }

    internal void SiegePhase(int phase)
    {
        if (_theme == Theme.Siege && !_defeated)
        {
            _featured.pitch = phase >= 3 ? 1.08f : 1f;
        }
    }

    internal void EndTheme(Theme theme)
    {
        if (_theme == theme && !_defeated)
        {
            ResumeAdventure();
        }
    }

    public void BeginDefeat()
    {
        if (_defeated)
        {
            return;
        }
        PauseMusic();
        PlaySound("HeroFall", .46f, oneSound: true);
    }

    internal void PlayDefeat()
    {
        // A voluntary restart goes directly to the result, without the death animation.
        PauseMusic();
        PlaySound("DefeatSong", oneSound: true);
    }

    internal void PauseMusic()
    {
        _defeated = true;
        _soundtrack.Pause();
        _featured.Stop();
    }

    public void ResumeAdventure()
    {
        if (!_defeated && _theme == null)
        {
            return;
        }
        _featured.Stop();
        _featured.clip = null;
        _theme = null;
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
        _featured.volume = _volume * _themeGain;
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
            "RewardChosen" => .84f,
            "Depart" => .56f,
            "DefeatSong" => .55f,
            "BossStep" => .23f,
            "BossArmor" => .34f,
            "BossCry" => .42f,
            "BossPain" => .48f,
            "BossFall" => .58f,
            "ShieldBlock" => .50f,
            "WardBreak" => .55f,
            "ExtraAction" => .80f,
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
