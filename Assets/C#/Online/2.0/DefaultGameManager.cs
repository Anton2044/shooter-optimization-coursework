using Mirror;
using UnityEngine;

public class DefaultGameManager : NetworkBehaviour
{
    public static DefaultGameManager Instance;

    [Header("Round Settings")]
    public int totalRounds = 6;
    public float roundDuration = 120f;
    public float draftDuration = 15f;

    [SyncVar] public int currentRound = 1;
    [SyncVar] public float timer;
    [SyncVar] public string matchState = "Warmup"; // Warmup, Fighting, Draft, End

    private void Awake() { Instance = this; }

    public override void OnStartServer()
    {
        StartRound();
    }

    [Server]
    void StartRound()
    {
        matchState = "Fighting";
        timer = roundDuration;
        // Тут можно зареспавнить лут на карте
    }

    [Server]
    void Update()
    {
        if (timer > 0)
        {
            timer -= Time.deltaTime;
            if (timer <= 0)
            {
                OnTimerEnd();
            }
        }
    }

    void OnTimerEnd()
    {
        if (matchState == "Fighting")
        {
            // Конец раунда -> Переход к Драфту
            matchState = "Draft";
            timer = draftDuration;
            // Тут нужно показать всем меню драфта
            RpcStartDraft();
        }
        else if (matchState == "Draft")
        {
            // Конец драфта -> Новый раунд
            currentRound++;
            if (currentRound > totalRounds)
            {
                //EndMatch();
            }
            else
            {
                StartRound();
            }
        }
    }

    [ClientRpc]
    void RpcStartDraft()
    {
        // Показать UI драфта на клиентах
    }

    // Логика спавна
    public Transform[] spawnPoints;

    public Transform GetSpawnPoint()
    {
        // Простейшая логика: случайная точка
        return spawnPoints[Random.Range(0, spawnPoints.Length)];
    }

    public bool CanSpawn()
    {
        // Спавниться можно только в фазе боя (или в разминке)
        return matchState == "Fighting" || matchState == "Warmup";
    }
}
