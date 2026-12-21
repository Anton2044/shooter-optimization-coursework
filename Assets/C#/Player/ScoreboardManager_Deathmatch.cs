using Mirror;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ScoreboardManager_Deathmatch : MonoBehaviour
{
    public static ScoreboardManager_Deathmatch Instance { get; private set; }
    public bool end_of_round;
    public PlayerManager[] players;
    public GameObject scoreboardPanel; // UI панель

    public VerticalLayoutGroup verticalLayoutGroup;
    public Scoreboard_PlayerSlot Scoreboard_PlayerSlot_Default;
    public CanvasGroup canvasGroup; // Для управления прозрачностью

    private bool isShowing = false; // Флаг, показывается ли scoreboard
    public float fadeDuration = 0.5f; // Длительность анимации (0.5 секунды)
    private float fadeTimer = 0f; // Текущее время анимации
    private float targetAlpha = 0f; // Целевая прозрачность (0 - скрыт, 1 - виден)
    private float lastTargetAlpha = -1f;

    [Header("Optimization")]
    [SerializeField] private float refreshInterval = 0.25f;
    [SerializeField] private float playerScanInterval = 0.5f;

    private float nextRefreshTime = 0f;
    private float nextScanTime = 0f;
    private bool wasVisibleLastFrame = false;

    // Переиспользуемые структуры данных вместо new List<> и Destroy/Instantiate каждый кадр
    private readonly List<PlayerManager> cachedPlayers = new List<PlayerManager>(16);
    private readonly List<Scoreboard_PlayerSlot> slotPool = new List<Scoreboard_PlayerSlot>(16);
    private readonly Dictionary<PlayerManager, ClassData> classDataCache = new Dictionary<PlayerManager, ClassData>(16);
    private static readonly Color LocalPlayerColor = new Color(0f, 0.55f, 0f, 0.7f);
    private static readonly Color DefaultPlayerColor = new Color(0f, 0f, 0f, 0f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        isShowing = false;
        targetAlpha = 0f;
        lastTargetAlpha = 0f;
        fadeTimer = fadeDuration;
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        scoreboardPanel.SetActive(true);
    }

    private void Update()
    {
        isShowing = end_of_round || Input.GetKey(KeyCode.Tab);
        targetAlpha = isShowing ? 1f : 0f;

        if (!Mathf.Approximately(targetAlpha, lastTargetAlpha))
        {
            fadeTimer = 0f;
            lastTargetAlpha = targetAlpha;
        }

        if (fadeTimer < fadeDuration)
        {
            fadeTimer += Time.deltaTime;
            float t = Mathf.Clamp01(fadeTimer / fadeDuration);
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, t);

            bool interactable = canvasGroup.alpha > 0.1f;
            canvasGroup.blocksRaycasts = interactable;
            canvasGroup.interactable = interactable;
        }

        // Когда табло полностью скрыто — вообще не тратим CPU и память
        if (!isShowing && canvasGroup.alpha <= 0.01f)
        {
            wasVisibleLastFrame = false;
            return;
        }

        // Мгновенно обновляем при открытии и далее с интервалом refreshInterval
        if (!wasVisibleLastFrame || Time.unscaledTime >= nextRefreshTime)
        {
            wasVisibleLastFrame = true;
            nextRefreshTime = Time.unscaledTime + refreshInterval;
            UpdateScoreboard();
        }
    }

    public void DisableUI()
    {
        targetAlpha = 0f;
        lastTargetAlpha = 0f;
        fadeTimer = fadeDuration;
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    public void UpdateScoreboard()
    {
        if (Time.unscaledTime >= nextScanTime || cachedPlayers.Count == 0)
        {
            nextScanTime = Time.unscaledTime + playerScanInterval;
            RefreshPlayerCache();
        }
        else
        {
            // Удаляем отключившихся игроков без нового сканирования всей сцены
            for (int i = cachedPlayers.Count - 1; i >= 0; i--)
            {
                if (cachedPlayers[i] == null)
                    cachedPlayers.RemoveAt(i);
            }
        }

        cachedPlayers.Sort((a, b) => b.score.CompareTo(a.score));

        // Досоздаём слоты в пул только при необходимости (без Destroy/Instantiate)
        while (slotPool.Count < cachedPlayers.Count)
        {
            Scoreboard_PlayerSlot newSlot = Instantiate(Scoreboard_PlayerSlot_Default, verticalLayoutGroup.transform);
            slotPool.Add(newSlot);
        }

        for (int i = 0; i < slotPool.Count; i++)
        {
            if (i < cachedPlayers.Count)
            {
                PlayerManager pm = cachedPlayers[i];
                Scoreboard_PlayerSlot slot = slotPool[i];

                if (!slot.gameObject.activeSelf)
                    slot.gameObject.SetActive(true);

                slot.Rank.text = (i + 1).ToString();
                slot.Name.text = pm.playerName;
                slot.Kills.text = pm.kills.ToString();
                slot.Deaths.text = pm.deaths.ToString();
                slot.Ping.text = pm.ping.ToString();
                slot.Score.text = pm.score.ToString();

                ClassData cd = GetCachedClassData(pm);
                if (cd != null && cd.isLocalPlayer)
                    slot.Image_filler.color = LocalPlayerColor;
                else
                    slot.Image_filler.color = DefaultPlayerColor;
            }
            else if (slotPool[i].gameObject.activeSelf)
            {
                slotPool[i].gameObject.SetActive(false);
            }
        }
    }

    private void RefreshPlayerCache()
    {
        cachedPlayers.Clear();
        PlayerManager[] foundPlayers = FindObjectsByType<PlayerManager>(FindObjectsSortMode.None);

        for (int i = 0; i < foundPlayers.Length; i++)
        {
            PlayerManager pm = foundPlayers[i];
            if (pm == null || pm.currentCharacter == null) continue;

            ClassData cd = GetCachedClassData(pm);
            if (cd != null && (cd.teamIndex == 0 || cd.teamIndex == 1))
            {
                cachedPlayers.Add(pm);
            }
        }
    }

    private ClassData GetCachedClassData(PlayerManager pm)
    {
        if (pm == null || pm.currentCharacter == null) return null;

        if (!classDataCache.TryGetValue(pm, out ClassData cd) || cd == null)
        {
            cd = pm.currentCharacter.GetComponent<ClassData>();
            classDataCache[pm] = cd;
        }
        return cd;
    }
}
