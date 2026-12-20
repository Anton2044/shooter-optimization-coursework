using Mirror;
using System.Collections.Generic;
using UnityEngine;

public class BaseNetworkPlayer : NetworkBehaviour
{
    // Ссылка на NetworkManager
    private NetworkManager networkManager;
    public GameObject playerPrefab;
    public ClassSelection classSelection;
    public Camera camera;
    public AudioListener listener;
    public Canvas canvas;
    //public SpawnPointTarget spawnPoint;
    public List<PlayerUI> playerUI;
    public NetworkConnectionToClient conn;
    private int currentSpawnPoint = 0;
    public GameObject gameObjectCam;

    public override void OnStartClient()
    {
        if (isLocalPlayer)
        {
            NetworkConnectionToClient conn = gameObject.GetComponent<NetworkIdentity>().connectionToClient;

            gameObject.name = PlayerNickname.Instance.username.text;
            PlayerNickname.Instance.username.gameObject.SetActive(false);
            EnableLocalUI();
            CmdTellServerImReady();
            //CameraSetter();
            gameObject.transform.position = GameObject.Find("Camera_Template").transform.position;
            gameObject.transform.rotation = GameObject.Find("Camera_Template").transform.rotation;

        }
        if (isLocalPlayer)
        {
            camera.depth = 2;
        }
        else
        {
            camera.depth = 0;
        }
        //spawnPoint = GameObject.FindAnyObjectByType<SpawnPointTarget>();
    }


    private void Start()
    {
        //spawnPoint = GameObject.FindAnyObjectByType<SpawnPointTarget>();
    }

    [Command]
    void CmdTellServerImReady()
    {
        Debug.Log("Server Received Client Command");
    }

    [Command(requiresAuthority = false)]
    public void CmdSpawnPlayer()
    {
        NetworkIdentity oldPlayerNetId = gameObject.GetComponent<NetworkIdentity>();
        NetworkConnectionToClient conn = oldPlayerNetId.connectionToClient;
        PlayerManager playerManager = FindPlayerManagerForConnection(conn);

        Transform spawnPoint = SpawnPointManager.Instance.GetRandomSpawnPoint();
        GameObject player = Instantiate(playerPrefab, spawnPoint.transform.position, Quaternion.identity);

        PlayerScript newPlayerScript = player.GetComponent<PlayerScript>();
        player.gameObject.name = gameObject.name;

        //newPlayerScript.spawnPointTarget = spawnPoint;

        //newPlayerScript.classData = classSelection.classData;
        newPlayerScript.classData.mainWeaponPath = classSelection.classData.mainWeaponPath;
        newPlayerScript.classData.secondWeaponPath = classSelection.classData.secondWeaponPath;
        newPlayerScript.classData.classGadgetPath = classSelection.classData.classGadgetPath;
        newPlayerScript.classData.granatePath = classSelection.classData.granatePath;

        player.name = gameObject.name;

        uint oldNetId = oldPlayerNetId.netId; // Кэшируем netId

        NetworkServer.ReplacePlayerForConnection(conn, player, true);

        NetworkIdentity newPlayerNetId = player.GetComponent<NetworkIdentity>();

        playerManager.currentCharacter = player;

        if (classSelection.selectedButtonIndex == 0)
        {
            newPlayerScript.BaseHp = 90;
            newPlayerScript.baseWalkSpeed = 5.5f;
            newPlayerScript.baseRunSpeed = 8f;
            newPlayerScript.hp = newPlayerScript.BaseHp;
        }
        if (classSelection.selectedButtonIndex == 1)
        {
            newPlayerScript.BaseHp = 110;
            newPlayerScript.baseWalkSpeed = 4.5f;
            newPlayerScript.baseRunSpeed = 7f;
            newPlayerScript.hp = newPlayerScript.BaseHp;
        }
        if (classSelection.selectedButtonIndex == 2)
        {
            newPlayerScript.BaseHp = 130;
            newPlayerScript.baseWalkSpeed = 3.75f;
            newPlayerScript.baseRunSpeed = 6f;
            newPlayerScript.hp = newPlayerScript.BaseHp;
        }

        Debug.Log($"CmdSpawnPlayer: Уничтожаем старый объект {gameObject.name} с netId={oldNetId}");
        NetworkServer.Destroy(gameObject);
    }


    private PlayerManager FindPlayerManagerForConnection(NetworkConnectionToClient conn)
    {
        foreach (var obj in FindObjectsOfType<PlayerManager>())
        {
            if (obj.connectionToClient == conn)
                return obj;
        }
        return null;
    }


    /*[Server]
    private Transform GetNextSpawnPoint()
    {
        currentSpawnPoint = (currentSpawnPoint + 1) % 3; // Переключаемся между spawnPoints
        switch (currentSpawnPoint)
        {
            case 0:
                return spawnPoint;
            default:
                return spawnPoint; // По умолчанию возвращаем spawnPoint1
        }
    }*/

    public void RespawnPlayer(GameObject currentPlayer)
    {
        Debug.Log("RespawnPlayer called");
        NetworkConnectionToClient conn = currentPlayer.GetComponent<NetworkIdentity>().connectionToClient;
        NetworkServer.ReplacePlayerForConnection(conn, Instantiate(playerPrefab));

        // Отправить сообщение клиентам об удалении старого игрока
        NetworkServer.Destroy(currentPlayer);
        if (isServer)
        {
            Destroy(currentPlayer);
        }
    }

    private void EnableLocalUI()
    {
        foreach (var playerUI in playerUI)
        {
            playerUI.canvasGroup.alpha = 1f;
            playerUI.canvasGroup.interactable = true;
            playerUI.canvasGroup.blocksRaycasts = true;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        listener.enabled = true;
    }

    [ClientRpc]
    public void CameraSetter()
    {
        //gameObjectCam = GameObject.FindGameObjectWithTag("CameraUp");
    }

    [Command]
    public void CmdEnableUI()
    {
        //  Отправляем сообщение только локальному игроку
        //TargetEnableUI(connectionToClient);
    }

    /*public void RespawnPlayer(GameObject currentPlayer)
    {
        Debug.Log("RespawnPlayer called");

        NetworkConnectionToClient conn = currentPlayer.GetComponent<NetworkIdentity>().connectionToClient;
        NetworkServer.ReplacePlayerForConnection(conn, Instantiate(playerPrefab), false);

        // Отправить сообщение клиентам об удалении старого игрока
        NetworkServer.Destroy(currentPlayer);
        if (isServer)
        {
            Destroy(currentPlayer);
        }
    }*/
}
