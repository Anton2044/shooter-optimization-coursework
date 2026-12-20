using UnityEngine;
using TMPro; // Обязательно используй TextMeshPro, обычный Text устарел
using UnityEngine.UI;

public class UI_GameManager : MonoBehaviour
{
    public static UI_GameManager Instance;

    [Header("Panels (Screens)")]
    public Canvas MainCanvas;        // Прицел, ХП, Патроны
    public GameObject HUDPanel;        // Прицел, ХП, Патроны
    public GameObject DeployPanel;     // Меню выбора оружия и спавна
    public GameObject DraftPanel;      // Карточки перков
    public GameObject EndScreenPanel;  // Финальная таблица
    public GameObject WarmupPanel;     // Надпись "Ожидание игроков"

    [Header("HUD Elements")]
    public TextMeshProUGUI TimerText;
    public TextMeshProUGUI RoundText;
    public TextMeshProUGUI StateText;  // Надпись по центру ("DRAFT PHASE", "OVERTIME")

    [Header("Settings")]
    public Color normalTimeColor = Color.white;
    public Color criticalTimeColor = Color.red;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // --- ОБНОВЛЕНИЕ ЗНАЧЕНИЙ (Вызывается из GameManager Hooks) ---

    public void UpdateTimer(float timeInSeconds)
    {
        // 1. Форматируем секунды в MM:SS
        // Mathf.CeilToInt - чтобы таймер не показывал 00:00, когда там еще 0.9 сек
        int totalSeconds = Mathf.CeilToInt(timeInSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        TimerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);

        // 2. Визуальный эффект, если времени мало (меньше 10 сек)
        if (totalSeconds <= 10)
        {
            TimerText.color = criticalTimeColor;
            // Тут можно добавить звук "Тик-так", если его еще нет
        }
        else
        {
            TimerText.color = normalTimeColor;
        }
    }

    public void UpdateRound(int currentRound, int maxRounds)
    {
        RoundText.text = $"ROUND {currentRound} / {maxRounds}";
    }

    // --- УПРАВЛЕНИЕ ЭКРАНАМИ ---

    public void ShowDeployScreen(bool show)
    {
        DeployPanel.SetActive(show);

        // Если открыто меню - скрываем HUD и включаем курсор
        HUDPanel.SetActive(!show);
    }

    public void ShowDraftScreen(bool show)
    {
        DraftPanel.SetActive(show);

        if (show)
        {
            StateText.text = "SYSTEM UPDATE // CHOOSE UPGRADE";
            StateText.gameObject.SetActive(true);

            // Включаем курсор для выбора карт
        }
        else
        {
            StateText.gameObject.SetActive(false);
        }
    }

    public void ShowEndScreen(bool show)
    {
        EndScreenPanel.SetActive(show);
        HUDPanel.SetActive(!show);

        if (show)
        {
            StateText.text = "MATCH COMPLETED";
        }
    }

    // Метод для обновления надписи статуса (например "Warmup")
    public void SetStatusText(string text)
    {
        StateText.text = text;
        StateText.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }
}