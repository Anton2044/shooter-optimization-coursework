using UnityEngine;
using Mirror;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

public class PlayerSpawner : NetworkBehaviour
{
    // Ссылка на NetworkManager
    private NetworkManager networkManager;
    public GameObject playerPrefab;
    public Camera camera;
    public ClassSelection classSelection;
    public AudioListener listener;
    public Canvas canvas;
    public SpawnPointTarget spawnPoint;
    public List<PlayerUI> playerUI;
    public NetworkConnectionToClient conn;
    private int currentSpawnPoint = 0;
    public GameObject gameObjectCa;
    public TeamManager teamManager;

    public PlayerParameters PlayerParameters_Assault;
    public PlayerParameters PlayerParameters_Medic;
    public PlayerParameters PlayerParameters_Support;

    public List<string> possibleNames = new List<string>() {
        // Военные ранги и специальности
        "Private", "Corporal", "Sergeant", "Lieutenant", "Captain", "Major",
        "Gunner", "Sniper", "Medic", "Scout", "Demolitions", "Engineer",

        // Военная техника и оружие
        "Tanker", "Pilot", "Bomber", "Rifleman", "Operator",

        // Тактические термины
        "Ghost", "Shadow", "Viper", "Reaper", "Hunter", "Stalker", "Specter", "Phantom", "Wraith",
        "Breacher", "Defender", "Enforcer", "Sentinel", "Vanguard",

        // Общие военные термины
        "Soldier", "Trooper", "Marine", "Ranger", "Commando",

        // Случайные слова, подходящие для шутера
        "Titan", "Colossus", "Nova", "Omega", "Phoenix", "Inferno", "Blaster", "Raider", "Bandit",
        "Nomad", "Renegade", "Ronin", "Samurai", "Ninja", "Warrior", "Gladiator", "Berserker",

        // Более приземленные имена
        "Ace", "Lucky", "Blade", "Steel", "Iron", "Grim", "Whisper", "Silent", "DeadEye", "Sly",
        "Quick", "Flash", "Bullet", "Hammer", "Anvil", "Stone", "Brick", "Clay", "Dust", "Rust", "Echo"

    };

    public override void OnStartLocalPlayer()
    {
        NetworkConnectionToClient conn = gameObject.GetComponent<NetworkIdentity>().connectionToClient;
        EnableLocalUI();
        CmdTellServerImReady();
        //CameraSetter();
        if (isLocalPlayer)
        {
            gameObject.transform.position = GameObject.Find("Camera_Template").transform.position;
            gameObject.transform.rotation = GameObject.Find("Camera_Template").transform.rotation;

            //NetworkMusicManager.Instance.StartDeployMusic();
            //NetworkAmbientSystem.Instance.StartDeployMusic();
        }

        if (isLocalPlayer)
        {
            camera.depth = 2;
        }
        else
        {
            camera.depth = 0;
        }

        //PlayerManager playerManager = FindPlayerManagerForConnection(conn);
        //playerManager.teamIndex = classSelection.classData.teamIndex;
        //playerManager.CmdSetCurrentCharacter(this.gameObject);
    }
    public override void OnStartClient()
    {
        teamManager = FindObjectOfType<TeamManager>();
        if (gameObject.name[0] == 'P')
        {
            //gameObject.name = possibleNames[Random.Range(0, possibleNames.Count - 1)];
            //gameObject.name = GameObject.FindGameObjectWithTag("Network").GetComponent<HamachiHUD>().username.text;
        }

        CmdRequestTeam(classSelection.classData.className);

        /*List<PlayerManager> playerManagers = new List<PlayerManager>();

        foreach (var obj in FindObjectsOfType<PlayerManager>())
        {
            playerManagers.Add(obj);
        }*/


        //PlayerManager playerManager = FindPlayerManagerForConnection(conn);
        //playerManager.CmdSetCurrentCharacter(this.gameObject);
    }
    private void Update()
    {
        //PlayerManager playerManager = FindPlayerManagerForConnection(conn);
        //playerManager.teamIndex = classSelection.classData.teamIndex;
        //playerManager.CmdSetCurrentCharacter(this.gameObject);
    }

    private void CmdRequestTeam(string className)
    {
        teamManager.AssignTeamOnServer(netIdentity);
    }

    //private void Update()
    //{
        //canvas.sortingOrder = -1;
        //canvas.sortingOrder = 0;
        //if (Input.GetKeyDown(KeyCode.K))
        //{
        //    CmdSpawnPlayer();
        //}
        //CameraSetter();
    //}

    [Command]
    void CmdTellServerImReady()
    {
        Debug.Log("Server Received Client Command");
    }

    [Command(requiresAuthority = false)]
    public void CmdSpawnPlayer()
    {
        if (gameObject == null)
        {
            Debug.LogError("CmdSpawnPlayer: gameObject is null!");
            return;
        }

        NetworkIdentity oldPlayerNetId = gameObject.GetComponent<NetworkIdentity>();
        if (oldPlayerNetId == null)
        {
            Debug.LogError("CmdSpawnPlayer: oldPlayerNetId is null!");
            return;
        }

        NetworkConnectionToClient conn = oldPlayerNetId.connectionToClient;
        if (conn == null)
        {
            Debug.LogError("CmdSpawnPlayer: connectionToClient is null!");
            return;
        }

        PlayerManager playerManager = FindPlayerManagerForConnection(conn);
        if (playerManager == null)
        {
            Debug.LogError("CmdSpawnPlayer: PlayerManager not found for connection!");
            return;
        }

        GameObject player = Instantiate(playerPrefab, spawnPoint.spawnTarget.transform.position, Quaternion.identity);
        if (player == null)
        {
            Debug.LogError("CmdSpawnPlayer: Failed to instantiate playerPrefab!");
            return;
        }

        PlayerScript newPlayerScript = player.GetComponent<PlayerScript>();

        if (newPlayerScript == null || newPlayerScript.classData == null)
        {
            Debug.LogError("CmdSpawnPlayer: newPlayerScript or classData is null!");
            return;
        }

        if (classSelection == null || classSelection.classData == null)
        {
            Debug.LogError("CmdSpawnPlayer: classSelection or classSelection.classData is null!");
            return;
        }

        newPlayerScript.spawnPointTarget = spawnPoint;

        ClassData newPlayerClassData = newPlayerScript.classData;
        newPlayerClassData.className = classSelection.classData.className;
        newPlayerClassData.mainWeaponPath = classSelection.classData.mainWeaponPath;
        newPlayerClassData.secondWeaponPath = classSelection.classData.secondWeaponPath;
        newPlayerClassData.classGadgetPath = classSelection.classData.classGadgetPath;
        newPlayerClassData.granatePath = classSelection.classData.granatePath;
        newPlayerClassData.teamIndex = classSelection.classData.teamIndex;

        player.name = gameObject.name;

        uint oldNetId = oldPlayerNetId.netId; // Кэшируем netId

        NetworkServer.ReplacePlayerForConnection(conn, player, true);

        NetworkIdentity newPlayerNetId = player.GetComponent<NetworkIdentity>();
        if (newPlayerNetId == null)
        {
            Debug.LogError("CmdSpawnPlayer: NetworkIdentity не найден на созданном игроке!");
            return;
        }

        playerManager.currentCharacter = player;

        RpcSetPlayerData(newPlayerNetId, classSelection.classData.className, classSelection.classData.mainWeaponPath,
            classSelection.classData.secondWeaponPath, classSelection.classData.classGadgetPath, classSelection.classData.teamIndex);

        if (isServer)
        {
            if (teamManager == null)
            {
                Debug.LogError("CmdSpawnPlayer: teamManager is null!");
            }
            else
            {
                Debug.Log($"CmdSpawnPlayer: Вызываем ReplacePlayerByNetId с oldNetId={oldNetId}, newNetId={newPlayerNetId.netId}");
                teamManager.ReplacePlayerByNetId(oldNetId, newPlayerNetId);
            }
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

    [ClientRpc]
    public void RpcSetPlayerData(NetworkIdentity playerNetId, string className, string mainWeaponPath, string secondWeaponPath, string classGadgetPath, int teamIndex)
    {
        // Получаем PlayerScript
        PlayerScript playerScript = playerNetId.GetComponent<PlayerScript>();

        // Присваиваем данные класса
        if (playerScript != null)
        {
            playerScript.classData.className = className;
            playerScript.classData.mainWeaponPath = mainWeaponPath;
            playerScript.classData.secondWeaponPath = secondWeaponPath;
            playerScript.classData.classGadgetPath = classGadgetPath;
            playerScript.classData.teamIndex = teamIndex;
            playerScript.gameObject.name = gameObject.name;

        }
        else
        {
            Debug.LogError("PlayerScript не найден на созданном игроке!");
        }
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