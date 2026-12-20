using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class PlayRandomSoundOnInstantiate : MonoBehaviour
{
    public AudioSource clip;

    public List<AudioClip> randomClips;

    public float minVolume = 0.8f;
    public float maxVolume = 1.0f;

    public float minPitch = 0.8f;
    public float maxPitch = 1.2f;

    void Start()
    {
        if (clip != null)
        {
            if (randomClips != null)
            {
                clip.clip = randomClips[Random.Range(0, randomClips.Count)];
            }
            clip.volume = Random.Range(minVolume, maxVolume);

            clip.pitch = Random.Range(minPitch, maxPitch);

            clip.Play();
        }
        else
        {
            Debug.LogWarning("AudioSource не назначен в инспекторе!");
        }
    }
}
