using Mirror;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ScoreboardManager : MonoBehaviour
{
    public static ScoreboardManager Instance { get; private set; }
    public bool end_of_round;
    public PlayerManager[] players;
    public GameObject scoreboardPanel; // UI панель
    public Text firstTeamPoints; // UI панель
    public Text secondTeamPoints; // UI панель
    public VerticalLayoutGroup verticalLayoutGroup_FirstTeam;
    public VerticalLayoutGroup verticalLayoutGroup_SecondTeam;
    public Scoreboard_PlayerSlot Scoreboard_PlayerSlot_Default;
    public CanvasGroup canvasGroup; // Для управления прозрачностью

    private bool isShowing = false; // Флаг, показывается ли scoreboard
    public float fadeDuration = 0.5f; // Длительность анимации (0.5 секунды)
    private float fadeTimer = 0f; // Текущее время анимации
    private float targetAlpha = 0f; // Целевая прозрачность (0 - скрыт, 1 - виден)

    private void Awake()
    {
        // Проверка на дубликат
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // Уничтожаем новый экземпляр
            return;
        }

        // Если это первый экземпляр, сохраняем его
        Instance = this;
        DontDestroyOnLoad(gameObject);

        //DontDestroyOnLoad(gameObject);
        // Получаем или добавляем CanvasGroup к scoreboardPanel

        // Изначально скрыт
        isShowing = false;
        targetAlpha = 0f;
        fadeTimer = 0f;
        canvasGroup.alpha = 0f;
        scoreboardPanel.SetActive(true); // Панель активна, но невидима
    }

    private void Update()
    {
        if (!end_of_round)
        {
            if (Input.GetKey(KeyCode.Tab))
            {
                isShowing = true;
                targetAlpha = 1f;
                fadeTimer = 0f;
            }
            else
            {
                isShowing = false;
                targetAlpha = 0f;
                fadeTimer = 0f;
            }

            // Плавное изменение прозрачности
            if (fadeTimer < fadeDuration)
            {
                fadeTimer += Time.deltaTime;
                float t = fadeTimer / fadeDuration;
                canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, t);

                // Блокируем взаимодействие, если панель не полностью видима
                canvasGroup.blocksRaycasts = canvasGroup.alpha > 0.1f;
                canvasGroup.interactable = canvasGroup.alpha > 0.1f;
            }
        }
        else
        {
            isShowing = true;
            targetAlpha = 1f;
            fadeTimer = 0f;

            fadeTimer += Time.deltaTime;
            float t = fadeTimer / fadeDuration;
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, t);

            // Блокируем взаимодействие, если панель не полностью видима
            canvasGroup.blocksRaycasts = canvasGroup.alpha > 0.1f;
            canvasGroup.interactable = canvasGroup.alpha > 0.1f;
        }
        UpdateScoreboard(); // Обновляем данные при показе
    }

    public void DisableUI()
    {
        canvasGroup.alpha = 0;
    }

    public void UpdateScoreboard()
    {
        //if (!NetworkClient.isConnected) return;
        //firstTeamPoints.text = GameManager.Instance.firstTeamScore.ToString();
        //secondTeamPoints.text = GameManager.Instance.secondTeamScore.ToString();
        foreach (Transform child in verticalLayoutGroup_FirstTeam.transform)
        {
            Destroy(child.gameObject);
        }

        foreach (Transform child in verticalLayoutGroup_SecondTeam.transform)
        {
            Destroy(child.gameObject);
        }

        PlayerManager[] players = FindObjectsOfType<PlayerManager>();

        List<PlayerManager> playerManagers_firstTeam = new List<PlayerManager>();
        List<PlayerManager> playerManagers_secondTeam = new List<PlayerManager>();

        foreach (var player in players)
        {
            if (player.currentCharacter.GetComponent<ClassData>().teamIndex == 0)
            {
                playerManagers_firstTeam.Add(player);
            }
            if (player.currentCharacter.GetComponent<ClassData>().teamIndex == 1)
            {
                playerManagers_secondTeam.Add(player);
            }
        }

        playerManagers_firstTeam.Sort((a, b) => b.score.CompareTo(a.score)); // По возрастанию
        playerManagers_secondTeam.Sort((a, b) => b.score.CompareTo(a.score)); // По возрастанию

        int rank = 1;

        foreach (var i in playerManagers_firstTeam)
        {
            Scoreboard_PlayerSlot scoreboard_PlayerSlot = Instantiate(Scoreboard_PlayerSlot_Default, verticalLayoutGroup_FirstTeam.transform);
            scoreboard_PlayerSlot.Rank.text = rank.ToString();
            scoreboard_PlayerSlot.Name.text = i.playerName.ToString();
            scoreboard_PlayerSlot.Kills.text = i.kills.ToString();
            scoreboard_PlayerSlot.Deaths.text = i.deaths.ToString();
            scoreboard_PlayerSlot.Ping.text = i.ping.ToString();
            scoreboard_PlayerSlot.Score.text = i.score.ToString();

            // Подсветка для локального игрока
            if (i.currentCharacter.GetComponent<ClassData>().isLocalPlayer)
            {
                scoreboard_PlayerSlot.Image_filler.color = new Color(0, 0.55f, 0, 0.7f); // Устанавливаем зеленый фон
            }

            rank++;
        }

        rank = 1;

        foreach (var i in playerManagers_secondTeam)
        {
            Scoreboard_PlayerSlot scoreboard_PlayerSlot = Instantiate(Scoreboard_PlayerSlot_Default, verticalLayoutGroup_SecondTeam.transform);
            scoreboard_PlayerSlot.Rank.text = rank.ToString();
            scoreboard_PlayerSlot.Name.text = i.playerName.ToString();
            scoreboard_PlayerSlot.Kills.text = i.kills.ToString();
            scoreboard_PlayerSlot.Deaths.text = i.deaths.ToString();
            scoreboard_PlayerSlot.Ping.text = i.ping.ToString();
            scoreboard_PlayerSlot.Score.text = i.score.ToString();

            if (i.currentCharacter.GetComponent<ClassData>().isLocalPlayer)
            {
                scoreboard_PlayerSlot.Image_filler.color = new Color(0, 0.55f, 0, 0.7f); // Устанавливаем зеленый фон
            }

            rank++;
        }
    }
}
