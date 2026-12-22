
using UnityEngine;

[CreateAssetMenu(fileName = "SoundSerialTemplate", menuName = "Sounds/SimpleSound")]
public class SerialSound : ScriptableObject
{
    public string Name;
    public AudioClip AudioClip;
    [HideInInspector] public AudioSource ActiveSource;
}

