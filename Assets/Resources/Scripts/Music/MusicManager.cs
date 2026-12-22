using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    [SerializeField] private List<SerialSound> _soundsList;
    private float _volume = 1f;

    public void Init()
    {
        _volume = PlayerPrefs.GetFloat("SoundVolume", 1f);

        foreach (var sound in _soundsList)
        {
            sound.ActiveSource = gameObject.AddComponent<AudioSource>();
            sound.ActiveSource.clip = sound.AudioClip;
            sound.ActiveSource.playOnAwake = false;
        }
    }

    public void SetVolume(float volume)
    {
        _volume = volume;
        PlayerPrefs.SetFloat("SoundVolume", _volume);
        PlayerPrefs.Save();

        foreach (var sound in _soundsList)
        {
            if (sound.ActiveSource != null && sound.ActiveSource.isPlaying)
            {
                sound.ActiveSource.volume = _volume;
            }
        }
    }

    public void PlaySound(string name, float volumeMultiplier = 1f, bool isDestroyed = false, bool oneSound = false)
    {
        var sound = _soundsList.FirstOrDefault(p => p.Name == name);
        if (sound == null)
        {
            Debug.LogWarning($"Внимание! Звука {name} не найдено!");
            return;
        }


        if (oneSound)
        {
            if (sound.ActiveSource.isPlaying)
            {
                Debug.Log($"Попытка запусить звук: {name}");
                sound.ActiveSource.Stop();
            }
        }

        float finalVolume = _volume * volumeMultiplier;

        if (isDestroyed)
        {
            AudioSource.PlayClipAtPoint(sound.AudioClip, transform.position, finalVolume);
        }
        else
        {
            var src = sound.ActiveSource;
            src.volume = finalVolume;
            src.Play();
        }
    }
}
