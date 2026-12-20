using Mirror;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TeamManager : NetworkBehaviour
{
    [SerializeField] public PlayerModel[] teamSkins; // Массив мешей для каждой команды
    [SerializeField] public Sprite[] teamIcons; // Массив мешей для каждой команды
    public SyncList<NetworkIdentity> allPlayers = new SyncList<NetworkIdentity>();
    public SyncList<NetworkIdentity> team1Players = new SyncList<NetworkIdentity>();
    public SyncList<NetworkIdentity> team2Players = new SyncList<NetworkIdentity>();

    // Статическая переменная для синглтона
    public static TeamManager Instance { get; private set; }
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
    }

    // Опционально: Добавьте OnDestroy, чтобы очистить instance при уничтожении (на всякий случай)
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    [Command(requiresAuthority = false)]// Эта команда вызывается на объекте игрока и выполняется на сервере
    public void AssignTeamOnServer(NetworkIdentity playerIdentity)
    {
        //Получаем компонент Player из NetworkIdentity
        ClassData playerData = playerIdentity.GetComponent<ClassData>();

        if (playerData == null)
        {
            Debug.LogError("Player Component не найден на сервере!");
            return;
        }

        // Проверяем, есть ли игрок уже в какой-то команде
        if (team1Players.Contains(playerIdentity) || team2Players.Contains(playerIdentity))
        {
            Debug.Log($"Игрок {playerIdentity.netId} уже в команде, пропускаем назначение.");
            return; // Команда уже назначена, выходим
        }

        int teamIndex = 0;
        if (playerData.teamIndex == 2)
        {
            Debug.Log("Смена команды");
            //playerData.className = className;
            //playerData.mainWeaponPath = mainWeaponPath;
            //playerData.secondWeaponPath = secondWeaponPath;
            // Добавляем игрока в общий списокИ 
            allPlayers.Add(playerIdentity);

            teamIndex = DetermineTeamIndex(); // Функция для определения команды (см. ниже)

            // Добавляем игрока в список соответствующей команды
            if (teamIndex == 0)
            {
                team1Players.Add(playerIdentity);
            }
            else if (teamIndex == 1)
            {
                team2Players.Add(playerIdentity);
            }

            playerData.teamIndex = teamIndex;
        }
        RpcChangeTeamImage(playerIdentity, teamIndex);
    }

    public void RpcSetLocalPlayerTeamIndex(NetworkIdentity playerNetId)
    {
        // Находим PlayerScript на клиенте по NetworkIdentity
        //  Ищем ClassData локального игрока в списке всех игроков.
        int teamIndex = -1;
        foreach (var playerData in allPlayers)
        {
            //  Проверяем, принадлежит ли ClassData локальному клиенту.
            if (playerData != null && playerData.GetComponent<NetworkIdentity>() != null && playerData.GetComponent<NetworkIdentity>().isLocalPlayer)
            {
                teamIndex = playerData.GetComponent<ClassData>().teamIndex;
                break; // Нашли локального игрока, можно выйти из цикла
            }
        }

        PlayerScript playerScript = playerNetId.GetComponent<PlayerScript>();
        if (playerScript != null)
        {
            // Сохраняем teamIndex в PlayerScript (или где вам нужно)
            playerScript.localPlayerTeamIndex = teamIndex;
            //playerScript.OnLocalPlayerTeamIndexReceived(); // Вызываем метод, когда teamIndex получен
        }
        else
        {
            Debug.LogError("RpcSetLocalPlayerTeamIndex: PlayerScript not found!");
        }
    }
    [ClientRpc] // Добавляем RequireOwnership = false
    public void RpcChangeTeamImage(NetworkIdentity player, int teamIndex)
    {
        player.GetComponent<TeamIcon>().iconImage.sprite = teamIcons[teamIndex];
    }

    public void RpcChangePlayerSkin(NetworkIdentity player, int teamIndex, string className, string weaponPath)
    {
        PlayerScript playerScript = player.GetComponent<PlayerScript>();
        foreach (PlayerModel playerModel in teamSkins)
        {
            if (playerModel.name == "OON Player Model " + className && teamIndex == 0)
            {
                playerScript.ChangeBodySkin(playerModel.body);
                playerScript.ChangeHandsSkin(playerModel.hands);
                break;
            }

            if (playerModel.name == "Phoenix Player Model " + className && teamIndex == 1)
            {
                playerScript.ChangeBodySkin(playerModel.body);
                playerScript.ChangeHandsSkin(playerModel.hands);
                break;
            }
        }
    }


    private int DetermineTeamIndex()
    {
        // Простая логика балансировки: выбираем команду с меньшим количеством игроков
        if (team1Players.Count <= team2Players.Count)
        {
            //Debug.Log(team1Players.Count);
            //Debug.Log(team2Players.Count);
            return 0; // Команда 1
        }
        else
        {
            //Debug.Log(team1Players.Count);
            //Debug.Log(team2Players.Count);
            return 1; // Команда 2
        }

        //  Более сложная логика может учитывать MMR, рейтинг и т.д.
    }

    // ... другие функции ... (CmdRequestTeam, RpcUpdateTeam - см. предыдущий ответ)

    // Дополнительно: функция для удаления игрока из списков при отключении
    public void RemovePlayer(NetworkIdentity player)
    {
        allPlayers.Remove(player);
        team1Players.Remove(player);
        team2Players.Remove(player);
    }

    public void ReplacePlayerByNetId(uint oldNetId, NetworkIdentity newPlayerNetId)
    {
        if (newPlayerNetId == null)
        {
            Debug.LogError("ReplacePlayerByNetId: newPlayerNetId is null!");
            return;
        }

        int index = allPlayers.FindIndex(player => player != null && player.netId == oldNetId);
        if (index != -1)
        {
            Debug.Log($"ReplacePlayerByNetId: Заменяем в allPlayers: {oldNetId} -> {newPlayerNetId.netId}");
            allPlayers[index] = newPlayerNetId;
        }

        index = team1Players.FindIndex(player => player != null && player.netId == oldNetId);
        if (index != -1)
        {
            Debug.Log($"ReplacePlayerByNetId: Заменяем в team1Players: {oldNetId} -> {newPlayerNetId.netId}");
            team1Players[index] = newPlayerNetId;
        }

        index = team2Players.FindIndex(player => player != null && player.netId == oldNetId);
        if (index != -1)
        {
            Debug.Log($"ReplacePlayerByNetId: Заменяем в team2Players: {oldNetId} -> {newPlayerNetId.netId}");
            team2Players[index] = newPlayerNetId;
        }
    }

    [ClientRpc]
    private void RpcDestroyOldPlayer(NetworkIdentity oldPlayer)
    {
        Debug.Log("RpcDestroyOldPlayer вызван на клиенте!");
        if (oldPlayer != null && oldPlayer.gameObject != null)
        {
            Debug.Log($"Уничтожаем объект на клиенте: {oldPlayer.gameObject.name}");
            Destroy(oldPlayer.gameObject); // Уничтожаем локально на клиенте
        }
        else
        {
            Debug.LogError("oldPlayer или oldPlayer.gameObject равен null на клиенте!");
        }
    }
}
