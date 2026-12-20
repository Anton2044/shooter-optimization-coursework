using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NetworkAmbientSystem : MonoBehaviour
{
    public static NetworkAmbientSystem Instance { get; private set; }

    public AudioClip deployAmbient;
    public AudioClip combatAmbient;
    public List<AudioClip> combatAmbientSpots;

    private AudioSource deploySource;
    private AudioSource combatSource;
    private AudioSource ambientSpots;

    public float crossfadeDuration = 2f;
    public float randomSpot;
    public bool deploy;
    public bool battle;
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Создаем AudioSource
        GameObject deployAudioGameObject = new GameObject("DeployAudioSource");
        deployAudioGameObject.transform.SetParent(transform);
        deploySource = deployAudioGameObject.AddComponent<AudioSource>();
        deploySource.loop = true;
        deploySource.clip = deployAmbient;
        deploySource.volume = 0.0165f;

        GameObject combatAudioGameObject = new GameObject("CombatAudioSource");
        combatAudioGameObject.transform.SetParent(transform);
        combatSource = combatAudioGameObject.AddComponent<AudioSource>();
        combatSource.loop = true;
        combatSource.clip = combatAmbient;
        combatSource.volume = 0;

        GameObject ambientSpotsSourceObject = new GameObject("AmbientSpotsSource");
        ambientSpotsSourceObject.transform.SetParent(transform);
        ambientSpots = ambientSpotsSourceObject.AddComponent<AudioSource>();
        ambientSpots.loop = true;
        ambientSpots.clip = combatAmbient;
        ambientSpots.volume = 0.0175f;

        deploySource.Play();
        combatSource.Play();

    }

    private void Update()
    {
        if (randomSpot < 0)
        {
            if (crossfadeDuration > 0 && deploy)
            {
                ambientSpots.PlayOneShot(combatAmbientSpots[Random.Range(0, 7)]);
            }
            if (crossfadeDuration > 0 && battle)
            {
                ambientSpots.PlayOneShot(combatAmbientSpots[Random.Range(0, 7)]);
            }

            randomSpot = Random.Range(8, 11);
        }
        else
        {
            randomSpot -= Time.deltaTime;
        }
    }

    public void StartDeployMusic()
    {
        StartCoroutine(Crossfade(combatSource, deploySource, crossfadeDuration));
    }

    public void StartCombatMusic()
    {
        StartCoroutine(Crossfade(deploySource, combatSource, crossfadeDuration));
    }

    private IEnumerator Crossfade(AudioSource fadeOut, AudioSource fadeIn, float duration)
    {
        float currentTime = 0;
        float startVolumeFadeOut = fadeOut.volume;
        float startVolumeFadeIn = fadeIn.volume;

        while (currentTime < duration)
        {
            currentTime += Time.deltaTime;
            fadeOut.volume = Mathf.Lerp(startVolumeFadeOut, 0, currentTime / (duration * 0.35f));
            fadeIn.volume = Mathf.Lerp(startVolumeFadeIn, 0.02f, currentTime / duration);
            yield return null;
        }

        //fadeOut.Stop(); // Останавливаем deploy музыку после затухания
        //fadeOut.volume = startVolumeFadeOut; // Возвращаем исходную громкость для возможности повторного использования
        //fadeIn.volume = 1f; // Устанавливаем максимальную громкость для combat музыки
    }
}
