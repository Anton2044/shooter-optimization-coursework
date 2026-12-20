using UnityEngine;
using Mirror;
using System.Collections;

public class NetworkMusicManager : MonoBehaviour
{
    public static NetworkMusicManager Instance { get; private set; }
    public GameManager GameManagerInstance;
    public bool isRoundEnding;

    public AudioClip deployMusic;
    public AudioClip combatMusicLayer1;
    public AudioClip combatMusicLayer2;
    public AudioClip combatMusicLayer3;

    public AudioSource deploySource;
    public AudioSource nothingSource;
    public AudioSource combatSourceFirstLayer;
    public AudioSource combatSourceSecondLayer;
    public AudioSource combatSourceThirdLayer;

    public float crossfadeDuration = 2f;

    void Awake()
    {
        GameObject combatAudioGameObject1 = new GameObject("CombatAudioSource1");
        combatAudioGameObject1.transform.SetParent(transform);
        combatSourceFirstLayer = combatAudioGameObject1.AddComponent<AudioSource>();
        combatSourceFirstLayer.loop = true;
        combatSourceFirstLayer.clip = combatMusicLayer1;
        combatSourceFirstLayer.volume = 0;
        combatSourceFirstLayer.gameObject.SetActive(false);

        GameObject combatAudioGameObject2 = new GameObject("CombatAudioSource2");
        combatAudioGameObject2.transform.SetParent(transform);
        combatSourceSecondLayer = combatAudioGameObject2.AddComponent<AudioSource>();
        combatSourceSecondLayer.loop = true;
        combatSourceSecondLayer.clip = combatMusicLayer2;
        combatSourceSecondLayer.volume = 0;
        combatSourceSecondLayer.gameObject.SetActive(false);

        GameObject combatAudioGameObject3 = new GameObject("CombatAudioSource3");
        combatAudioGameObject3.transform.SetParent(transform);
        combatSourceThirdLayer = combatAudioGameObject3.AddComponent<AudioSource>();
        combatSourceThirdLayer.loop = true;
        combatSourceThirdLayer.clip = combatMusicLayer3;
        combatSourceThirdLayer.volume = 0;
        combatSourceThirdLayer.gameObject.SetActive(false);

        if (!isRoundEnding)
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
            deploySource.clip = deployMusic;
            deploySource.volume = 0.095f;

            GameObject nothingAudioGameObject = new GameObject("NothingAudioSource1");
            nothingAudioGameObject.transform.SetParent(transform);
            nothingSource = nothingAudioGameObject.AddComponent<AudioSource>();
            nothingSource.loop = true;
            nothingSource.clip = null;
            nothingSource.volume = 0;

            deploySource.Play();
        }
    }

    public void StartDeployMusic()
    {
        if (!isRoundEnding)
        {
            StartCoroutine(Crossfade(nothingSource, deploySource, crossfadeDuration));
        }
    }

    public void StartCombatMusic()
    {
        StartCoroutine(Crossfade(deploySource, nothingSource, crossfadeDuration));
    }

    public IEnumerator Crossfade(AudioSource fadeOut, AudioSource fadeIn, float duration)
    {
        float currentTime = 0;
        float startVolumeFadeOut = fadeOut.volume;
        float startVolumeFadeIn = fadeIn.volume;

        while (currentTime < duration)
        {
            currentTime += Time.deltaTime;
            fadeOut.volume = Mathf.Lerp(startVolumeFadeOut, 0, currentTime / (duration * 0.35f));
            fadeIn.volume = Mathf.Lerp(startVolumeFadeIn, 0.3f, currentTime / duration);
            yield return null;
        }

        //fadeOut.Stop(); // Останавливаем deploy музыку после затухания
        //fadeOut.volume = startVolumeFadeOut; // Возвращаем исходную громкость для возможности повторного использования
        //fadeIn.volume = 1f; // Устанавливаем максимальную громкость для combat музыки
    }

    public IEnumerator SoundActivate(AudioSource fadeIn, float duration)
    {
        float currentTime = 0;
        float startVolumeFadeIn = fadeIn.volume;

        while (currentTime < duration)
        {
            currentTime += Time.deltaTime;
            fadeIn.volume = Mathf.Lerp(startVolumeFadeIn, 0.5f, currentTime / duration);
            yield return null;
        }

        //fadeOut.Stop(); // Останавливаем deploy музыку после затухания
        //fadeOut.volume = startVolumeFadeOut; // Возвращаем исходную громкость для возможности повторного использования
        //fadeIn.volume = 1f; // Устанавливаем максимальную громкость для combat музыки
    }

    public IEnumerator SoundDisable(float duration)
    {
        float currentTime = duration;
        combatSourceFirstLayer.Stop();
        combatSourceSecondLayer.Stop();
        combatSourceThirdLayer.Stop();
        float startVolumeFadeIn = combatSourceFirstLayer.volume;
        yield return null;
        /*while (currentTime > 0)
        {
            currentTime -= Time.deltaTime;
            combatSourceFirstLayer.volume = Mathf.Lerp(startVolumeFadeIn, 0.0f, currentTime / duration);
            combatSourceSecondLayer.volume = Mathf.Lerp(startVolumeFadeIn, 0.0f, currentTime / duration);
            combatSourceThirdLayer.volume = Mathf.Lerp(startVolumeFadeIn, 0.0f, currentTime / duration);
            yield return null;
        }*/
    }


}