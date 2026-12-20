using Mirror;
using UnityEngine;

public class PlayerManager : NetworkBehaviour
{
    [SyncVar]
    public string playerName;
    //[SyncVar(hook = nameof(OnKillsChanged))]
    [SyncVar]  public int kills = 0;

    //[SyncVar(hook = nameof(OnDeathsChanged))]
    [SyncVar]  public int deaths = 0;

    [SyncVar]  public int score = 0;

    [SyncVar]
    public float ping; // Для пинга

    [SyncVar]
    public int teamIndex = 2; // Для пинга

    [SyncVar]
    public GameObject currentCharacter; // Ссылка на текущий объект персонажа (опционально)

    void Update()
    {
        if (isClient)
        {
            // Пинг в миллисекундах
            ping = (float)NetworkTime.rtt * 1000;
           // Debug.Log($"Текущий пинг: {ping} мс");
        }

        ping = (float)NetworkTime.rtt * 1000;
        //Debug.Log($"Текущий пинг: {ping} мс");
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        playerName = "Player_" + connectionToClient.connectionId;

        currentCharacter = FindPlayerManagerForConnection(connectionToClient);

        Debug.Log($"PlayerManager created for {playerName}");
    }

    private GameObject FindPlayerManagerForConnection(NetworkConnectionToClient conn)
    {
        foreach (var obj in FindObjectsOfType<ClassData>())
        {
            if (obj.connectionToClient == conn)
                return obj.gameObject;
        }
        return null;
    }

    [Command]
    public void CmdSetCurrentCharacter(GameObject characterGameObject)
    {
        // Важно: Проверьте, что characterGameObject является допустимым сетевым объектом
        // и принадлежит тому же клиенту, что и этот PlayerManager.
        if (characterGameObject != null && characterGameObject.GetComponent<NetworkIdentity>().connectionToClient == connectionToClient)
        {
            currentCharacter = characterGameObject;
            teamIndex = currentCharacter.GetComponent<ClassData>().teamIndex;
            Debug.Log($"Server: PlayerManager для {playerName} установил currentCharacter в {characterGameObject.name}");
        }
        else
        {
            Debug.LogWarning($"Server: Попытка установить currentCharacter для {playerName} с неверным или не принадлежащим объектом: {characterGameObject}");
        }
    }


    [Command]
    public void CmdAddKill()
    {
        kills++;
    }

    [Command]
    public void CmdAddDeath()
    {
        deaths++;
    }

    [Command]
    public void CmdUpdatePing(float newPing)
    {
        ping = newPing;
    }

    /*private void OnKillsChanged(int oldKills, int newKills)
    {
        if (ScoreboardManager.Instance != null)
            ScoreboardManager.Instance.UpdateScoreboard();
    }

    private void OnDeathsChanged(int oldDeaths, int newDeaths)
    {
        if (ScoreboardManager.Instance != null)
            ScoreboardManager.Instance.UpdateScoreboard();
    }*/
}