using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay.Models;
using Unity.Services.Relay;
using Unity.Networking.Transport.Relay;
using Mirror;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System;

public class TestRelay : NetworkBehaviour
{
    [SerializeField] public string joinCode;
    [SerializeField] public Canvas canvasRelay;
    [SerializeField] public GameObject createRelayButton;
    [SerializeField] public GameObject joinRelayButton;
    [SerializeField] public InputField inputField;
    [SerializeField] public InputField userName;
    [SerializeField] public Text joinCodeText;
    [SerializeField] public string apiUrl = "https://localhost:7261/api/Player/GetOrCreatePlayer/"; // Замените на URL вашего API
    [SerializeField] public NetworkManager networkManager;
    public Transform place1;
    public Transform place2;
    public Transform place3;
    public Player currentPlayer;

    public List<Player> players = new List<Player>();
    public Dictionary<NetworkConnection, string> playerUuids = new Dictionary<NetworkConnection, string>();
    private async void Start()
    {
        await UnityServices.InitializeAsync();

        AuthenticationService.Instance.SignedIn += () =>
        {
            Debug.Log("Signed in " + AuthenticationService.Instance.PlayerId);
        };

        await AuthenticationService.Instance.SignInAnonymouslyAsync();

        // Optional: Set up UI events for buttons
        createRelayButton.GetComponent<Button>().onClick.AddListener(CreateRelay);
        joinRelayButton.GetComponent<Button>().onClick.AddListener(() => JoinRelay(inputField.text));
    }

    public async void CreateRelay()
    {
        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(20);
            joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            Debug.Log("Join Code: " + joinCode);


            canvasRelay.gameObject.SetActive(false);
            networkManager.StartHost();
        }
        catch (RelayServiceException e)
        {
            Debug.LogError("RelayServiceException: " + e);
        }
    }

    public async void JoinRelay(string joinCode)
    {
        try
        {
            Debug.Log("Joining Relay with " + joinCode);

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            canvasRelay.gameObject.SetActive(false);
            networkManager.StartClient();
        }
        catch (RelayServiceException e)
        {
            Debug.LogError("RelayServiceException: " + e);
        }
    }


    /*
    public override void OnStartServer()
    {
        base.OnStartServer();
        NetworkServer.RegisterHandler<PlayerConnectionMessage>(OnPlayerConnected);
    }

    // Создаем класс для сообщения о подключении игрока
    public class PlayerConnectionMessage : MessageBase { }

    // Обработчик подключения игрока
    private void OnPlayerConnected(NetworkConnection conn, PlayerConnectionMessage msg)
    {
        string playerUuid = Guid.NewGuid().ToString();
        playerUuids.Add(conn, playerUuid);

        TargetSetPlayerUuid(conn, playerUuid);
        TargetRequestUsername(conn);
    }

    [TargetRpc]
    void TargetRequestUsername(NetworkConnection target)
    {
        CmdSendUsername(AuthenticationService.Instance.PlayerId);
    }

    [Command(requiresAuthority = false)]
    void CmdSendUsername(string username)
    {
        string playerUuid = playerUuids[connectionToClient];
        RegisterPlayerInDatabase(playerUuid, username);
    }

    [TargetRpc]
    private void TargetSetPlayerUuid(NetworkConnection target, string uuid)
    {
        Debug.Log($"UUID получен с сервера: {uuid}");
        // Здесь на клиенте можно использовать uuid для дальнейшей работы
    }

    [Server]
    public void RegisterPlayerInDatabase(string playerUuid, string username)
    {
        StartCoroutine(RegisterPlayerInDatabaseCoroutine(playerUuid, username));
    }

    IEnumerator RegisterPlayerInDatabaseCoroutine(string playerUuid, string username)
    {
        Player player = new Player { Username = username, PlayerUuid = playerUuid };
        string json = JsonUtility.ToJson(player);
        string url = apiUrl + "CreatePlayer"; // Endpoint в вашем API

        using (UnityWebRequest request = UnityWebRequest.Post(url, json))
        {
            request.SetRequestHeader("Content-Type", "application/json");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Ошибка сохранения данных: " + request.error);
            }
            else
            {
                Debug.Log("Данные игрока сохранены в базе данных.");
            }
        }
    }

    // Метод для обновления убийств и смертей локального игрока
    public void UpdatePlayerStats(int kills, int deaths)
    {
        // Находим локального игрока в списке
        Player localPlayer = players.Find(p => p.Username == AuthenticationService.Instance.PlayerId); // Или другой способ идентификации

        if (localPlayer != null)
        {
            localPlayer.Kills = kills;
            localPlayer.Deaths = deaths;

            // Отправляем обновленные данные на сервер
            CmdUpdatePlayerStats(localPlayer);
        }
        else
        {
            Debug.LogError("Локальный игрок не найден в списке!");
        }
    }

    // Команда для обновления статистики игрока на сервере
    [Command(requiresAuthority = false)] // false - чтобы любой клиент мог вызвать
    private void CmdUpdatePlayerStats(Player updatedPlayer)
    {
        // Обновляем данные на сервере (в списке players)
        Player serverPlayer = players.Find(p => p.Id == updatedPlayer.Id);

        if (serverPlayer != null)
        {
            serverPlayer.Kills = updatedPlayer.Kills;
            serverPlayer.Deaths = updatedPlayer.Deaths;

            // Сохраняем обновленные данные в базе данных
            StartCoroutine(SavePlayerStats(serverPlayer));
        }
        else
        {
            Debug.LogWarning("Игрок не найден на сервере для обновления статистики!"); // Возможная ситуация, если игрок отключился до прихода команды на сервер
        }

        //  Если нужно обновить данные на всех клиентах
        RpcUpdatePlayerStats(updatedPlayer);
    }


    // RPC для обновления статистики игрока на всех клиентах
    [ClientRpc]
    private void RpcUpdatePlayerStats(Player updatedPlayer)
    {
        // Обновляем данные на клиенте
        Player clientPlayer = players.Find(p => p.Id == updatedPlayer.Id);

        if (clientPlayer != null)
        {
            clientPlayer.Kills = updatedPlayer.Kills;
            clientPlayer.Deaths = updatedPlayer.Deaths;
        }
        else
        {
            Debug.LogWarning("Игрок не найден на клиенте для обновления статистики!"); // Возможно, игрок еще не присоединился
        }
    }


    // Корутина для сохранения данных игрока в базе данных
    IEnumerator SavePlayerStats(Player player)
    {
        string json = JsonUtility.ToJson(player);
        string url = apiUrl + "UpdatePlayer"; // Новый endpoint в вашем API

        using (UnityWebRequest request = UnityWebRequest.Post(url, json))
        {
            request.SetRequestHeader("Content-Type", "application/json");
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Ошибка сохранения данных: " + request.error);
            }
            else
            {
                Debug.Log("Данные игрока сохранены в базе данных.");
            }
        }
    }
    */
}