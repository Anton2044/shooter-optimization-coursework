using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Состояния игры
public enum MatchState
{
    WaitingForPlayers, // <--- НОВОЕ: Ждем людей
    Warmup,     // Ожидание игроков / Разминка
    Combat,     // Бой (2 минуты)
    Draft,      // Выбор перков (15-20 секунд)
    MatchEnd    // Финальная таблица
}

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;

    [Header("Settings")]
    public int minPlayersToStart = 2; // --- NEW: Минимум игроков
    public int maxRounds = 6;
    public float combatDuration = 120f; // 2 минуты
    public float draftDuration = 20f;   // Время на выбор карт
    public float warmupDuration = 30f;  // Время перед стартом

    [Header("References")]
    public NetworkManager networkManager;
    public ScoreboardManager_Deathmatch scoreboardManager;
    public Canvas Canvas_ending;
    public Transform[] spawnPoints; // Точки спавна на карте

    [SyncVar(hook = nameof(OnStateChanged))]
    public MatchState currentState = MatchState.WaitingForPlayers; // --- NEW: Старт с ожидания

    [SyncVar(hook = nameof(OnTimerChanged))]
    public float currentTimer;

    [SyncVar(hook = nameof(OnRoundChanged))]
    public int currentRound = 0;

    // События для UI и других скриптов (чтобы не делать жесткие ссылки)
    public UnityEvent<float> EventTimerUpdated;
    public UnityEvent<int> EventRoundUpdated;
    public UnityEvent<MatchState> EventStateChanged;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public override void OnStartServer()
    {
        // При старте сервера мы сразу переходим в режим ожидания
        currentState = MatchState.WaitingForPlayers;
    }

    [ServerCallback]
    private void Update()
    {
        // Логика зависит от состояния
        switch (currentState)
        {
            case MatchState.WaitingForPlayers:
                CheckPlayersCount(); // --- NEW: Проверяем кол-во людей
                break;

            case MatchState.Warmup:
            case MatchState.Combat:
            case MatchState.Draft:
            case MatchState.MatchEnd:
                HandleTimer(); // Обычный таймер
                break;
        }
    }

    [Server]
    private void CheckPlayersCount()
    {
        int playersCount = networkManager.numPlayers; // Встроенный счетчик Mirror

        // Если игроков достаточно - начинаем Разминку
        if (playersCount >= minPlayersToStart)
        {
            StartWarmup();
        }
        else
        {
            // (Опционально) Можно обновлять таймер фейковым значением, 
            // чтобы показать в UI кол-во игроков, но лучше через статус
            // Например: currentTimer = playersCount; (Костыль, но рабочий для передачи инфы)
        }
    }
    [Server]
    private void HandleTimer()
    {
        if (currentTimer > 0)
        {
            currentTimer -= Time.deltaTime;
        }
        else
        {
            HandleStateSwitch();
        }
    }
    [Server]
    private void StartWarmup()
    {
        currentState = MatchState.Warmup;
        currentTimer = warmupDuration;
        RpcPlayMusic("Warmup"); // Можно включить тихую музыку
    }

    [Command(requiresAuthority = false)]
    private void HandleStateSwitch()
    {
        switch (currentState)
        {
            case MatchState.Warmup:
                currentRound++;
                StartRound();
                break;

            case MatchState.Combat:
                if (currentRound >= maxRounds)
                {
                    EndMatch();
                }
                else
                {
                    StartDraft();
                }
                break;

            case MatchState.Draft:
                // Если раунды кончились - конец игры, иначе - новый раунд
                if (currentRound >= maxRounds)
                {
                    EndMatch();
                }
                else
                {
                    currentRound++;
                    StartRound();
                }
                break;

            case MatchState.MatchEnd:
                RestartGame();
                break;
        }
    }

    // --- ЛОГИКА ФАЗ ---

    [Command(requiresAuthority = false)]
    private void StartRound()
    {
        currentState = MatchState.Combat;
        currentTimer = combatDuration;

        // 1. Возрождаем всех мертвых игроков
        RespawnAllPlayers();

        // 2. Включаем боевую музыку (через RPC или Hook в MusicManager)
        RpcPlayMusic("Combat");
    }

    [Server]
    private void StartDraft()
    {
        currentState = MatchState.Draft;
        currentTimer = draftDuration;

        // 1. Показываем меню драфта
        // (Логика UI сама среагирует на смену State через Hook)

        // 2. Музыка для раздумий
        RpcPlayMusic("Draft");
    }

    [Server]
    private void EndMatch()
    {
        currentState = MatchState.MatchEnd;
        currentTimer = 10f; // Даем 10 секунд посмотреть на таблицу и пофлексить
        UI_GameManager.Instance.MainCanvas.enabled = false;
        Canvas_ending.enabled = true;
        scoreboardManager.end_of_round = true;
        // Тут можно отправить RPC, чтобы показать финальный экран победы
        // Но наш UI и так среагирует на смену currentState через Hook
    }

    [Server]
    private void RestartGame()
    {
        scoreboardManager.end_of_round = false;

        //Canvas_main_info.gameObject.SetActive(false);
        Canvas_ending.gameObject.SetActive(true);

        currentRound = 1;

        string sceneToLoad = !string.IsNullOrEmpty(networkManager.onlineScene)
            ? networkManager.onlineScene
            : "Test_Rooftop";

        networkManager.ServerChangeScene(sceneToLoad);
    }

    private IEnumerator RestartMatchAfterDelay(float delay)
    {
        // Ждем 5 секунд
        yield return new WaitForSeconds(delay);


        if (networkManager != null)
        {
            networkManager.ServerChangeScene("Test_Rooftop");
        }

        //StartCoroutine(NetworkMusicManagerInstance.SoundDisable(1f));
    }

    private void RespawnAllPlayers()
    {
        foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
        {
            if (conn.identity != null)
            {
                // Ищем скрипт игрока на текущем объекте
                PlayerScript player = conn.identity.GetComponent<PlayerScript>();

                // Если игрок найден - респавним его
                if (player != null)
                {
                    player.SelfDestruct();
                }
            }
        }
    }

    // --- ПОЛЕЗНЫЕ МЕТОДЫ ---

    public Transform GetRandomSpawnPoint()
    {
        if (spawnPoints.Length == 0) return transform; // Fallback
        return spawnPoints[Random.Range(0, spawnPoints.Length)];
    }

    public bool CanSpawn()
    {
        // Спавн разрешен в Разминке и в Бою. В Драфте спавниться нельзя.
        return currentState == MatchState.Combat || currentState == MatchState.Warmup;
    }

    // --- RPC & HOOKS (Синхронизация с Клиентами) ---

    [ClientRpc]
    void RpcPlayMusic(string type)
    {
        if (NetworkMusicManager.Instance != null)
        {
            if (type == "Combat") NetworkMusicManager.Instance.StartCombatMusic();
            else if (type == "Draft") NetworkMusicManager.Instance.SoundDisable(1f); // Или трек драфта
            // ...
        }
    }

    // Хуки вызываются на клиентах при изменении переменных
    void OnTimerChanged(float oldTime, float newTime)
    {
        if (currentState == MatchState.WaitingForPlayers)
        {
            // Хак: Если мы ждем, сервер может писать в currentTimer количество игроков
            // Но лучше сделать отдельную переменную, если хочешь чистоты.
            // Для MVP просто покажем статический текст:
            if (UI_GameManager.Instance != null)
                UI_GameManager.Instance.SetStatusText("WAITING FOR PLAYERS (Need 2)");
        }
        else
        {
            // Обычный таймер
            if (UI_GameManager.Instance != null) UI_GameManager.Instance.UpdateTimer(newTime);
        }
    }

    void OnRoundChanged(int oldRound, int newRound)
    {
        EventRoundUpdated?.Invoke(newRound);
        if (UI_GameManager.Instance != null) UI_GameManager.Instance.UpdateRound(newRound, maxRounds);
    }

    void OnStateChanged(MatchState oldState, MatchState newState)
    {
        if (UI_GameManager.Instance == null) return;

        // Сбрасываем все панели при смене состояния
        UI_GameManager.Instance.ShowDraftScreen(false);
        UI_GameManager.Instance.ShowEndScreen(false);

        switch (newState)
        {
            case MatchState.WaitingForPlayers:
                UI_GameManager.Instance.SetStatusText("WAITING FOR PLAYERS...");
                UI_GameManager.Instance.ShowDeployScreen(true); // Даем выбрать оружие пока ждем
                break;

            case MatchState.Warmup:
                UI_GameManager.Instance.SetStatusText("MATCH STARTING...");
                UI_GameManager.Instance.ShowDeployScreen(true);
                break;

            case MatchState.Draft:
                UI_GameManager.Instance.ShowDraftScreen(true);
                break;

            case MatchState.Combat:
                UI_GameManager.Instance.SetStatusText(""); // Убираем надпись
                UI_GameManager.Instance.ShowDeployScreen(false); // Закрываем меню (если игрок уже заспавнен)
                break;

            case MatchState.MatchEnd:
                UI_GameManager.Instance.ShowEndScreen(true);
                break;
        }
    }
}