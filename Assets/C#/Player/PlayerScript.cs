using System;
using UnityEngine;
using UnityEngine.UI;

using System.Collections;
using Mirror;
using System.Collections.Generic;



[RequireComponent(typeof(CharacterController))]
[Serializable]
public class PlayerScript : NetworkBehaviour
{
    // =================================================================================================
    // 1. CORE & NETWORK SETUP (Базовые ссылки и настройки сети)
    // =================================================================================================
    [Header("=== CORE & NETWORK ===")]
    public GameObject playerPrefab;
    public PlayerManager playerManager;
    public SpawnPointTarget spawnPointTarget;
    public ClassData classData;
    [SerializeField] public CharacterController characterController;

    [Header("Network Identity")]
    [SyncVar(hook = nameof(OnNameChanged))] public string syncedPlayerName;
    [SyncVar] public int invisibleLayer; // Кешируем номер слоя
    [SerializeField] private string invisibleLayerName = "Invisible";
    public int localPlayerTeamIndex;
    public string CachedName { get; private set; }
    private Collider[] cachedPlayerColliders;
    // =================================================================================================
    // 2. HEALTH & STATUS (Здоровье, Смерть, Состояния)
    // =================================================================================================
    [Header("=== HEALTH & STATUS ===")]
    [SyncVar] public float BaseHp = 100;
    [SyncVar(hook = nameof(OnhpChanged))] public float hp = 100;
    [SyncVar] public bool death = false;
    public Transform playerKiller;

    [Header("Healing")]
    [SyncVar(hook = nameof(OnisHealingChanged))] public bool isHealing;
    [SyncVar] public bool isNeedToBandages = false;
    [SyncVar(hook = nameof(OnBandageCountsChanged))] public int bandageCounts = 1;
    [SerializeField] public LeftHandTargets bandage;
    [SerializeField] public LeftHandTargets ammoBag;

    [Header("Self Destruct")]
    [SyncVar] public bool selfDestructCalled = false;
    [SyncVar] private float selfDestructTimer = 5f;
    [SyncVar] private bool selfDestructOut = false;

    // =================================================================================================
    // 3. NETWORK INPUT (Синхронизация ввода с Клиента на Сервер)
    // =================================================================================================
    [Header("=== NETWORK INPUT STATE ===")]
    // Axes
    public float serverHorizInput = 0f;
    public float serverVertInput = 0f;
    [SyncVar] public float serverMouseX = 0f;
    [SyncVar] public float serverMouseY = 0f;
    [SyncVar] public int serverScrollDirection = 0;

    // Actions Flags
    [SyncVar] public bool serverIsJumping = false;
    [SyncVar(hook = nameof(serverIsCrouchingChanged))] public bool serverIsCrouching = false;
    [SyncVar(hook = nameof(serverIsSpintintChanged))] public bool serverIsSprinting = false;
    [SyncVar] public bool serverIsHealing = false;
    [SyncVar] public bool serverIsShooting = false;
    [SyncVar] public bool serverIsThrowingGranate = false;
    [SyncVar] public bool serverIsAiming = false;
    [SyncVar] public bool serverIsIteraction = false;
    [SyncVar] public bool serverIsReloading = false;
    [SyncVar] public bool serverSlideInput = false;
    [SyncVar] public bool spacebarPressed = false;
    [SyncVar] public bool serverIsBlockShooting = false;

    // Keys 1-4
    [SyncVar] public bool serverIsNumber1Pressed = false;
    [SyncVar] public bool serverIsNumber2Pressed = false;
    [SyncVar] public bool serverIsNumber3Pressed = false;
    [SyncVar] public bool serverIsNumber4Pressed = false;

    // Local Smoothing (Client Side)
    [Header("Input Smoothing (Local)")]
    [SyncVar] public Vector2 movementInput; // Возможно стоит убрать SyncVar, если это локально
    [SyncVar] public float targetX;
    [SyncVar] public float targetY;
    float smoothHorizInput = 0f;
    float smoothVertInput = 0f;
    public float smoothInputX;
    public float smoothInputY;
    [SyncVar] public float inputRecoverySpeed = 20f;

    // =================================================================================================
    // 4. MOVEMENT PHYSICS (Передвижение, Прыжки, Паркур)
    // =================================================================================================
    [Header("=== MOVEMENT PHYSICS ===")]
    [SyncVar] public float baseWalkSpeed = 7f;
    [SyncVar] public float baseRunSpeed = 12f;

    public float walkSpeed = 7f;
    public float runSpeed = 12f;
    public float gravity = -32f;
    public float airControl = 0.5f;
    public float sensitivity = 10f;
    [SerializeField] public float speed = 0;
    public float currentMoveSpeed;

    [Header("Direction Logic")]
    [SyncVar] public Vector3 _direction;
    public Vector3 moveDirection = Vector3.zero;
    public Vector3 velocityCH;
    [SyncVar] public bool isRunning = true;
    public float runWalkTransitionSpeed = 5.0f;
    private float currentSpeedMultiplier = 0.5f;
    private float speedMultiplierVelocity = 0.0f;

    [Header("Jumping & Vaulting")]
    public float jumpForce = 3f;
    [SyncVar] public float timeAfterJump = 0f;
    public float fallMultiplier = 2.0f;
    public float airResistance = 2f;
    public bool forceFlyAnim = false;
    [SyncVar(hook = nameof(ChangeIsGround))] public bool isGround;
    [SyncVar] public bool isFlyWhileJumping;
    [SyncVar] public bool isVault;
    [SerializeField] public Transform smallVaultTrigger;
    [SerializeField] public Transform bigVaultTrigger;
    [SerializeField] public float raycastDistance;
    [SerializeField] public float raycastDistancePlayer;

    // =================================================================================================
    // 5. ADVANCED MOVEMENT (Слайд и Приседание)
    // =================================================================================================
    [Header("=== SLIDE SETTINGS ===")]
    public float slideStartSpeed = 16f;
    public float slideEndSpeed = 7f;
    public float slideFriction = 18f;
    public float slideCooldown = 1.0f;
    public float slideSpeed = 8f; // Скорость скатывания по наклонной
    public bool isSliding = false;
    private Vector3 slideDirection;
    private float currentSlideSpeed;
    private float lastSlideTime;
    private Vector3 hitNormal;

    [Header("=== CROUCH SETTINGS ===")]
    [SerializeField] public float standingHeight = 1.7f;
    [SerializeField] public Vector3 standingCenter = new Vector3(0, 0.85f, 0);
    [SerializeField] public float crouchHeight = 1.0f;
    [SerializeField] public Vector3 crouchCenter = new Vector3(0, 0.5f, 0);
    [SerializeField] private KeyCode crouchKey = KeyCode.LeftControl;
    private Vector3 crouchingCenter;
    private Coroutine currentCrouchCoroutine = null;

    [Header("Roll / Tilt")]
    private float zRotation = 0f;
    public float tiltSpeed = 50f;
    public float maxTiltAngle = 30f;

    // =================================================================================================
    // 6. CAMERA & LOOK (Камера, Тряска, Отдача)
    // =================================================================================================
    [Header("=== CAMERA & LOOK ===")]
    [SerializeField] public Transform playerBodyCam;
    [SerializeField] public Unity.Cinemachine.CinemachineVirtualCamera virtCamera;
    [SerializeField] public Camera camera;
    [SerializeField] public Camera cameraUp;
    [SerializeField] public AudioListener listener;
    [SerializeField] public float fov;
    [SyncVar] public Quaternion CameraRotation;

    [Header("Camera Animation")]
    [SerializeField] public Animator cameraShakerAnsimation;
    [SerializeField] public LocalCameraShaker cameraShaker;
    [SerializeField] public Animator cameraEffects;
    [SerializeField] Animator cameraAnimator;

    [Header("Camera Offsets")]
    [SerializeField] public float standingCameraY = 1.3f;
    [SerializeField] public float crouchingCameraY = 0.8f;
    public float lookSpeed = 2f;
    public float lookXLimit = 45f;
    public float desiredX;
    public float xRotation;

    [Header("Recoil Sync")]
    [SyncVar] public Vector3 recoilRotationSync = Vector3.zero;
    [SyncVar] public Vector3 recoilPositionSync = Vector3.zero;

    [Header("Collision Checks")]
    [SyncVar] public bool isColliding = false;
    [SyncVar] public float clipCheckDistance = 1f;
    [SyncVar] public float rayOffset = 0.05f;

    // =================================================================================================
    // 7. VISUALS (Модели, Руки, Аниматоры тела)
    // =================================================================================================
    [Header("=== VISUALS ===")]
    public PlayerPerson playerPerson;
    [SerializeField] public SkinnedMeshRenderer playerSkin;
    [SerializeField] public SkinnedMeshRenderer playerHands;
    [SerializeField] public Transform weaponsHolder;
    [SerializeField] public SpriteRenderer playerDirectionSprite;
    [SerializeField] public List<UnityEngine.Sprite> playerSprites;
    [SerializeField] public Outline bodyOutline;

    [Header("Synced Animations")]
    [SerializeField] public Animator PersonActiveWeapon;
    [SerializeField] public Animator PersonHands;
    [SerializeField] public Animator PersonGranates;
    [SyncVar] private float horizAnimValue; // Если используется NetworkAnimator, это может быть лишним
    [SyncVar] private float vertAnimValue;

    // =================================================================================================
    // 8. WEAPONS SYSTEM (Оружие, Стрельба, Инвентарь)
    // =================================================================================================
    [Header("=== WEAPONS SYSTEM ===")]
    public Gun currentWeapon;
    [SyncVar(hook = nameof(OnWeaponIndexChanged))] public int currentWeaponIndex = 0;
    [SyncVar] public bool isAbleToShot;
    [SerializeField] public FakeGun fakeWeapon;
    private static readonly Dictionary<string, GameObject> s_WeaponPrefabCache = new Dictionary<string, GameObject>();

    // Индивидуальные кэши заспавненных пушек конкретного игрока
    private readonly Dictionary<string, GunComponent> cachedLocalWeapons = new Dictionary<string, GunComponent>();
    private readonly Dictionary<string, GameObject> cachedGlobalWeapons = new Dictionary<string, GameObject>();


    [Header("Active References")]
    [SerializeField] public GameObject mainWeapon;
    [SerializeField] public GameObject mainWeaponAnimator;
    [SerializeField] public GunComponent mainActiveWeapon;

    [SerializeField] public GameObject secondWeapon;
    [SerializeField] public GameObject secondWeaponAnimator;
    [SerializeField] public GunComponent secondActiveWeapon;

    [SerializeField] public GameObject classGadget;
    [SerializeField] public GameObject classGadgetAnimator;
    [SerializeField] public GunComponent activeClassGadget;
    [SerializeField] public Transform gadgetTrigger;
    public GameObject gadgetGameObject;

    [Header("Prefabs SyncPaths")]
    [SyncVar(hook = nameof(ChangeMainWeaponLocal))] public string currentMainWeaponPrefabPath;
    [SyncVar(hook = nameof(ChangeSecondWeaponLocal))] public string currentSecondWeaponPrefabPath;
    [SyncVar(hook = nameof(ChangeClassGadgetWeaponLocal))] public string currentClassGadgetPrefabPath;

    [Header("Ammo & Projectiles")]
    [SyncVar(hook = nameof(OnBulletsLeftChanged))] public int bulletsLeft;
    [SyncVar(hook = nameof(OnTotalBulletsChanged))] public int totalBullets;
    public GameObject bullet;
    public GameObject fakeBulletLocal;
    public GameObject fakeBulletGlobal;

    [Header("Weapon Positioning")]
    [SerializeField] public Vector3 standingWeaponPosition = new Vector3(0.09460282f, 0.3187131f, 0.03405333f);
    [SerializeField] public Vector3 standingWeaponRotationEuler = Vector3.zero;
    [SerializeField] public Vector3 crouchingWeaponPosition = new Vector3(0.09460282f, 0.3187131f, 0.02405333f);
    [SerializeField] public Vector3 crouchingWeaponRotationEuler = new Vector3(-2.5f, 0, 10f);
    private Quaternion standingWeaponRotation;
    private Quaternion crouchingWeaponRotation;

    // =================================================================================================
    // 9. GRANADES & EXPLOSIVES (Гранаты и C4)
    // =================================================================================================
    [Header("=== GRANADES & C4 ===")]
    [SyncVar(hook = nameof(ChangeGranadeLocal))] public string currentGranadePrefabPath;
    [SyncVar(hook = nameof(OnGranatesCountChanged))] public int granatesCount = 1;
    [SyncVar] public bool isThrowingGranate = false;
    [SyncVar(hook = nameof(OnIsBurningChanged))] public bool isBurning;
    [SerializeField] public Image iconGranate;

    [SerializeField] public GameObject granate;
    [SerializeField] public SkinnedMeshRenderer playerHandsGranate;
    public GameObject granateHands;
    public Transform granateInstantiatePosition;
    public float throwForce = 650f;
    public List<GameObject> C4GameObjects;

    // =================================================================================================
    // 10. UI REFERENCES (Интерфейс)
    // =================================================================================================
    [Header("=== UI ELEMENTS ===")]
    [SerializeField] public PlayerUI playerUI;
    [SerializeField] public Canvas bodyCanvas;
    [SerializeField] public Image Player_UI_Out;
    [SerializeField] public Text UI_Player_Name;
    [SerializeField] public CrosspieceManager crosspieceManager;

    [Header("HUD Stats")]
    [SerializeField] public Image scrollbar;
    [SerializeField] public ScrollBarHp scrollbarHpScript;
    [SerializeField] public Text hpText;
    [SerializeField] public Text bandageText;
    [SerializeField] public Text ammoText;
    [SerializeField] public Text totalAmmoText;
    [SerializeField] public Image GranateIcon;
    [SerializeField] public Text GranatesCount;
    [SerializeField] public Image classIcon;

    [Header("Killfeed & Logs")]
    [SerializeField] public KillFeed killFeed;
    [SerializeField] public LocalFeed localFeed;
    [SerializeField] public LogKill logKill;
    [SerializeField] public Text ID;
    [SerializeField] public Text UserName;
    [SerializeField] public Text Kills;
    [SerializeField] public Text Deaths;
    [SerializeField] public Text XP;

    [Header("Weapon Holders UI")]
    [SerializeField] public UIWeaponHolder mainWeaponUI;
    [SerializeField] public UIWeaponHolder secondWeaponUI;
    [SerializeField] public UIWeaponHolder classGadgetUI;
    [SerializeField] public Color colorUsed;
    [SerializeField] public Color colorNotUsed;

    [Header("Hit Indicators")]
    [SerializeField] public Image hitTrigger;
    [SerializeField] public RectTransform hitIndicatorPrefabDefault;
    [SerializeField] public RectTransform hitIndicatorPrefabGranate;
    [SerializeField] public Transform hitIndicatorParent;

    // =================================================================================================
    // 11. AUDIO SYSTEMS (Звук)
    // =================================================================================================
    [Header("=== AUDIO ===")]
    [SerializeField] public GunSoundsAudioManager gunSoundsAudioManager;
    public AudioSource highWind;

    [Header("Mix Managers")]
    public SoundMixManager soundMixManager_Hit;
    public SoundMixManager soundMixManager_Projectiles;
    public SoundMixManager soundMixManager_Health;
    public SoundMixManager soundMixManager_Walking;
    public SoundMixManager soundMixManager_Granades;
    public SoundMixManager soundMixManager_Sectors;
    public SoundMixManager soundMixManager_Hands;

    // =================================================================================================
    // 12. VFX & EFFECTS (Партиклы)
    // =================================================================================================
    [Header("=== EFFECTS ===")]
    [SerializeField] public Transform legs_effects_targer;
    public GameObject landing_effect;
    public GameObject sliding_effect;
    private readonly List<GameObject> landingEffectPool = new List<GameObject>();
    private bool wasGroundedLastFrame;
    private float fallSpeed;

    [Header("Wind SFX Settings")]
    public float minWindSpeed = 8f;   // Скорость, при которой ветер начинает быть слышен (бег)
    public float maxWindSpeed = 25f;  // Скорость, при которой ветер орет на максимум (падение/джамп-пад)
    public float windLerpSpeed = 5f;  // Как быстро меняется громкость (резкость)

    [Header("Pitch Settings")]
    public float minPitch = 0.8f;     // Звук ветра при низкой скорости (басистый гул)
    public float maxPitch = 1.3f;     // Звук ветра на максах (свист)


    [Header("Drop_Settings")]
    public Transform drops_spawn;
    public override void OnStartServer()
    {
        invisibleLayer = LayerMask.NameToLayer(invisibleLayerName);
        if (invisibleLayer == -1)
        {
            //Debug.LogError("Layer \"" + invisibleLayerName + "\" not found!");
        }
    }

    void Start()
    {
        cachedPlayerColliders = GetComponentsInChildren<Collider>();

        if (Mathf.Abs(characterController.height - standingHeight) > 0.01f ||
            Vector3.Distance(characterController.center, standingCenter) > 0.01f)
        {
            //Debug.LogWarning("Начальные значения высоты/центра в скрипте PlayerCrouch отличаются от значений CharacterController. Используются значения из CharacterController.");
            standingHeight = characterController.height;
            standingCenter = characterController.center;
        }

        // Рассчитываем центр для состояния приседания
        float heightDifference = standingHeight - crouchHeight;
        crouchingCenter = new Vector3(
            standingCenter.x,
            standingCenter.y - heightDifference / 2.0f, // Смещаем центр вниз
            standingCenter.z
        );

        standingWeaponRotation = Quaternion.Euler(standingWeaponRotationEuler);
        crouchingWeaponRotation = Quaternion.Euler(crouchingWeaponRotationEuler);

        Invoke("PlayDeploySound", 0.25f);
        if (isLocalPlayer)
        {
            CmdEnableUI();
            scrollbar.rectTransform.localScale = new Vector3(hp / hp, 0.19f, 1f);
            camera.depth = 2;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            camera.depth = 0;
        }
    }

    private static GameObject LoadWeaponPrefabCached(string resourcePath)
    {
        if (!s_WeaponPrefabCache.TryGetValue(resourcePath, out GameObject prefab) || prefab == null)
        {
            prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab != null)
                s_WeaponPrefabCache[resourcePath] = prefab;
        }
        return prefab;
    }

    // Вызывать при выходе из матча / смене сцены (например, в OnDestroy сетевого менеджера)
    public static void ClearWeaponPrefabCache()
    {
        s_WeaponPrefabCache.Clear();
    }
    void UpdateOutlines()
    {
        /*// Только на клиенте и только для локального игрока
        if (!isLocalPlayer) return;

        PlayerScript[] allPlayers = FindObjectsOfType<PlayerScript>();

        /*List<PlayerScript> allPlayers = new List<PlayerScript>();

        foreach (var i in FindObjectOfType<TeamManager>().allPlayers)
        {
            if (i.GetComponent<PlayerScript>())
            {
                allPlayers.Add(i.GetComponent<PlayerScript>());
            }
        }

        foreach (PlayerScript otherPlayer in allPlayers)
        {
            if (otherPlayer == this) continue; // Пропускаем себя

            // Проверяем, что classData инициализирован
            if (this.classData == null || otherPlayer.classData == null)
            {
                Debug.LogWarning("classData не инициализирован для " + gameObject.name);
                continue;
            }

            bool sameTeam = otherPlayer.classData.teamIndex == this.classData.teamIndex;
            if (otherPlayer.bodyOutline != null)
            {
                otherPlayer.bodyOutline.enabled = sameTeam;
                otherPlayer.bodyCanvas.enabled = sameTeam;
            }

            if (sameTeam)
            {
                otherPlayer.playerDirectionSprite.gameObject.SetActive(true);
                otherPlayer.playerDirectionSprite.color = Color.HSVToRGB(0.55f, 0.6f, 1f);

                if (otherPlayer.death)
                {
                    otherPlayer.playerDirectionSprite.sprite = playerSprites[1];
                }
            }
        }*/
    }

    [Command]
    private void ServerAssignClientAuthority()
    {
        // Устанавливаем владение игроком для клиента
        GetComponent<NetworkIdentity>().AssignClientAuthority(connectionToClient);
    }

    [Command(requiresAuthority = false)]
    private void CmdNotifyAllPlayers()
    {
        RpcUpdateOutlinesForAll();
    }

    [ClientRpc]
    private void RpcUpdateOutlinesForAll()
    {
        UpdateOutlines(); // Вызываем обновление на всех клиентах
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

    void OnNameChanged(string oldName, string newName)
    {
        UI_Player_Name.text = newName;
        gameObject.name = newName; // Для удобства в инспекторе (локально)
    }

    public override void OnStartClient()
    {
        base.OnStartClient(); // Обязательно!
        playerManager = FindPlayerManagerForConnection(connectionToClient);
        //Debug.Log(BaseHp + "  " + hp);
        //hp = BaseHp;
        if (isLocalPlayer)
        {
            CmdSetNickname(PlayerNickname.Instance.username.text);
            CmdSetNickname(PlayerNickname.Instance.username.text);
            scrollbar.rectTransform.localScale = new Vector3(hp / hp, 0.19f, 1f);
            ServerAssignClientAuthority();
            CmdEnableUI();

            CmdChangeSecondWeapon(classData.secondWeaponPath);
            CmdChangeMainWeapon(classData.mainWeaponPath);
            CmdChangeClassGadget(classData.classGadgetPath);
            CmdChangeGranade(classData.granatePath);

            /*foreach (CapsuleCollider i in playerPerson.ragdols_1)
            {
                i.enabled = false;
            }

            foreach (SphereCollider i in playerPerson.ragdols_2)
            {
                i.enabled = false;
            }

            foreach (BoxCollider i in playerPerson.ragdols_3)
            {
                i.enabled = false;
            }*/

            granatesCount = granate.GetComponent<GranateScript>().maxCountOfGranates;
            iconGranate.sprite = granate.GetComponent<GranateScript>().icon;
            GranatesCount.text = granatesCount.ToString();

            NetworkMusicManager.Instance.StartCombatMusic();
            mainWeaponUI.HolderPressed();
            secondWeaponUI.HolderUnpressed();
            classGadgetUI.HolderUnpressed();

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            listener.enabled = true;

            //Invoke("PlayDeploySound", 0.25f);
            //PlayDeploySound();

            camera.depth = 2;

            killFeed = KillFeed.Instance;

            UpdateAmmoUI(currentWeapon.bulletsLeft);
            UpdateTotalAmmoUI(currentWeapon.bulletsLeft);
        }
        else
        {
            camera.depth = 0;
        }
        UI_Player_Name.text = gameObject.name;

        if (isServer)
        {
            bulletsLeft = currentWeapon.bulletsLeft;
            totalBullets = currentWeapon.totalBullets;
        }
        // ПРИНУДИТЕЛЬНЫЙ ВЫЗОВ ХУКОВ
        // Это заставит оружие появиться в руках у всех персонажей, которые уже есть на сервере
        if (!string.IsNullOrEmpty(currentMainWeaponPrefabPath))
        {
            ChangeMainWeaponLocal(null, currentMainWeaponPrefabPath);
        }

        if (!string.IsNullOrEmpty(currentSecondWeaponPrefabPath))
        {
            // Аналогичный метод для второго оружия
            // OnChangeSecondWeapon(null, currentSecondWeaponPrefabPath);
        }
    }

    [Command]
    void CmdSetNickname(string name)
    {
        // Валидация (чтобы не было пустых ников или мата)
        if (string.IsNullOrWhiteSpace(name)) name = "Player";
        if (name.Length > 15) name = name.Substring(0, 15);

        // Сервер обновляет переменную -> срабатывает SyncVar -> срабатывает Hook у всех
        syncedPlayerName = name;
    }

    public void PlayDeploySound()
    {
        // Добавь проверку на null, чтобы не гадать, если менеджер не найден
        if (soundMixManager_Hit != null)
        {
            soundMixManager_Hit.AudioSource.volume = 1f;
            soundMixManager_Hit.invokeClip(3);
        }
        else
        {
            Debug.LogError("SoundManager is null!");
        }
    }

    [ClientRpc]
    public void SetClassIcon()
    {
        classIcon.sprite = Resources.Load<GameObject>("Icons/" + classData.className + "_Icon").GetComponent<Image>().sprite;
    }

    public void ChangeBodySkin(SkinnedMeshRenderer newSkin)
    {
        if (newSkin == null || newSkin.sharedMesh == null)
            return;

        playerSkin.sharedMesh = newSkin.sharedMesh;
        playerSkin.sharedMaterials = newSkin.sharedMaterials;
    }
    public void ChangeHandsSkin(SkinnedMeshRenderer newSkin)
    {
        if (newSkin == null || newSkin.sharedMesh == null)
            return;

        Material[] materials = newSkin.sharedMaterials;

        playerHands.sharedMesh = newSkin.sharedMesh;
        playerHands.sharedMaterials = materials;

        playerHandsGranate.sharedMesh = newSkin.sharedMesh;
        playerHandsGranate.sharedMaterials = materials;
    }

    [Command(requiresAuthority = false)]
    public void RpcAddEntry(string codeName, string title, float amount)
    {
        playerManager.score += (int)amount;

        RpcAddEntryRpc(codeName, title, amount);
    }

    [ClientRpc]
    public void RpcAddEntryRpc(string codeName, string title, float amount)
    {
        if (isLocalPlayer && localFeed != null)
        {
            localFeed.AddEntry(codeName, title, amount);
        }
    }
    [Command(requiresAuthority = false)]
    public void AddOneKillCmd()
    {
        playerManager.kills++;
    }

    private void FixedUpdate()
    {
        if (true)
        {
            if (!death)
            {
                if (isLocalPlayer)
                {
                    if ((serverScrollDirection == 1 && isAbleToShot) || (serverIsNumber1Pressed && isAbleToShot))
                    {
                        //isAbleToShot = false;
                        CmdSwitchWeapon(0);
                    }
                    else if ((serverScrollDirection == -1 && isAbleToShot) || (serverIsNumber2Pressed && isAbleToShot))
                    {
                        //isAbleToShot = false;
                        CmdSwitchWeapon(1);
                    }
                    else if (serverIsNumber3Pressed && isAbleToShot)
                    {
                        //isAbleToShot = false;
                        CmdSwitchWeapon(2);
                    }
                }

                if (isServer)
                {
                    if (isAbleToShot && !isThrowingGranate/*&& !isColliding*/)
                    {
                        WeaponScript();
                    }

                    CameraRotation = playerBodyCam.transform.rotation;
                }

                // Интерполяция на клиенте
                if (isClient && !isServer && !isLocalPlayer)
                {
                    //ClientInterpolation();
                }

                if (Input.GetKeyDown(KeyCode.F1))
                {
                    Screen.SetResolution(2560, 1440, true);
                }
            }
            else
            {
                selfDestructTimer -= Time.deltaTime;
                currentWeapon.gameObject.SetActive(false);
                soundMixManager_Walking.enabled = false;
                if (playerKiller != null)
                {
                    camera.GetComponent<LookAtObject>().targetObject = playerKiller.transform;
                    camera.GetComponent<LookAtObject>().enabled = true;
                }

                if (selfDestructTimer <= 0.15 && !selfDestructOut)
                {
                    Player_UI_Out.GetComponent<Animator>().SetTrigger("In");
                    selfDestructOut = true;
                }

                if (selfDestructTimer <= 0)
                {
                    SelfDestruct();
                }
            }
        }
    }

    private void Update()
    {
        if (!death)
        {
            if (isLocalPlayer)
            {
                ClientInput();
                Look();
                CheckClipCollision();
            }

            if (isLocalPlayer || isServer)
            {
                Movement();
            }
        }
    }

    [ClientRpc]
    private void RpcStartSelfDestructTimer()
    {
        selfDestructTimer = 0f; // Запускаем таймер
    }

    [Command(requiresAuthority = false)]
    public void SelfDestruct()
    {
        if (playerManager != null) playerManager.deaths++;

        NetworkConnectionToClient conn = netIdentity.connectionToClient;

        if (conn == null) return;

        GameObject newPlayer = Instantiate(playerPrefab, transform.position, transform.rotation);

        NetworkServer.ReplacePlayerForConnection(conn, newPlayer, true);
        playerManager.currentCharacter = newPlayer;

        NetworkServer.Destroy(gameObject);
    }

    // 1. Оставим Команду для самоубийства по кнопке (если нужно)
    [Command(requiresAuthority = false)]
    public void CmdSelfDestruct()
    {
        ServerRespawn();
    }

    // 2. Создаем публичный метод для логики (вызывается из GameManager или из Cmd)
    [Server]
    public void ServerRespawn()
    {
        // Логика смертей
        if (playerManager != null) playerManager.deaths++;

        // Получаем соединение
        NetworkConnectionToClient conn = connectionToClient;
        if (conn == null) return;

        // Спавним нового (тут можно выбрать новую точку спавна, если надо)
        // Если хочешь случайную точку - бери её из GameManager
        Transform spawnPoint = transform;
        if (GameManager.Instance != null)
        {
            spawnPoint = GameManager.Instance.GetRandomSpawnPoint();
        }

        GameObject newPlayer = Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);

        // Подменяем игрока
        NetworkServer.ReplacePlayerForConnection(conn, newPlayer, true);
        playerManager.currentCharacter = newPlayer;
        // Уничтожаем старого
        NetworkServer.Destroy(gameObject);
    }

    public void ReserParameters()
    {
        death = false;
        hp = 100;
    }

    void CheckClipCollision()
    {
        bool collisionDetected = false;
        LayerMask layerMask = ~LayerMask.GetMask("Invisible", "localPlayerLayer", "FakeBullet", "Bullet", "Player", "Sectors");
        // Определяем пять точек для лучей (центр и четыре угла квадрата)
        Vector3[] rayOffsets = new Vector3[]
        {
            Vector3.zero, // Центр
            new Vector3(rayOffset, rayOffset, 0), // Верхний правый
            new Vector3(rayOffset, -rayOffset, 0), // Нижний правый
            new Vector3(-rayOffset, rayOffset, 0), // Верхний левый
            new Vector3(-rayOffset, -rayOffset, 0) // Нижний левый
        };

        foreach (Vector3 offset in rayOffsets)
        {
            // Создаем луч из центра камеры с учетом смещения
            Ray ray = camera.ViewportPointToRay(new Vector3(0.5f + offset.x, 0.5f + offset.y, 0));
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, clipCheckDistance, layerMask))
            {
                collisionDetected = true; // Если хоть один луч попал в объект, фиксируем столкновение
                break; // Выходим из цикла, чтобы не тратить ресурсы
            }
        }

        // Обновляем isColliding в компоненте Aiming
        isColliding = collisionDetected;
    }

    private void ClientInput()
    {
        targetX = Input.GetAxis("Horizontal");
        targetY = Input.GetAxis("Vertical");

        // ЛОГИКА СГЛАЖИВАНИЯ (Остается на клиенте)
        if (isSliding)
        {
            if (smoothInputX >= 0.4f) smoothInputX = 0.45f;
            if (smoothInputY >= 0.4f) smoothInputY = 0.45f;
        }
        else
        {
            // Плавный возврат управления
            smoothInputX = Mathf.MoveTowards(smoothInputX, targetX, Time.deltaTime * inputRecoverySpeed);
            smoothInputY = Mathf.MoveTowards(smoothInputY, targetY, Time.deltaTime * inputRecoverySpeed);
        }

        Vector2 currentMoveInput = new Vector2(smoothInputX, smoothInputY);
        serverHorizInput = smoothInputX;
        serverVertInput = smoothInputY;
        Vector2 mouseInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));

        float mouseScroll = Input.GetAxis("Mouse ScrollWheel");

        // Битовые флаги (оставляем как есть)
        int actions = 0;
        if (Input.GetKeyDown(KeyCode.LeftControl)) actions |= 2;
        if (Input.GetKey(KeyCode.LeftShift)) actions |= 4;
        // ... (весь твой код флагов) ...
        if (Input.GetKey(KeyCode.C)) actions |= 8;
        if (Input.GetKey(KeyCode.Mouse0)) actions |= 16;
        if (Input.GetKey(KeyCode.F)) actions |= 32;
        if (Input.GetKey(KeyCode.R)) actions |= 64;
        if (Input.GetKey(KeyCode.Mouse1)) actions |= 128;
        if (Input.GetKey(KeyCode.X)) actions |= 4096;
        if (Input.GetKeyDown(KeyCode.Q)) actions |= 4096 * 2;
        if (Input.GetKeyDown(KeyCode.G)) actions |= 4096 * 4;
        if (Input.GetKeyDown(KeyCode.Escape)) actions |= 4096 * 8;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            actions |= 4096 * 16; // Бит прыжка для сервера

            // --- ВАЖНОЕ ДОБАВЛЕНИЕ ---
            // Говорим своему локальному скрипту, что мы хотим прыгнуть ПРЯМО СЕЙЧАС
            if (!isSliding)
            {
                serverIsJumping = true;
            }
        }

        if (Input.GetKey(KeyCode.Alpha1)) actions |= 256;
        if (Input.GetKey(KeyCode.Alpha2)) actions |= 512;
        if (Input.GetKey(KeyCode.Alpha3)) actions |= 1024;
        if (Input.GetKey(KeyCode.Alpha4)) actions |= 2048;

        // ОТПРАВЛЯЕМ currentMoveInput В КОМАНДУ
        CmdUpdateClientInput(smoothInputX, smoothInputY, movementInput, mouseInput, mouseScroll, actions, spacebarPressed);
    }


    [Command(requiresAuthority = false)]
    private void CmdUpdateClientInput(float smoothX, float smoothY, Vector2 moveInput, Vector2 mouseInput, float mouseScroll, int actions, bool spacebarPressedServer)
    {
        if ((actions & 2) != 0 && !isSliding)
        {
            bool wasCrouching = serverIsCrouching;

            // 2. Меняем переменную (SyncVar)
            serverIsCrouching = !serverIsCrouching;

            // 3. ВАЖНО: Вручную вызываем Хук на сервере!
            serverIsCrouchingChanged(wasCrouching, serverIsCrouching);

            if (!serverIsCrouching)
            {
                //serverIsLeftAngle = false;
                //serverIsRightAngle = false;
            }
        }

        serverIsSprinting = (((actions & 4) != 0) && !serverIsShooting);
        //serverIsHealing = (actions & 8) != 0;
        serverIsShooting = ((actions & 16) != 0) && (!currentWeapon.reloading);
        serverIsIteraction = (actions & 32) != 0;
        serverIsReloading = ((actions & 64) != 0 || (currentWeapon.bulletsLeft == 0 && serverIsShooting));
        //serverIsAiming = (actions & 128) != 0;

        serverIsNumber1Pressed = (actions & 256) != 0;
        serverIsNumber2Pressed = (actions & 512) != 0;
        serverIsNumber3Pressed = (actions & 1024) != 0;
        serverIsNumber4Pressed = (actions & 2048) != 0;

        serverSlideInput = (actions & 4096) != 0;

        serverIsThrowingGranate = (actions & 4096 * 4) != 0;
        if ((actions & (4096 * 8)) != 0)
        {
            SelfDestruct();
        }
        if (serverIsThrowingGranate && !isThrowingGranate && granatesCount > 0 && isAbleToShot && !currentWeapon.reloading)
        {
            isThrowingGranate = true;
            granatesCount -= 1;
        }
        spacebarPressed = (actions & 4096 * 16) != 0;

        if (isSliding)
        {
            movementInput.x = 0f;
            movementInput.y = 0f;
        }

        // --- ВСТАВИТЬ ЭТО ---
        // Просто принимаем то, что насчитал клиент
        serverHorizInput = smoothX;
        serverVertInput = smoothY;

        // (Если нужны переменные для чего-то еще)
        smoothInputX = smoothX;
        smoothInputY = smoothY;

        if (mouseScroll > 0) serverScrollDirection = 1;
        else if (mouseScroll < 0) serverScrollDirection = -1;
        else if (mouseScroll == 0) serverScrollDirection = 0;

        if (isRunning)
        {
            //serverIsLeftAngle = false;
            //serverIsRightAngle = false;
        }

        if (spacebarPressed && !isSliding)
        {
            serverIsJumping = true;
            //spacebarPressed = false;

            //serverIsLeftAngle = false;
            //serverIsRightAngle = false;
            serverIsCrouching = false;
        }
        else
        {
            //serverIsJumping = false;
        }
    }

    private void ShootRequestDefault()
    {
        if (!currentWeapon.readyToShoot || currentWeapon.reloading || currentWeapon.bulletsLeft <= 0 || (serverIsSprinting && isGround)) return; // Выход, если оружие не готово
        if (currentWeapon.allowInvoke)
        {
            if (!bandage.isGunTargetArmsLeft && !ammoBag.isGunTargetArmsLeft && !currentWeapon.reloading)
            {
                if (currentWeapon.bulletsLeft != 1)
                {
                    currentWeapon.animatorHands.SetTrigger("Shot");
                    currentWeapon.animatorGun.SetTrigger("Shot");
                    //cameraShakerAnimation.SetTrigger("Shot");
                    cameraShaker.ShakeCamera();
                    PersonActiveWeapon.SetTrigger("Shot");
                    PersonHands.SetTrigger("Shot");
                    ShootClientRpc();
                }
                else
                {
                    currentWeapon.animatorHands.SetTrigger("Shot_Last");
                    currentWeapon.animatorGun.SetTrigger("Shot_Last");
                    //cameraShakerAnimation.SetTrigger("Shot");
                    cameraShaker.ShakeCamera();
                    PersonActiveWeapon.SetTrigger("Shot");
                    PersonHands.SetTrigger("Shot");
                    ShootLastClientRpc();
                }
            }

            if (!serverIsAiming)
            {
                RecoilHighClientRpc();
            }
            else
            {
                RecoilLowClientRpc();
            }
        }

        Quaternion cameraRotation = CameraRotation;
        _direction = currentWeapon.GetDirectionWithSpread();
        bullet.GetComponent<Bullet>().bulletData.maxDamage = currentWeapon.Damage;

        SpawnBullet(bullet, _direction);
        RpcSpawnFakeBulletLocally(_direction);
        RpcSpawnFakeBulletForOthers(_direction);

        currentWeapon.bulletsLeft--;
        currentWeapon.readyToShoot = false;
        Invoke("ResetShot", currentWeapon.timeBetweenShooting);

        InstantiateBoomLocalClientRpc();
        InstantiateBulletDownClientRpc();

        ShotSoundDefault();
        currentWeapon.Recoil.RecoilFire();

        currentWeapon.readyToShoot = false;

        if (currentWeapon.allowInvoke)
        {
            Invoke("ResetShot", currentWeapon.timeBetweenShooting);
            currentWeapon.allowInvoke = false;
        }

        AddSpread();

        bulletsLeft = currentWeapon.bulletsLeft;
        totalBullets = currentWeapon.totalBullets;
        bulletsSyncRpc(currentWeapon.bulletsLeft, currentWeapon.totalBullets);
        RpcSyncWeaponSpread(mainActiveWeapon.gun.spread, secondActiveWeapon.gun.spread);
    }

    public void AddSpread()
    {
        if (Time.time > currentWeapon.lastFireTime + currentWeapon.burstResetTime)
        {
            currentWeapon.shotsFiredInBurst = 0;
        }

        float multiplier = currentWeapon.spreadIncreaseCurve.Evaluate(currentWeapon.shotsFiredInBurst);

        currentWeapon.spread += currentWeapon.baseSpreadAdd * multiplier;

        currentWeapon.spread = Mathf.Clamp(currentWeapon.spread, 0f, currentWeapon.maxSpread);

        currentWeapon.shotsFiredInBurst++;
        currentWeapon.lastFireTime = Time.time;
    }

    [ClientRpc]
    public void ShotSoundDefault()
    {
        crosspieceManager.shootTimer = 0.1f;
        if (isLocalPlayer)
        {
            gunSoundsAudioManager.PlayRandomSound();
        }
        if (!isLocalPlayer)
        {
            gunSoundsAudioManager.PlayRandomSoundGlobal();
        }
    }

    [ClientRpc]
    public void ShotSoundShotgun()
    {
        crosspieceManager.shootTimer = 0.2f;
        if (isLocalPlayer)
        {
            gunSoundsAudioManager.PlayRandomSound();
        }
        if (!isLocalPlayer)
        {
            gunSoundsAudioManager.PlayRandomSoundGlobal();
        }
    }
    [ClientRpc]
    private void InstantiateBulletDownClientRpc()
    {
        GameObject bulletDown = Instantiate(currentWeapon.BulletDown, currentWeapon.BulletTarget.position, currentWeapon.BulletTarget.rotation, gameObject.transform);
        bulletDown.GetComponent<MeshFilter>().mesh = currentWeapon.bulletMesh;
        //bullet.transform.localScale = new Vector3(0.15f, 0.15f, 0.15f);
    }
    private void ShootRequestShotGun()
    {
        if (!currentWeapon.readyToShoot || currentWeapon.reloading || currentWeapon.bulletsLeft <= 0 || serverIsSprinting) return;

        Quaternion cameraRotation = CameraRotation;

        currentWeapon.spread = 0.1f;
        for (int i = 0; i < 8; i++)
        {
            _direction = currentWeapon.GetDirectionWithSpread();
            SpawnBullet(bullet, _direction);
        }

        currentWeapon.bulletsLeft--;

        currentWeapon.readyToShoot = false;
        Invoke("ResetShot", currentWeapon.timeBetweenShooting);

        Instantiate(currentWeapon.Boom, currentWeapon.BoomTarget.transform.position, Quaternion.identity);
        InstantiateBoomLocalClientRpc();
        if (currentWeapon.allowInvoke)
        {
            if (!bandage.isGunTargetArmsLeft && !ammoBag.isGunTargetArmsLeft)
            {
                if (currentWeapon.bulletsLeft != 0)
                {
                    currentWeapon.animatorHands.SetTrigger("Shot");
                    currentWeapon.animatorGun.SetTrigger("Shot");
                }
                else
                {
                    currentWeapon.animatorHands.SetTrigger("Shot_Last");
                    currentWeapon.animatorGun.SetTrigger("Shot_Last");
                }
                ShootClientRpc();
            }

            if (!serverIsAiming)
            {
                //currentWeapon.proceduralRecoil.RecoilHigh();
                RecoilHighClientRpc();
            }
            else
            {
                //currentWeapon.proceduralRecoil.RecoilLow();
                RecoilLowClientRpc();
            }
        }

        bullet.GetComponent<Bullet>().bulletData.maxDamage = currentWeapon.Damage;
        //Instantiate(currentWeapon.BulletDown, currentWeapon.BulletTarget.transform.position, currentWeapon.BulletTarget.transform.rotation);
        //InstantiateBulletDownClientRpc(true);

        currentWeapon.Recoil.RecoilFire();
        //currentWeapon.PlayRandomSound();
        currentWeapon.readyToShoot = false;

        if (currentWeapon.allowInvoke)
        {
            Invoke("ResetShot", currentWeapon.timeBetweenShooting);
            currentWeapon.allowInvoke = false;
        }

        bulletsLeft = currentWeapon.bulletsLeft;
        //totalBullets = currentWeapon.totalBullets;
        ShotSoundShotgun();
        bulletsSyncRpc(currentWeapon.bulletsLeft, currentWeapon.totalBullets);

        currentWeapon.spread += 0.025f;

        RpcSyncWeaponSpread(mainActiveWeapon.gun.spread, secondActiveWeapon.gun.spread);
    }

    private void ShootRequestGranate()
    {
        if (!currentWeapon.readyToShoot || currentWeapon.reloading || currentWeapon.bulletsLeft <= 0 || serverIsSprinting) return; // Выход, если оружие не готово
        if (currentWeapon.allowInvoke)
        {
            if (!bandage.isGunTargetArmsLeft && !ammoBag.isGunTargetArmsLeft && !currentWeapon.reloading)
            {
                if (currentWeapon.bulletsLeft != 0)
                {
                    currentWeapon.animatorHands.SetTrigger("Shot");
                    currentWeapon.animatorGun.SetTrigger("Shot");
                    //cameraShakerAnimation.SetTrigger("Shot");
                    cameraShaker.ShakeCamera();
                    PersonActiveWeapon.SetTrigger("Shot");
                    PersonHands.SetTrigger("Shot");
                    ShootClientRpc();
                }
                else
                {
                    currentWeapon.animatorHands.SetTrigger("Shot_Last");
                    currentWeapon.animatorGun.SetTrigger("Shot_Last");
                    //cameraShakerAnimation.SetTrigger("Shot");
                    cameraShaker.ShakeCamera();
                    PersonActiveWeapon.SetTrigger("Shot");
                    PersonHands.SetTrigger("Shot");
                    ShootLastClientRpc();
                }
            }

            if (!serverIsAiming)
            {
                RecoilHighClientRpc();
            }
            else
            {
                RecoilLowClientRpc();
            }
        }

        Quaternion cameraRotation = CameraRotation;

        GranateInstantSpawn();

        // Вызываем RPC для всех клиентов, включая хост
        //RpcStartGranateSpawn();

        currentWeapon.bulletsLeft--;

        currentWeapon.readyToShoot = false;
        Invoke("ResetShot", currentWeapon.timeBetweenShooting);

        InstantiateBoomLocalClientRpc();

        bullet.GetComponent<Bullet>().bulletData.maxDamage = currentWeapon.Damage;
        InstantiateBulletDownClientRpc();

        ShotSoundDefault();
        currentWeapon.Recoil.RecoilFire();

        //currentWeapon.PlayRandomSound();
        currentWeapon.readyToShoot = false;

        if (currentWeapon.allowInvoke)
        {
            Invoke("ResetShot", currentWeapon.timeBetweenShooting);
            currentWeapon.allowInvoke = false;
        }

        currentWeapon.spread += 0.01f;

        bulletsLeft = currentWeapon.bulletsLeft;
        totalBullets = currentWeapon.totalBullets;

        bulletsSyncRpc(currentWeapon.bulletsLeft, currentWeapon.totalBullets);

        RpcSyncWeaponSpread(mainActiveWeapon.gun.spread, secondActiveWeapon.gun.spread);
    }

    private void ActivateC4Explosion()
    {
        if (currentWeapon.allowInvoke)
        {
            if (!bandage.isGunTargetArmsLeft && !ammoBag.isGunTargetArmsLeft && !currentWeapon.reloading)
            {
                currentWeapon.animatorHands.SetTrigger("Shot");
                currentWeapon.animatorGun.SetTrigger("Shot");
                //cameraShakerAnimation.SetTrigger("Shot");
                //cameraShaker.ShakeCamera();
                PersonActiveWeapon.SetTrigger("Shot");
                PersonHands.SetTrigger("Shot");
                ShootClientC4Rpc();
            }
        }

        Quaternion cameraRotation = CameraRotation;

        // Вызываем RPC для всех клиентов, включая хост
        //RpcStartGranateSpawn();

        currentWeapon.readyToShoot = false;
        Invoke("ResetShot", currentWeapon.timeBetweenShooting);

        foreach (var i in C4GameObjects)
        {
            if (i.GetComponent<C4>().isDeployed)
            {
                i.GetComponent<C4>().Explode();
                C4GameObjects.Remove(i);
            }
        }
        //currentWeapon.PlayRandomSound();
        currentWeapon.readyToShoot = false;

        if (currentWeapon.allowInvoke)
        {
            Invoke("ResetShot", currentWeapon.timeBetweenShooting);
            currentWeapon.allowInvoke = false;
        }
    }

    private void InstantiateC4()
    {
        if (!currentWeapon.readyToShoot || currentWeapon.reloading || currentWeapon.bulletsLeft <= 0 || serverIsSprinting) return; // Выход, если оружие не готово
        if (currentWeapon.allowInvoke)
        {
            if (!bandage.isGunTargetArmsLeft && !ammoBag.isGunTargetArmsLeft && !currentWeapon.reloading)
            {
                currentWeapon.animatorHands.SetTrigger("Shot_Last");
                currentWeapon.animatorGun.SetTrigger("Shot_Last");
                //cameraShakerAnimation.SetTrigger("Shot");
                //cameraShaker.ShakeCamera();
                PersonActiveWeapon.SetTrigger("Shot");
                PersonHands.SetTrigger("Shot");
                ShootLastClientRpc();
            }
        }
        Quaternion cameraRotation = CameraRotation;
        //currentWeapon.OnShoot();

        StartCoroutine(DelayedC4SpawnCmd());

        // Вызываем RPC для всех клиентов, включая хост
        //RpcStartGranateSpawn();

        currentWeapon.bulletsLeft--;

        currentWeapon.readyToShoot = false;
        Invoke("ResetShot", currentWeapon.timeBetweenShooting);

        ShotSoundDefault();
        //currentWeapon.Recoil.RecoilFire();

        //currentWeapon.PlayRandomSound();
        currentWeapon.readyToShoot = false;

        if (currentWeapon.allowInvoke)
        {
            Invoke("ResetShot", currentWeapon.timeBetweenShooting);
            currentWeapon.allowInvoke = false;
        }

        bulletsLeft = currentWeapon.bulletsLeft;
        totalBullets = currentWeapon.totalBullets;
    }

    private IEnumerator DelayedC4SpawnCmd()
    {
        yield return new WaitForSeconds(0.135f);

        // Спавним гранату на сервере
        GameObject C4Instance = Instantiate(activeClassGadget.gun.GetComponent<Gadget>().GadgetObject, activeClassGadget.gun.attackPoint.position, Quaternion.Euler(-90, 0, 180));
        // Синхронизируем объект по сети
        NetworkServer.Spawn(C4Instance);
        C4GameObjects.Add(C4Instance);
        C4Instance.GetComponent<C4>().localPlayer = this;

        // Получаем Rigidbody гранаты
        Rigidbody rb = C4Instance.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Базовое направление броска: вперёд + небольшой подъём
            Vector3 throwDirection = granateInstantiatePosition.forward + Vector3.up * 0.2f;

            // Учитываем скорость игрока (берём с сервера)
            Vector3 playerVelocity = GetComponent<CharacterController>().velocity;

            // Рассчитываем итоговую скорость
            Vector3 totalVelocity = throwDirection.normalized * 32 + playerVelocity;

            // Применяем импульс на сервере
            rb.AddForce(totalVelocity, ForceMode.Impulse);
        }
    }

    private void GranateInstantSpawn()
    {
        GameObject granateInstance = Instantiate(activeClassGadget.gun.bulletfakeBulletLocal, activeClassGadget.gun.attackPoint.position, Quaternion.identity);
        // Синхронизируем объект по сети
        NetworkServer.Spawn(granateInstance);

        granateInstance.GetComponent<GranateScript>().localPlayer = this;

        // Получаем Rigidbody гранаты
        Rigidbody rb = granateInstance.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Базовое направление броска: вперёд + небольшой подъём
            Vector3 throwDirection = granateInstantiatePosition.forward + Vector3.up * 0.2f;

            // Учитываем скорость игрока (берём с сервера)
            Vector3 playerVelocity = GetComponent<CharacterController>().velocity;

            // Рассчитываем итоговую скорость
            Vector3 totalVelocity = throwDirection.normalized * 60f + playerVelocity;

            // Применяем импульс на сервере
            rb.AddForce(totalVelocity, ForceMode.Impulse);
        }
    }

    [ClientRpc]
    public void bulletsSyncRpc(int bulletsLeft, int totalBullets)
    {
        currentWeapon.bulletsLeft = bulletsLeft;
        currentWeapon.totalBullets = totalBullets;
    }

    [ClientRpc]
    private void ShootClientRpc()
    {
        currentWeapon.animatorHands.SetTrigger("Shot");
        currentWeapon.animatorGun.SetTrigger("Shot");
        PersonActiveWeapon.SetTrigger("Shot");
        PersonHands.SetTrigger("Shot");
        cameraShaker.ShakeCamera();
        //cameraShakerAnimation.SetTrigger("Shot");
    }

    [ClientRpc]
    private void ShootClientC4Rpc()
    {
        currentWeapon.animatorHands.SetTrigger("Shot");
        currentWeapon.animatorGun.SetTrigger("Shot");
        PersonActiveWeapon.SetTrigger("Shot");
        PersonHands.SetTrigger("Shot");
        //cameraShakerAnimation.SetTrigger("Shot");
    }

    [ClientRpc]
    private void ShootLastClientRpc()
    {
        currentWeapon.animatorHands.SetTrigger("Shot_Last");
        currentWeapon.animatorGun.SetTrigger("Shot_Last");
        PersonActiveWeapon.SetTrigger("Shot");
        PersonHands.SetTrigger("Shot");
        cameraShaker.ShakeCamera();
        //cameraShakerAnimation.SetTrigger("Shot");
    }

    [ClientRpc]
    private void RecoilHighClientRpc()
    {
        if (isLocalPlayer)
        {
            currentWeapon.proceduralRecoil.RecoilHigh();
        }
    }

    [ClientRpc]
    private void RecoilLowClientRpc()
    {
        if (isLocalPlayer)
        {
            currentWeapon.proceduralRecoil.RecoilLow();
        }
    }

    [ClientRpc]
    private void RecoilFireClientRpc()
    {
        if (isLocalPlayer)
        {
            currentWeapon.Recoil.RecoilFire();
        }
    }

    private void SpawnBullet(GameObject bullet, Vector3 direction)
    {
        GameObject currentBullet = Instantiate(currentWeapon.bullet, currentWeapon.BoomTarget.transform.position, Quaternion.identity);
        Bullet bulletComponent = currentBullet.GetComponent<Bullet>();
        // 2. ВАЖНО: Настраиваем игнорирование коллизий ДЛЯ СЕРВЕРА прямо сейчас
        // Это защитит Хоста мгновенно
        Collider bulletCollider = currentBullet.GetComponent<Collider>();
        Collider[] myColliders = cachedPlayerColliders;

        foreach (var myCol in myColliders)
        {
            Physics.IgnoreCollision(bulletCollider, myCol, true);
        }

        // 3. ВАЖНО: Задаем SyncVar (owner) ДО спавна!
        // Mirror упакует это значение и отправит клиентам вместе с созданием пули.
        bulletComponent.owner = this;
        NetworkServer.Spawn(currentBullet);

        bulletComponent.Initialize(direction);
        //RpcSpawnFakeBulletLocally(direction);
        //RpcSpawnFakeBulletForOthers(direction);
    }

    [ClientRpc]
    private void RpcSpawnFakeBulletLocally(Vector3 direction)
    {
        if (isLocalPlayer)
        {
            GameObject currentBullet = Instantiate(currentWeapon.bulletfakeBulletLocal, currentWeapon.BoomTarget.transform.position, Quaternion.identity);
            FakeBullet bulletComponent = currentBullet.GetComponent<FakeBullet>();

            Collider bulletCollider = currentBullet.GetComponent<Collider>();
            Collider[] myColliders = cachedPlayerColliders;

            foreach (var myCol in myColliders)
            {
                Physics.IgnoreCollision(bulletCollider, myCol, true);
            }


            bulletComponent.direction = direction;
        }
    }

    [ClientRpc]
    private void RpcSpawnFakeBulletForOthers(Vector3 direction)
    {
        if (!isLocalPlayer)
        {
            GameObject currentBullet = Instantiate(currentWeapon.bulletfakeBulletGlobal, fakeWeapon.BoomTarget.transform.position, Quaternion.identity);
            FakeBullet bulletComponent = currentBullet.GetComponent<FakeBullet>();
            bulletComponent.direction = direction;

            ParticleSystem boomEffect = Instantiate(currentWeapon.Boom, fakeWeapon.BoomTarget.transform.position, Quaternion.identity, fakeWeapon.transform);
            boomEffect.gameObject.transform.SetParent(fakeWeapon.BoomTarget.transform);
        }
    }
    [ClientRpc]
    private void InstantiateBoomLocalClientRpc()
    {
        if (isLocalPlayer)
        {
            ParticleSystem boomEffect = Instantiate(currentWeapon.Boom, currentWeapon.BoomTarget.transform.position, Quaternion.identity, gameObject.transform);
            boomEffect.gameObject.transform.SetParent(currentWeapon.transform);
        }
    }

    private void ResetShot()
    {
        if (!currentWeapon.allowButtonHold)
        {
            // Запускаем корутину для ожидания отпускания кнопки
            StartCoroutine(WaitForShootingEnd());
        }
        else
        {
            currentWeapon.readyToShoot = true;
            currentWeapon.allowInvoke = true;
        }
    }
    private IEnumerator WaitForShootingEnd()
    {
        // Ожидаем, пока кнопка стрельбы не будет отпущена
        while (serverIsShooting)
        {
            yield return null; // Пропускаем кадр
        }

        // После отпускания кнопки сбрасываем флаги
        currentWeapon.readyToShoot = true;
        currentWeapon.allowInvoke = true;
    }
    private void Reload()
    {
        if ((currentWeapon.bulletsLeft == currentWeapon.magazineSize) || !(currentWeapon.totalBullets > 0)) return;

        if (!currentWeapon.isShotgun || currentWeapon.gameObject.name == "Toz34")
        {
            CmdStartReload(); // true для полной перезарядки
        }

        if (currentWeapon.isShotgun && currentWeapon.gameObject.name != "Toz34")
        {
            if (currentWeapon.bulletsLeft == 0)
            {
                currentWeapon.animatorHands.SetTrigger("Reload_Full");
                currentWeapon.animatorHands.SetBool("Reload", true);
                currentWeapon.animatorGun.SetTrigger("Reload_Full");
                currentWeapon.animatorGun.SetBool("Reload", true);
                currentWeapon.FullReloadPlay();
                //ReloadFullClientRpc();
            }
            else
            {
                currentWeapon.animatorHands.SetTrigger("Reload_Partial");
                currentWeapon.animatorHands.SetBool("Reload", true);
                currentWeapon.animatorGun.SetTrigger("Reload_Partial");
                currentWeapon.animatorGun.SetBool("Reload", true);
                currentWeapon.PartialReloadPlay();
                //ReloadPartialClientRpc();
            }
        }
    }

    private void CmdStartReload()
    {
        // Определение типа перезарядки на сервере
        bool isFullReload = currentWeapon.bulletsLeft == 0;
        if (isFullReload)
        {
            currentWeapon.animatorHands.SetTrigger("Reload_Full");
            currentWeapon.animatorGun.SetTrigger("Reload_Full");
            PersonActiveWeapon.SetTrigger("Reload");
            PersonHands.SetTrigger("Reload");
            FullReloadPlay(); // Предполагается, что это метод для проигрывания звука
        }
        else
        {
            currentWeapon.animatorHands.SetTrigger("Reload_Partial");
            currentWeapon.animatorGun.SetTrigger("Reload_Partial");
            PersonActiveWeapon.SetTrigger("Reload");
            PersonHands.SetTrigger("Reload");
            PartialReloadPlay(); // Предполагается, что это метод для проигрывания звука
        }
        // Вызов RPC для синхронизации анимации и звуков
        RpcReload(isFullReload);
        // Завершение перезарядки через заданное время
        Invoke(nameof(ReloadFinished), currentWeapon.reloadTime);

    }

    [ClientRpc] // Вызывается на сервере, выполняется на клиентах
    private void RpcReload(bool isFullReload)
    {
        // Проигрывание анимации и звуков перезарядки на клиентах
        if (isFullReload)
        {
            currentWeapon.animatorHands.SetTrigger("Reload_Full");
            currentWeapon.animatorGun.SetTrigger("Reload_Full");
            PersonActiveWeapon.SetTrigger("Reload");
            PersonHands.SetTrigger("Reload");
            FullReloadPlay(); // Предполагается, что это метод для проигрывания звука
        }
        else
        {
            currentWeapon.animatorHands.SetTrigger("Reload_Partial");
            currentWeapon.animatorGun.SetTrigger("Reload_Partial");
            PersonActiveWeapon.SetTrigger("Reload");
            PersonHands.SetTrigger("Reload");
            PartialReloadPlay(); // Предполагается, что это метод для проигрывания звука
        }
    }

    [Server] // Выполняется только на сервере
    private void ReloadFinished()
    {
        // 1. Считаем, сколько патронов не хватает до полного магазина
        int needed = currentWeapon.magazineSize - currentWeapon.bulletsLeft;

        // 2. Определяем, сколько реально зарядим.
        // Функция Min берет меньшее из двух чисел.
        // Если "надо 30", а "в запасе 5" -> вернет 5.
        // Если "надо 30", а "в запасе 100" -> вернет 30.
        int amountToLoad = Mathf.Min(needed, currentWeapon.totalBullets);

        // 3. Перекладываем патроны
        currentWeapon.bulletsLeft += amountToLoad;   // Добавляем в магазин
        currentWeapon.totalBullets -= amountToLoad;  // Забираем из запаса

        // 4. Обновляем сетевые переменные (SyncVars)
        bulletsLeft = currentWeapon.bulletsLeft;
        totalBullets = currentWeapon.totalBullets;

        // 5. Выключаем флаг перезарядки
        currentWeapon.reloading = false;
    }

    [Command(requiresAuthority = false)]
    private void UpdateAllWeaponHoldersUI()
    {
        ammoText.text = currentWeapon.bulletsLeft.ToString();
        totalAmmoText.text = currentWeapon.totalBullets.ToString();

        bulletsLeft = currentWeapon.bulletsLeft;
        totalBullets = currentWeapon.totalBullets;

        mainWeaponUI.totalPatrons.text = mainActiveWeapon.gun.bulletsLeft.ToString();

        secondWeaponUI.totalPatrons.text = secondActiveWeapon.gun.bulletsLeft.ToString();

        classGadgetUI.totalPatrons.text = activeClassGadget.gun.bulletsLeft.ToString();

        UpdateAllWeaponHoldersUIRpc();
    }
    [ClientRpc]
    private void UpdateAllWeaponHoldersUIRpc()
    {
        ammoText.text = currentWeapon.bulletsLeft.ToString();
        totalAmmoText.text = currentWeapon.totalBullets.ToString();

        bulletsLeft = currentWeapon.bulletsLeft;
        totalBullets = currentWeapon.totalBullets;

        int totalPatrons = mainActiveWeapon.gun.bulletsLeft + mainActiveWeapon.gun.totalBullets;
        mainWeaponUI.totalPatrons.text = totalPatrons.ToString();

        totalPatrons = secondActiveWeapon.gun.bulletsLeft + secondActiveWeapon.gun.totalBullets;
        secondWeaponUI.totalPatrons.text = totalPatrons.ToString();

        totalPatrons = activeClassGadget.gun.bulletsLeft + activeClassGadget.gun.totalBullets;
        classGadgetUI.totalPatrons.text = totalPatrons.ToString();
    }

    [TargetRpc]
    public void EnabledUI()
    {
        playerUI.canvasGroup.alpha = 1f;
    }

    [Command]
    public void CmdEnableUI()
    {
        //  Отправляем сообщение только локальному игроку 
        EnabledUI();
    }
    private void OnBulletsLeftChanged(int oldValue, int newValue)
    {
        UpdateAmmoUI(newValue);
        //UpdateAllWeaponHoldersUI();
    }

    private void OnTotalBulletsChanged(int oldValue, int newValue)
    {
        UpdateTotalAmmoUI(newValue);
        //UpdateAllWeaponHoldersUI();
    }

    [Command(requiresAuthority = false)]
    private void UpdateAmmoUI(int currentAmmo)
    {
        if (ammoText != null)
        {
            ammoText.text = currentAmmo.ToString();

            int totalPatrons = mainActiveWeapon.gun.bulletsLeft + mainActiveWeapon.gun.totalBullets;
            mainWeaponUI.totalPatrons.text = totalPatrons.ToString();

            totalPatrons = secondActiveWeapon.gun.bulletsLeft + secondActiveWeapon.gun.totalBullets;
            secondWeaponUI.totalPatrons.text = totalPatrons.ToString();

            totalPatrons = activeClassGadget.gun.bulletsLeft + activeClassGadget.gun.totalBullets;
            classGadgetUI.totalPatrons.text = totalPatrons.ToString();

            UpdateAmmoUIRpc(currentAmmo);
        }
    }
    [ClientRpc]
    private void UpdateAmmoUIRpc(int currentAmmo)
    {
        if (ammoText != null)
        {
            ammoText.text = currentAmmo.ToString();

            int totalPatrons = mainActiveWeapon.gun.bulletsLeft + mainActiveWeapon.gun.totalBullets;
            mainWeaponUI.totalPatrons.text = totalPatrons.ToString();

            totalPatrons = secondActiveWeapon.gun.bulletsLeft + secondActiveWeapon.gun.totalBullets;
            secondWeaponUI.totalPatrons.text = totalPatrons.ToString();

            totalPatrons = activeClassGadget.gun.bulletsLeft + activeClassGadget.gun.totalBullets;
            classGadgetUI.totalPatrons.text = totalPatrons.ToString();
        }
    }

    // Обновляем UI для общего количества патронов
    private void UpdateTotalAmmoUI(int totalAmmo)
    {
        if (totalAmmoText != null)
        {
            totalAmmoText.text = totalAmmo.ToString();

            int totalBullets = mainActiveWeapon.gun.totalBullets + mainActiveWeapon.gun.bulletsLeft;
            mainWeaponUI.totalPatrons.text = totalBullets.ToString();

            totalBullets = secondActiveWeapon.gun.totalBullets + secondActiveWeapon.gun.bulletsLeft;
            secondWeaponUI.totalPatrons.text = totalBullets.ToString();

            totalBullets = activeClassGadget.gun.totalBullets;
            classGadgetUI.totalPatrons.text = totalBullets.ToString();
        }
    }

    private void WeaponScript()
    {
        if (true)
        {
            if (serverIsReloading && !isVault && !currentWeapon.reloading && !(currentWeapon.bulletsLeft == currentWeapon.magazineSize) && (currentWeapon.totalBullets > 0))
            {
                currentWeapon.reloading = true;
                Reload();

                currentWeapon.animatorHands.ResetTrigger("Shot");
                currentWeapon.animatorGun.ResetTrigger("Shot");
                currentWeapon.animatorHands.ResetTrigger("Shot_Last");
                currentWeapon.animatorGun.ResetTrigger("Shot_Last");
                //cameraShakerAnimation.ResetTrigger("Shot");

                PersonActiveWeapon.ResetTrigger("Shot");
                PersonHands.ResetTrigger("Shot");

            }
            if (serverIsShooting && currentWeapon.allowButtonHold == true && !currentWeapon.reloading && !isVault && !serverIsBlockShooting)
            {
                if (currentWeapon.isShotgun)
                {
                    ShootRequestShotGun();
                }
                else if (currentWeapon.isGranateLauncher)
                {
                    ShootRequestGranate();
                }
                else if (currentWeapon.isC4)
                {
                    ActivateC4Explosion();
                }
                else
                {
                    ShootRequestDefault();
                }
            }
            if (serverIsShooting && currentWeapon.allowButtonHold == false && !currentWeapon.reloading && !serverIsReloading && !isVault && !serverIsBlockShooting)
            {
                if (currentWeapon.isShotgun)
                {
                    ShootRequestShotGun();
                }
                else if (currentWeapon.isGranateLauncher)
                {
                    ShootRequestGranate();
                }
                else if (currentWeapon.isC4)
                {
                    ActivateC4Explosion();
                }
                else
                {
                    ShootRequestDefault();
                }
            }
            if (serverIsAiming && currentWeapon.allowButtonHold == false && !currentWeapon.reloading && !serverIsReloading && !isVault)
            {
                if (currentWeapon.isC4)
                {
                    InstantiateC4();
                }
            }
        }
        if (Time.time > mainActiveWeapon.gun.lastFireTime + mainActiveWeapon.gun.burstResetTime)
        {
            // Сбрасываем счетчик очереди, если давно не стреляли
            mainActiveWeapon.gun.shotsFiredInBurst = 0;

            // Быстрое восстановление точности (Lerp)
            // Вместо линейного вычитания, мы "стремимся" к minSpread
            mainActiveWeapon.gun.spread = Mathf.Lerp(mainActiveWeapon.gun.spread, 0f, Time.deltaTime * 5f);
        }

        secondActiveWeapon.gun.spread -= Time.deltaTime * 0.025f;
        secondActiveWeapon.gun.spread = Mathf.Clamp(secondActiveWeapon.gun.spread, 0f, secondActiveWeapon.gun.maxSpread);

        activeClassGadget.gun.spread -= Time.deltaTime * 0.025f;
        activeClassGadget.gun.spread = Mathf.Clamp(secondActiveWeapon.gun.spread, 0f, secondActiveWeapon.gun.maxSpread);

        RpcSyncWeaponSpread(mainActiveWeapon.gun.spread, secondActiveWeapon.gun.spread);
    }
    [ClientRpc]
    private void RpcSyncWeaponSpread(float mainSpread, float secondSpread)
    {

    }

    [Command(requiresAuthority = false)]
    private void CmdSwitchWeapon(int index)
    {
        if (!isThrowingGranate)
        {
            int oldIndex = currentWeaponIndex;
            currentWeaponIndex = index;

            OnWeaponIndexChanged(oldIndex, index);
        }
    }

    private IEnumerator ActivateWeapon(GameObject currentWeaponObject, GameObject newWeaponObject, Animator gunAnimator, Animator handsAnimator, int newValue, bool isActiveGlobalWeapon)
    {
        if (soundMixManager_Hands != null)
        {
            soundMixManager_Hands.AudioSource.volume = 0.55f;
            soundMixManager_Hands.invokeClip(3);
        }
        yield return new WaitForSeconds(0.315f);

        if (currentWeaponObject != null) currentWeaponObject.SetActive(false);
        if (newWeaponObject != null) newWeaponObject.SetActive(true);

        gunAnimator?.SetTrigger("Start");
        handsAnimator?.SetTrigger("Start");

        GunComponent targetComponent = null;

        if (newValue == 0) targetComponent = mainActiveWeapon;
        else if (newValue == 1) targetComponent = secondActiveWeapon;
        else if (newValue == 2) targetComponent = activeClassGadget;

        // 5. Применение логики к выбранному оружию
        if (targetComponent != null)
        {
            currentWeapon = targetComponent.gun;

            targetComponent.proceduralRecoil?.SetDefaultPosition();

            if (isLocalPlayer && currentWeapon?.StartSound != null)
            {
                currentWeapon.StartSound.Play();
            }
        }

        if (currentWeapon != null)
        {
            ammoText.text = currentWeapon.bulletsLeft.ToString();
            totalAmmoText.text = currentWeapon.totalBullets.ToString();
        }

        if (soundMixManager_Hands != null)
        {
            soundMixManager_Hands.AudioSource.volume = 0.55f;
            soundMixManager_Hands.invokeClip(3);
        }

        yield return new WaitForSeconds(0.115f);

        if (isActiveGlobalWeapon)
        {
            ChangeGlobalWeapon();
        }

        isAbleToShot = true;
        if (isLocalPlayer) CmdUpdateCurrentWeapon(newValue);
    }

    private IEnumerator UseGadget(GameObject currentWeaponObject, GameObject newWeaponObject, Animator gunAnimator, Animator handsAnimator, int newValue)
    {
        if (isServer && gadgetGameObject != null)
        {
            NetworkServer.Destroy(gadgetGameObject);
        }

        yield return new WaitForSeconds(0.2f);

        if (isLocalPlayer && activeClassGadget?.gun?.StartSound != null)
        {
            activeClassGadget.gun.StartSound.Play();
        }

        activeClassGadget?.proceduralRecoil?.SetDefaultPosition();

        ChangeGlobalWeapon();

        // 4. Переключение объектов
        if (currentWeaponObject != null) currentWeaponObject.SetActive(false);
        if (newWeaponObject != null) newWeaponObject.SetActive(true);

        // 5. Анимации и звук рук
        if (soundMixManager_Hands != null) soundMixManager_Hands.invokeClip(2);

        gunAnimator?.SetTrigger("Start");
        handsAnimator?.SetTrigger("Start");

        yield return new WaitForSeconds(0.715f);

        // 7. Логика применения
        if (activeClassGadget?.gun != null)
        {
            currentWeapon = activeClassGadget.gun;

            if (classGadgetUI != null && classGadgetUI.totalPatrons != null)
            {
                classGadgetUI.totalPatrons.text = activeClassGadget.gun.totalBullets.ToString();
            }

            if (activeClassGadget.gun.GetComponent<Gadget>() != null)
            {
                CmdSpawnGadget();
            }
        }

        CmdSwitchWeapon(0);
    }

    private void OnWeaponIndexChanged(int oldValue, int newValue)
    {
        if (newValue == 0 && mainActiveWeapon != null && mainWeapon != null)
        {
            isAbleToShot = false;

            if (currentWeapon != null)
            {
                currentWeapon.reloading = false;
                if (currentWeapon.animatorGun != null) currentWeapon.animatorGun.SetTrigger("Switch");
                if (currentWeapon.animatorHands != null) currentWeapon.animatorHands.SetTrigger("Switch");
            }

            if (mainWeaponUI == null || secondWeaponUI == null || classGadgetUI == null)
            {
                //Debug.LogError("OnWeaponIndexChanged: Один из UI компонентов is null!");
                return;
            }
            StartCoroutine(ActivateWeapon(currentWeapon?.aiming?.weaponSway?.gameObject, mainWeapon, mainActiveWeapon.gun?.animatorGun, mainActiveWeapon.gun?.animatorHands, newValue, true));
            //Debug.Log("OnWeaponIndexChanged: Запущена корутина ActivateWeapon для основного оружия");

            SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
            if (mainActiveWeapon.GetComponent<GunComponent>()?.gun?.HandsMesh != null)
            {
                playerHands = mainActiveWeapon.GetComponent<GunComponent>().gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
                ChangeHandsSkin(previousSkin);
                //Debug.Log("OnWeaponIndexChanged: Скин рук изменён");
            }

            mainWeaponUI.HolderPressed();
            secondWeaponUI.HolderUnpressed();
            classGadgetUI.HolderUnpressed();
        }
        else if (newValue == 1 && secondActiveWeapon != null && secondWeapon != null)
        {
            isAbleToShot = false;

            if (currentWeapon != null)
            {
                currentWeapon.reloading = false;
                if (currentWeapon.animatorGun != null) currentWeapon.animatorGun.SetTrigger("Switch");
                if (currentWeapon.animatorHands != null) currentWeapon.animatorHands.SetTrigger("Switch");
            }

            if (mainWeaponUI == null || secondWeaponUI == null || classGadgetUI == null)
            {
                //Debug.LogError("OnWeaponIndexChanged: Один из UI компонентов is null!");
                return;
            }
            StartCoroutine(ActivateWeapon(currentWeapon?.aiming?.weaponSway?.gameObject, secondWeapon, secondActiveWeapon.gun?.animatorGun, secondActiveWeapon.gun?.animatorHands, newValue, true));
            //Debug.Log("OnWeaponIndexChanged: Запущена корутина ActivateWeapon для второго оружия");

            SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
            if (secondActiveWeapon.GetComponent<GunComponent>()?.gun?.HandsMesh != null)
            {
                playerHands = secondActiveWeapon.GetComponent<GunComponent>().gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
                ChangeHandsSkin(previousSkin);
                //Debug.Log("OnWeaponIndexChanged: Скин рук изменён");
            }

            mainWeaponUI.HolderUnpressed();
            secondWeaponUI.HolderPressed();
            classGadgetUI.HolderUnpressed();
        }
        else if (newValue == 2 && activeClassGadget != null && classGadget != null)
        {
            if (!activeClassGadget.isGadget)
            {
                isAbleToShot = false;

                if (currentWeapon != null)
                {
                    currentWeapon.reloading = false;
                    if (currentWeapon.animatorGun != null) currentWeapon.animatorGun.SetTrigger("Switch");
                    if (currentWeapon.animatorHands != null) currentWeapon.animatorHands.SetTrigger("Switch");
                }

                if (mainWeaponUI == null || secondWeaponUI == null || classGadgetUI == null)
                {
                    //Debug.LogError("OnWeaponIndexChanged: Один из UI компонентов is null!");
                    return;
                }
                StartCoroutine(ActivateWeapon(currentWeapon?.aiming?.weaponSway?.gameObject, classGadget, activeClassGadget.gun?.animatorGun, activeClassGadget.gun?.animatorHands, newValue, true));
                //Debug.Log("OnWeaponIndexChanged: Запущена корутина ActivateWeapon для гаджета (оружие)");

                SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
                if (activeClassGadget.GetComponent<GunComponent>()?.gun?.HandsMesh != null)
                {
                    playerHands = activeClassGadget.GetComponent<GunComponent>().gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
                    ChangeHandsSkin(previousSkin);
                    Debug.Log("OnWeaponIndexChanged: Скин рук изменён");
                }

                mainWeaponUI.HolderUnpressed();
                secondWeaponUI.HolderUnpressed();
                classGadgetUI.HolderPressed();
            }
            else
            {
                if (activeClassGadget.isGadget && activeClassGadget.gun.totalBullets > 0)
                {
                    activeClassGadget.gun.totalBullets--;
                    isAbleToShot = false;

                    if (currentWeapon != null)
                    {
                        currentWeapon.reloading = false;
                        if (currentWeapon.animatorGun != null) currentWeapon.animatorGun.SetTrigger("Switch");
                        if (currentWeapon.animatorHands != null) currentWeapon.animatorHands.SetTrigger("Switch");
                    }

                    if (mainWeaponUI == null || secondWeaponUI == null || classGadgetUI == null)
                    {
                        //Debug.LogError("OnWeaponIndexChanged: Один из UI компонентов is null!");
                        return;
                    }
                    StartCoroutine(UseGadget(currentWeapon?.aiming?.weaponSway?.gameObject, classGadget, activeClassGadget.gun?.animatorGun, activeClassGadget.gun?.animatorHands, newValue));
                    //Debug.Log("OnWeaponIndexChanged: Запущена корутина UseGadget");

                    SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
                    if (activeClassGadget.GetComponent<GunComponent>()?.gun?.HandsMesh != null)
                    {
                        playerHands = activeClassGadget.GetComponent<GunComponent>().gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
                        ChangeHandsSkin(previousSkin);
                        //Debug.Log("OnWeaponIndexChanged: Скин рук изменён");
                    }

                    mainWeaponUI.HolderUnpressed();
                    secondWeaponUI.HolderUnpressed();
                    classGadgetUI.HolderPressed();
                }
            }
        }

        //OnWeaponIndexChangedRpc(newValue);
    }
    [ClientRpc]
    private void OnWeaponIndexChangedRpc(int newValue)
    {
        if (currentWeapon != null)
        {
            currentWeapon.reloading = false;
            if (currentWeapon.animatorGun != null) currentWeapon.animatorGun.SetTrigger("Switch");
            if (currentWeapon.animatorHands != null) currentWeapon.animatorHands.SetTrigger("Switch");
            if (isLocalPlayer)
            {
                if (isLocalPlayer && currentWeapon.Switch != null) currentWeapon.Switch.Play();
            }
        }

        if (mainWeaponUI == null || secondWeaponUI == null || classGadgetUI == null)
        {
            Debug.LogError("OnWeaponIndexChanged: Один из UI компонентов is null!");
            return;
        }

        if (newValue == 0 && mainActiveWeapon != null && mainWeapon != null)
        {
            isAbleToShot = false;
            StartCoroutine(ActivateWeapon(currentWeapon?.aiming?.weaponSway?.gameObject, mainWeapon, mainActiveWeapon.gun?.animatorGun, mainActiveWeapon.gun?.animatorHands, newValue, false));
            Debug.Log("OnWeaponIndexChanged: Запущена корутина ActivateWeapon для основного оружия");

            SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
            if (mainActiveWeapon.GetComponent<GunComponent>()?.gun?.HandsMesh != null)
            {
                playerHands = mainActiveWeapon.GetComponent<GunComponent>().gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
                ChangeHandsSkin(previousSkin);
                Debug.Log("OnWeaponIndexChanged: Скин рук изменён");
            }

            mainWeaponUI.HolderPressed();
            secondWeaponUI.HolderUnpressed();
            classGadgetUI.HolderUnpressed();
        }
        else if (newValue == 1 && secondActiveWeapon != null && secondWeapon != null)
        {
            isAbleToShot = false;
            StartCoroutine(ActivateWeapon(currentWeapon?.aiming?.weaponSway?.gameObject, secondWeapon, secondActiveWeapon.gun?.animatorGun, secondActiveWeapon.gun?.animatorHands, newValue, false));
            Debug.Log("OnWeaponIndexChanged: Запущена корутина ActivateWeapon для второго оружия");

            SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
            if (secondActiveWeapon.GetComponent<GunComponent>()?.gun?.HandsMesh != null)
            {
                playerHands = secondActiveWeapon.GetComponent<GunComponent>().gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
                ChangeHandsSkin(previousSkin);
                Debug.Log("OnWeaponIndexChanged: Скин рук изменён");
            }

            mainWeaponUI.HolderUnpressed();
            secondWeaponUI.HolderPressed();
            classGadgetUI.HolderUnpressed();
        }
        else if (newValue == 2 && activeClassGadget != null && classGadget != null)
        {
            if (!activeClassGadget.isGadget)
            {
                isAbleToShot = false;
                StartCoroutine(ActivateWeapon(currentWeapon?.aiming?.weaponSway?.gameObject, classGadget, activeClassGadget.gun?.animatorGun, activeClassGadget.gun?.animatorHands, newValue, false));
                Debug.Log("OnWeaponIndexChanged: Запущена корутина ActivateWeapon для гаджета (оружие)");

                SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
                if (activeClassGadget.GetComponent<GunComponent>()?.gun?.HandsMesh != null)
                {
                    playerHands = activeClassGadget.GetComponent<GunComponent>().gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
                    ChangeHandsSkin(previousSkin);
                    Debug.Log("OnWeaponIndexChanged: Скин рук изменён");
                }

                mainWeaponUI.HolderUnpressed();
                secondWeaponUI.HolderUnpressed();
                classGadgetUI.HolderPressed();
            }
            else
            {
                if (activeClassGadget.gun.totalBullets > 0)
                {
                    isAbleToShot = false;
                    activeClassGadget.gun.totalBullets--;
                    Debug.Log("OnWeaponIndexChanged: Запущена корутина UseGadget");
                    if (currentWeapon != null)
                    {
                        currentWeapon.reloading = false;
                        if (currentWeapon.animatorGun != null) currentWeapon.animatorGun.SetTrigger("Switch");
                        if (currentWeapon.animatorHands != null) currentWeapon.animatorHands.SetTrigger("Switch");
                    }

                    if (mainWeaponUI == null || secondWeaponUI == null || classGadgetUI == null)
                    {
                        Debug.LogError("OnWeaponIndexChanged: Один из UI компонентов is null!");
                        return;
                    }
                    StartCoroutine(UseGadget(currentWeapon?.aiming?.weaponSway?.gameObject, classGadget, activeClassGadget.gun?.animatorGun, activeClassGadget.gun?.animatorHands, newValue));

                    SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
                    if (activeClassGadget.GetComponent<GunComponent>()?.gun?.HandsMesh != null)
                    {
                        playerHands = activeClassGadget.GetComponent<GunComponent>().gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
                        ChangeHandsSkin(previousSkin);
                        Debug.Log("OnWeaponIndexChanged: Скин рук изменён");
                    }

                    mainWeaponUI.HolderUnpressed();
                    secondWeaponUI.HolderUnpressed();
                    classGadgetUI.HolderPressed();
                }
            }
        }
    }
    [Command]
    private void CmdUpdateCurrentWeapon(int weaponIndex)
    {
        // Логика обновления currentWeapon на сервере остается прежней
        //Debug.Log($"CmdUpdateCurrentWeapon: Сервер обновляет currentWeapon для индекса {weaponIndex}");
        switch (weaponIndex)
        {
            case 0:
                if (mainActiveWeapon?.gun != null) currentWeapon = mainActiveWeapon.gun;
                break;
            case 1:
                if (secondActiveWeapon?.gun != null) currentWeapon = secondActiveWeapon.gun;
                break;
            case 2:
                if (activeClassGadget?.gun != null) currentWeapon = activeClassGadget.gun;
                break;
            default:
                //Debug.LogError($"CmdUpdateCurrentWeapon: Неизвестный индекс {weaponIndex}");
                return;
        }

        bulletsLeft = currentWeapon.bulletsLeft;
        totalBullets = currentWeapon.totalBullets;

        if (currentWeapon.isShotgun || currentWeapon.isC4 || currentWeapon.isGranateLauncher)
        {
            crosspieceManager.ChangeCrossBacketsToShotgun();
        }
        else
        {
            crosspieceManager.ChangeCrossBacketsToDefault();
        }
        RpcUpdateCurrentWeapon(weaponIndex);
    }
    [ClientRpc]
    private void RpcUpdateCurrentWeapon(int weaponIndex)
    {
        // Логика обновления currentWeapon на клиенте остается прежней
        if (true) // Избегаем двойного вызова на хосте
        {
            //Debug.Log($"RpcUpdateCurrentWeapon: Клиент обновляет currentWeapon для индекса {weaponIndex}");
            switch (weaponIndex)
            {
                case 0:
                    if (mainActiveWeapon?.gun != null) currentWeapon = mainActiveWeapon.gun;
                    break;
                case 1:
                    if (secondActiveWeapon?.gun != null) currentWeapon = secondActiveWeapon.gun;
                    break;
                case 2:
                    if (activeClassGadget?.gun != null) currentWeapon = activeClassGadget.gun;
                    break;
            }
        }
    }

    [Command(requiresAuthority = false)]
    public void CmdSpawnGadget()
    {
        // Параметры луча
        Vector3 startPosition = gadgetTrigger.position;
        Vector3 direction = Vector3.down;
        float maxDistance = 10f;
        LayerMask mask = LayerMask.GetMask("Default");

        RaycastHit hit;

        if (Physics.Raycast(startPosition, direction, out hit, maxDistance, mask))
        {
            Vector3 spawnPosition = hit.point;

            // Получаем текущий поворот
            Quaternion currentRotation = smallVaultTrigger.rotation;

            // Добавляем 90 градусов по оси Y
            Quaternion additionalRotation = Quaternion.Euler(0, -90, 0);

            // Комбинируем повороты
            Quaternion spawnRotation = currentRotation * additionalRotation;

            GameObject GadgetInstance = Instantiate(activeClassGadget.gun.GetComponent<Gadget>().GadgetObject, spawnPosition, spawnRotation);
            NetworkServer.Spawn(GadgetInstance);

            gadgetGameObject = GadgetInstance;

            if (gadgetGameObject.GetComponent<MedicBox>())
            {
                gadgetGameObject.GetComponent<MedicBox>().localPlayer = this;
            }
            if (gadgetGameObject.GetComponent<AmmoBox>())
            {
                gadgetGameObject.GetComponent<AmmoBox>().localPlayer = this;
            }
            if (gadgetGameObject.GetComponent<Claymore>())
            {
                gadgetGameObject.GetComponent<Claymore>().localPlayer = this;
            }
        }
        else
        {
            Debug.LogWarning("Луч не попал ни в какую поверхность при попытке заспавнить MedicBox.");
        }
    }

    public void ChangeGlobalWeapon()
    {
        string globalKey = currentWeapon.name; // или mainActiveWeapon.gun.name
        if (PersonActiveWeapon != null)
            PersonActiveWeapon.gameObject.SetActive(false);

        if (!cachedGlobalWeapons.TryGetValue(globalKey, out GameObject globalGun) || globalGun == null)
        {
            GameObject weaponGlobalPrefab = LoadWeaponPrefabCached(globalKey + "/" + globalKey + "_Global");
            if (weaponGlobalPrefab != null)
            {
                GunComponentGlobal gunComp = weaponGlobalPrefab.GetComponent<GunComponentGlobal>();
                globalGun = Instantiate(gunComp.FakeGun, playerPerson.gunHolder);
                if (isLocalPlayer) SetLayerRecursively(globalGun, invisibleLayer);
                cachedGlobalWeapons[globalKey] = globalGun;
            }
        }
        else
        {
            globalGun.SetActive(true);
        }

        if (globalGun != null)
        {
            fakeWeapon = globalGun.GetComponent<FakeGun>(); // Берём с инстанса, а не с префаба!
            PersonActiveWeapon = globalGun.GetComponent<Animator>();
        }
    }

    [Command]
    private void OnGranatesCountChanged(int oldValue, int newValue)
    {
        GranatesCount.text = granatesCount.ToString();
        OnGranatesCountChangedRpc();
        if (isThrowingGranate)
        {
            if (isServer)
            {
                // Выполняется только на сервере
                StartCoroutine(DelayedGranateSpawnCmd());
            }
            // Вызываем RPC для всех клиентов, включая хост
            RpcStartGranateSpawn();
        }
    }

    [ClientRpc]
    private void OnGranatesCountChangedRpc()
    {
        GranatesCount.text = granatesCount.ToString();
    }

    [ClientRpc]
    private void RpcStartGranateSpawn()
    {
        if (!isLocalPlayer) return; // Выполняется только для локального игрока
        StartCoroutine(DelayedGranateSpawnRpc());
    }

    private IEnumerator DelayedGranateSpawnCmd()
    {
        mainWeaponAnimator.GetComponent<Animator>().SetBool("Hide", true);
        secondWeaponAnimator.GetComponent<Animator>().SetBool("Hide", true);
        classGadgetAnimator.GetComponent<Animator>().SetBool("Hide", true);

        soundMixManager_Granades.invokeClip(0);
        soundMixManager_Granades.invokeClipGlobal(0);

        PersonActiveWeapon.gameObject.SetActive(false);

        RuntimeAnimatorController originalAnimator = PersonHands.runtimeAnimatorController;
        PersonHands.runtimeAnimatorController = PersonGranates.runtimeAnimatorController;

        // Ждём указанную задержку
        yield return new WaitForSeconds(0.15f);
        soundMixManager_Granades.invokeClip(1);
        soundMixManager_Granades.invokeClipGlobal(1);
        yield return new WaitForSeconds(0.125f);
        GranatesCount.text = granatesCount.ToString();
        yield return new WaitForSeconds(0.0425f);
        // Спавним гранату на сервере
        GameObject granateInstance = Instantiate(granate, granateInstantiatePosition.position, granateInstantiatePosition.rotation);

        Collider bulletCollider = granateInstance.GetComponent<Collider>();
        Collider[] myColliders = cachedPlayerColliders;

        foreach (var myCol in myColliders)
        {
            Physics.IgnoreCollision(bulletCollider, myCol, true);
        }

        NetworkServer.Spawn(granateInstance);

        granateInstance.GetComponent<GranateScript>().localPlayer = this;

        // Получаем Rigidbody гранаты
        Rigidbody rb = granateInstance.GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Базовое направление броска: вперёд + небольшой подъём
            Vector3 throwDirection = granateInstantiatePosition.forward + Vector3.up * 0.2f;

            // Учитываем скорость игрока (берём с сервера)
            Vector3 playerVelocity = GetComponent<CharacterController>().velocity;

            // Рассчитываем итоговую скорость
            Vector3 totalVelocity = throwDirection.normalized * throwForce + playerVelocity;

            // Применяем импульс на сервере
            rb.AddForce(totalVelocity, ForceMode.Impulse);
        }
        yield return new WaitForSeconds(0.35f);
        soundMixManager_Granades.invokeClip(2);
        soundMixManager_Granades.invokeClipGlobal(2);
        mainWeaponAnimator.GetComponent<Animator>().SetBool("Hide", false);
        secondWeaponAnimator.GetComponent<Animator>().SetBool("Hide", false);
        classGadgetAnimator.GetComponent<Animator>().SetBool("Hide", false);

        PersonHands.runtimeAnimatorController = originalAnimator;
        playerPerson.BodySpine.GetComponent<Animator>().SetTrigger("Start");
        PersonActiveWeapon.gameObject.SetActive(true);
        yield return new WaitForSeconds(0.15f);
        isThrowingGranate = false;
    }

    private IEnumerator DelayedGranateSpawnRpc()
    {
        mainWeaponAnimator.GetComponent<Animator>().SetBool("Hide", true);
        secondWeaponAnimator.GetComponent<Animator>().SetBool("Hide", true);
        classGadgetAnimator.GetComponent<Animator>().SetBool("Hide", true);

        cameraShaker.enabled = false;

        cameraShakerAnsimation.SetTrigger("ThrowingGranate");

        PersonActiveWeapon.gameObject.SetActive(false);

        RuntimeAnimatorController originalAnimator = PersonHands.runtimeAnimatorController;
        PersonHands.runtimeAnimatorController = PersonGranates.runtimeAnimatorController;
        // Ждём указанную задержку
        yield return new WaitForSeconds(0.15f);

        yield return new WaitForSeconds(0.125f);
        granateHands.SetActive(true);
        yield return new WaitForSeconds(0.0425f);

        yield return new WaitForSeconds(0.315f);
        mainWeaponAnimator.GetComponent<Animator>().SetBool("Hide", false);
        secondWeaponAnimator.GetComponent<Animator>().SetBool("Hide", false);
        classGadgetAnimator.GetComponent<Animator>().SetBool("Hide", false);
        cameraShaker.enabled = true;
        granateHands.SetActive(false);
        PersonHands.runtimeAnimatorController = originalAnimator;
        playerPerson.BodySpine.GetComponent<Animator>().SetTrigger("Start");
        PersonActiveWeapon.gameObject.SetActive(true);
    }

    [Command]
    private void OnIsBurningChanged(bool oldValue, bool newValue)
    {
        if (newValue)
        {
            cameraEffects.SetBool("Burning", true);
        }
        else
        {
            cameraEffects.SetBool("Burning", false);
        }
    }

    [Command(requiresAuthority = false)]
    void CmdStartCrouch()
    {
        RpcStartCrouch();
    }

    [Command(requiresAuthority = false)]
    void CmdStopCrouch()
    {
        RpcStopCrouch();
    }
    [ClientRpc]
    void RpcStartCrouch()
    {
        // Stop any existing coroutine
        if (currentCrouchCoroutine != null) StopCoroutine(currentCrouchCoroutine);
        currentCrouchCoroutine = StartCoroutine(CrouchTransition(standingHeight, crouchHeight, standingCenter, crouchingCenter, standingCameraY, crouchingCameraY, standingWeaponRotation, crouchingWeaponRotation));
    }

    [ClientRpc]
    void RpcStopCrouch()
    {
        if (currentCrouchCoroutine != null) StopCoroutine(currentCrouchCoroutine);
        currentCrouchCoroutine = StartCoroutine(CrouchTransition(crouchHeight, standingHeight, crouchingCenter, standingCenter, crouchingCameraY, standingCameraY, crouchingWeaponRotation, standingWeaponRotation));
    }

    IEnumerator CrouchTransition(float startHeight, float targetHeight, Vector3 startCenter, Vector3 targetCenter, float startCameraY, float targetCameraY, Quaternion startWeaponRotation, Quaternion targetWeaponRotation)
    {
        float elapsedTime = 0f;
        float transitionDuration = 0.25f; // Adjust as needed

        Vector3 initialCameraPosition = (playerBodyCam != null) ? playerBodyCam.localPosition : Vector3.zero;
        Vector3 initialWeaponPosition = (weaponsHolder != null) ? weaponsHolder.localPosition : Vector3.zero;
        Quaternion initialWeaponRotation = (weaponsHolder != null) ? weaponsHolder.localRotation : Quaternion.identity;

        // Оставим дугу из предыдущего примера, если она нужна
        float arcHeight = 0.03f;

        while (elapsedTime < transitionDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / transitionDuration);

            // *** НАЧАЛО ИЗМЕНЕНИЙ ***

            // 1. Создаем сглаженный "t" для плавного движения
            float smoothedT = t * t * (3f - 2f * t); // SmoothStep формула
                                                     // Альтернативный вариант с использованием синуса:
                                                     // float smoothedT = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI);


            // 2. Используем 'smoothedT' вместо 't' для всех расчетов Lerp
            characterController.height = Mathf.Lerp(startHeight, targetHeight, smoothedT);
            characterController.center = Vector3.Lerp(startCenter, targetCenter, smoothedT);

            // Для дуги используем оригинальный 't', т.к. синус уже дает плавность
            float arcOffset = Mathf.Sin(t * Mathf.PI) * -arcHeight;

            if (playerBodyCam != null)
            {
                // Применяем сглаженный 'smoothedT' для основной траектории
                float cameraY = Mathf.Lerp(startCameraY, targetCameraY, smoothedT);
                playerBodyCam.localPosition = new Vector3(initialCameraPosition.x, cameraY + arcOffset, initialCameraPosition.z);
            }

            if (weaponsHolder != null)
            {
                Vector3 targetWeaponPosition = new Vector3(0.09460282f, 0.3187131f, (targetHeight == crouchHeight ? -0.01005333f : 0.03405333f));
                Vector3 lerpedPosition = Vector3.Lerp(initialWeaponPosition, targetWeaponPosition, smoothedT);

                lerpedPosition.y += arcOffset; // Добавляем дугу
                weaponsHolder.localPosition = lerpedPosition;

                weaponsHolder.localRotation = Quaternion.Lerp(initialWeaponRotation, targetWeaponRotation, smoothedT);
            }

            // *** КОНЕЦ ИЗМЕНЕНИЙ ***

            yield return null;
        }

        // Ensure final values are set to avoid slight discrepancies after interpolation.
        characterController.height = targetHeight;
        characterController.center = targetCenter;

        if (playerBodyCam != null)
        {
            Vector3 finalCameraPosition = playerBodyCam.localPosition;
            finalCameraPosition.y = targetCameraY;
            playerBodyCam.localPosition = finalCameraPosition;
        }

        if (weaponsHolder != null)
        {
            weaponsHolder.localPosition = new Vector3(0.09460282f, 0.3187131f, (targetHeight == crouchHeight ? -0.01005333f : 0.03405333f));
            weaponsHolder.localRotation = targetWeaponRotation;
        }

        currentCrouchCoroutine = null;
    }
    private void Movement()
    {
        float acceleration = 20f;
        speed = CalculateSpeed();

        if (serverIsCrouching)
        {
            walkSpeed = baseWalkSpeed * (3.15f / 4f);
            runSpeed = baseRunSpeed * (6f / 7f);
        }
        else
        {
            walkSpeed = baseWalkSpeed;
            runSpeed = baseRunSpeed;
        }

        if (isLocalPlayer)
        {
            UpdateWind();
        }
        LandingEffect(isGround, speed);

        Vector3 forwardMovement = playerPerson.playerLegs.transform.forward * serverVertInput;
        Vector3 rightMovement = playerPerson.playerLegs.transform.right * serverHorizInput;

        // Было:
        // Vector3 targetHorizontalMove = Vector3.ClampMagnitude(forwardMovement + rightMovement, 1.0f);

        Vector3 combinedDir = forwardMovement + rightMovement;
        if (combinedDir.sqrMagnitude > 1f)
        {
            combinedDir.Normalize();
        }
        Vector3 targetHorizontalMove = combinedDir;


        if (serverSlideInput && isRunning && characterController.isGrounded && !isSliding && Time.time > lastSlideTime + slideCooldown)
        {
            StartSlide(targetHorizontalMove);
        }

        if (isSliding)
        {
            // Уменьшаем скорость (трение)
            currentSlideSpeed -= slideFriction * Time.deltaTime;

            // Если скорость упала ниже порога ИЛИ мы оторвались от земли (упали с обрыва)
            if (currentSlideSpeed <= slideEndSpeed || spacebarPressed)
            {
                StopSlide();
            }
        }

        zRotation = Mathf.Clamp(zRotation, -maxTiltAngle, maxTiltAngle);

        // Гравитация (стандартная логика)
        if (!characterController.isGrounded)
        {
            velocityCH.y += gravity * Time.deltaTime;
        }

        // Прижатие к земле
        if (characterController.isGrounded && velocityCH.y < 0 && !IsSliding() && !serverIsCrouching)
        {
            velocityCH.y = -4f;
        }

        if (characterController.isGrounded)
        {
            timeAfterJump = 0f;
        }
        else
        {
            timeAfterJump += Time.deltaTime;
        }

        isGround = characterController.isGrounded;

        if (serverIsJumping && timeAfterJump <= 0.225f && !isSliding)
        {
            timeAfterJump = 0.3f;
            serverIsJumping = false;
            RaycastHit hit;
            playerPerson.GetComponent<Animator>().SetTrigger("Jump");
            JumpingRpc();
            isFlyWhileJumping = true;

            velocityCH.y = Mathf.Sqrt(jumpForce * -2f * gravity);

            /*if (!isVault)
            {
                if (Physics.Raycast(smallVaultTrigger.position, Vector3.down, out hit))
                {
                    raycastDistance = hit.distance;
                    float heightDifference = transform.position.y - hit.point.y;

                    // Debug.Log(heightDifference);
                    if (!currentWeapon.reloading && isAbleToShot && raycastDistance <= 2.8f && Math.Abs(heightDifference) > 0.6f) // Добавьте небольшое допустимое отклонение (например, 0.1f), чтобы избежать проблем с точностью чисел с плавающей точкой.
                    {
                        StartCoroutine(LerpVaultSmall(hit.point, 0.45f));
                        VailtRpc(hit.point, 0.45f);

                        //smallVailtRpc(hit);
                        Debug.Log(heightDifference);
                    }
                }
            }
            if (!isVault && !serverIsCrouching)
            {
                if (Physics.Raycast(bigVaultTrigger.position, Vector3.down, out hit))
                {
                    raycastDistance = hit.distance;
                    float heightDifference = transform.position.y - hit.point.y;

                    // Debug.Log(heightDifference);
                    if (!currentWeapon.reloading && isAbleToShot && raycastDistance <= 2.8f && Math.Abs(heightDifference) > 0.6f) // Добавьте небольшое допустимое отклонение (например, 0.1f), чтобы избежать проблем с точностью чисел с плавающей точкой.
                    {
                        StartCoroutine(LerpVaultSmall(hit.point, 0.7f));
                        VailtRpc(hit.point, 0.75f);
                        //bigVailtRpc(hit);
                        Debug.Log(heightDifference);
                    }
                }
            }*/
        }
        serverIsJumping = false;


        // Проверка скольжения по склонам (Slope)
        bool isSlopeSliding = characterController.isGrounded && IsSliding() && !isSliding;

        Vector3 finalHorizontalVelocity;

        if (isSliding)
        {
            finalHorizontalVelocity = slideDirection * currentSlideSpeed;

            // Визуально и физически мы в приседе
            serverIsCrouching = true;
            isRunning = false; // Считаем что мы не бежим, а скользим
        }
        else if (isSlopeSliding)
        {
            Vector3 slideDirVector = new Vector3(hitNormal.x, -hitNormal.y, hitNormal.z);
            Vector3 slideVelocity = slideDirVector * 10f;
            Vector3 playerControl = targetHorizontalMove * currentMoveSpeed * 0.2f; // Чуть контроля
            finalHorizontalVelocity = slideVelocity + playerControl;

            serverIsJumping = false;
            isRunning = false;
        }
        else
        {
            if (serverIsSprinting)
            {
                currentMoveSpeed = Mathf.Lerp(currentMoveSpeed, runSpeed, Time.deltaTime * acceleration);
                isRunning = true;
            }
            else
            {
                currentMoveSpeed = Mathf.Lerp(currentMoveSpeed, walkSpeed, Time.deltaTime * acceleration);
                isRunning = false;
            }

            finalHorizontalVelocity = targetHorizontalMove * currentMoveSpeed;
        }

        Vector3 finalVelocity = (finalHorizontalVelocity * currentWeapon.speedModificator) + velocityCH;

        characterController.Move(finalVelocity * Time.deltaTime);

        if (isRunning == true && characterController.isGrounded == true && speed > 1)
        {
            soundMixManager_Walking.AudioSource.pitch = 1f;

            if (mainWeaponAnimator.activeInHierarchy)
            {
                mainWeaponAnimator.GetComponent<Animator>().SetBool("Run", true);
            }

            // Для второго оружия
            if (secondWeaponAnimator.activeInHierarchy)
            {
                secondWeaponAnimator.GetComponent<Animator>().SetBool("Run", true);
            }

            // Для гаджета
            if (classGadgetAnimator.activeInHierarchy)
            {
                classGadgetAnimator.GetComponent<Animator>().SetBool("Run", true);
            }
            crosspieceManager.SetPointActive();
            StartRunningShakeRpc();
        }
        else
        {
            soundMixManager_Walking.AudioSource.pitch = 1f;
            if (mainWeaponAnimator.activeInHierarchy)
            {
                mainWeaponAnimator.GetComponent<Animator>().SetBool("Run", false);
            }

            // Для второго оружия
            if (secondWeaponAnimator.activeInHierarchy)
            {
                secondWeaponAnimator.GetComponent<Animator>().SetBool("Run", false);
            }

            // Для гаджета
            if (classGadgetAnimator.activeInHierarchy)
            {
                classGadgetAnimator.GetComponent<Animator>().SetBool("Run", false);
            }
            crosspieceManager.SetCrosspieceActive();
            StopRunningShakeRpc();
        }

        if (characterController.isGrounded == true && speed > 1 && isRunning == false)
        {
            if (mainWeaponAnimator.activeInHierarchy)
            {
                mainWeaponAnimator.GetComponent<Animator>().SetBool("Walk", true);
            }

            // Для второго оружия
            if (secondWeaponAnimator.activeInHierarchy)
            {
                secondWeaponAnimator.GetComponent<Animator>().SetBool("Walk", true);
            }

            // Для гаджета
            if (classGadgetAnimator.activeInHierarchy)
            {
                classGadgetAnimator.GetComponent<Animator>().SetBool("Walk", true);
            }
            playerPerson.GetComponent<Animator>().SetBool("Walk", true);
            StartWalkingShakeRpc();
        }
        else
        {
            soundMixManager_Walking.AudioSource.pitch = 1.2f;
            if (mainWeaponAnimator.activeInHierarchy)
            {
                mainWeaponAnimator.GetComponent<Animator>().SetBool("Walk", false);
            }

            // Для второго оружия
            if (secondWeaponAnimator.activeInHierarchy)
            {
                secondWeaponAnimator.GetComponent<Animator>().SetBool("Walk", false);
            }

            // Для гаджета
            if (classGadgetAnimator.activeInHierarchy)
            {
                classGadgetAnimator.GetComponent<Animator>().SetBool("Walk", false);
            }
            StopWalkingShakeRpc();
            playerPerson.GetComponent<Animator>().SetBool("Walk", false);
        }

        if (characterController.isGrounded == false && !isThrowingGranate && !isVault && forceFlyAnim)
        {
            if (mainWeaponAnimator.activeInHierarchy)
            {
                mainWeaponAnimator.GetComponent<Animator>().SetBool("Fly", true);
            }

            // Для второго оружия
            if (secondWeaponAnimator.activeInHierarchy)
            {
                secondWeaponAnimator.GetComponent<Animator>().SetBool("Fly", true);
            }

            // Для гаджета
            if (classGadgetAnimator.activeInHierarchy)
            {
                classGadgetAnimator.GetComponent<Animator>().SetBool("Fly", true);
            }
        }
        else
        {
            if (mainWeaponAnimator.activeInHierarchy)
            {
                mainWeaponAnimator.GetComponent<Animator>().SetBool("Fly", false);
            }

            // Для второго оружия
            if (secondWeaponAnimator.activeInHierarchy)
            {
                secondWeaponAnimator.GetComponent<Animator>().SetBool("Fly", false);
            }

            // Для гаджета
            if (classGadgetAnimator.activeInHierarchy)
            {
                classGadgetAnimator.GetComponent<Animator>().SetBool("Fly", false);
            }
        }

        float interpolationSpeed = 10f; // Скорость интерполяции

        float targetSpeedMultiplier = isRunning ? 1.0f : 0.5f;
        currentSpeedMultiplier = Mathf.SmoothDamp(currentSpeedMultiplier, targetSpeedMultiplier, ref speedMultiplierVelocity, runWalkTransitionSpeed * Time.deltaTime);

        smoothHorizInput = Mathf.Lerp(smoothHorizInput, serverHorizInput, Time.deltaTime * interpolationSpeed);
        smoothVertInput = Mathf.Lerp(smoothVertInput, serverVertInput, Time.deltaTime * interpolationSpeed);

        // Clamp в диапазоне -1 до 1 для обеспечения корректности
        smoothHorizInput = Mathf.Clamp(smoothHorizInput, -1, 1);
        smoothVertInput = Mathf.Clamp(smoothVertInput, -1, 1);

        if (true)
        {
            // Считаем значения для аниматора на основе локального сглаживания
            horizAnimValue = smoothInputX * currentSpeedMultiplier;
            vertAnimValue = smoothInputY * currentSpeedMultiplier;

            // Твои клэмпы (Clamp)
            horizAnimValue = Mathf.Clamp(horizAnimValue, -1 / 2.35f, 1 / 2.35f);
            vertAnimValue = Mathf.Clamp(vertAnimValue, -1, 1);

            if (!isRunning)
            {
                horizAnimValue = Mathf.Clamp(horizAnimValue * 0.5f, -0.5f, 0.5f);
                vertAnimValue = Mathf.Clamp(vertAnimValue * 0.5f, -0.5f, 0.5f);
            }

            // Применяем
            playerPerson.GetComponent<Animator>().SetFloat("horizontal", horizAnimValue);
            playerPerson.GetComponent<Animator>().SetFloat("vertical", vertAnimValue);
        }
        // AnimationSyncRps();

        /*if (serverIsHealing && bandageCounts > 0 && hp < 100)
        {
            isHealing = true;
            bandageCounts--;
            Healing();
        }*/

        if ((!isGround && !serverIsAiming) || (isRunning == true && characterController.isGrounded == true && speed > 1 && serverIsAiming == false) || (isSliding))
        {
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, camera.fieldOfView + 0.7f, 10f * Time.deltaTime);
        }

        spacebarPressed = false;
    }
    [ClientRpc]
    public void AnimationSyncRps()
    {
        float horizAnimValue = smoothInputX * currentSpeedMultiplier;
        float vertAnimValue = smoothInputY * currentSpeedMultiplier;

        // Твои клэмпы (Clamp)
        horizAnimValue = Mathf.Clamp(horizAnimValue, -1 / 2.35f, 1 / 2.35f);
        vertAnimValue = Mathf.Clamp(vertAnimValue, -1, 1);

        if (!isRunning)
        {
            horizAnimValue = Mathf.Clamp(horizAnimValue * 0.5f, -0.5f, 0.5f);
            vertAnimValue = Mathf.Clamp(vertAnimValue * 0.5f, -0.5f, 0.5f);
        }

        // Применяем
        playerPerson.GetComponent<Animator>().SetFloat("horizontal", horizAnimValue);
        playerPerson.GetComponent<Animator>().SetFloat("vertical", vertAnimValue);
    }

    private void StartSlide(Vector3 direction)
    {
        isSliding = true;
        soundMixManager_Walking.invokeClip(23);
        sliding_effect.SetActive(true);
        // Если вектор движения почти ноль (стоим на месте), слайдим туда, куда смотрим камера
        if (direction.sqrMagnitude < 0.1f)
        {
            slideDirection = playerPerson.playerLegs.transform.forward;
        }
        else
        {
            slideDirection = direction.normalized;
        }

        currentSlideSpeed = slideStartSpeed; // Даем пинок скорости

        bool wasCrouching = serverIsCrouching;
        serverIsCrouching = true; // Меняем переменную

        if (isLocalPlayer && !wasCrouching)
        {
            serverIsCrouchingChanged(false, true);
        }
    }

    public void StopSlide()
    {
        isSliding = false;
        lastSlideTime = Time.time;
        sliding_effect.SetActive(false);
        // Умная проверка выхода:
        // Если над головой есть место (потолок далеко) -> Встаем
        // Если места нет -> Остаемся в приседе (serverIsCrouching остается true)

        if (CanStandUp())
        {
            bool wasCrouching = serverIsCrouching;
            serverIsCrouching = false; // Встаем

            // ПРИНУДИТЕЛЬНО запускаем вставание локально
            if (isLocalPlayer && wasCrouching)
            {
                serverIsCrouchingChanged(true, false);
            }
        }
        else
        {
            // Мы под препятствием! Не встаем.
            // Игрок автоматически перейдет в управление Crouch Walk на следующем кадре Update
        }
    }

    // Проверка: можно ли встать в полный рост?
    private bool CanStandUp()
    {
        // Пускаем луч вверх от ног на высоту стоячего персонажа + небольшой запас
        // standingHeight бери из своих переменных
        return !Physics.Raycast(transform.position, Vector3.up, standingHeight + 0.1f);
    }
    private bool IsSliding()
    {
        int movementMask = LayerMask.GetMask("Default");
        // Пускаем луч вниз, чтобы узнать наклон поверхности
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 2f, movementMask)) // 2f - длина луча, чуть больше высоты ног
        {
            hitNormal = hit.normal;
            float angle = Vector3.Angle(Vector3.up, hitNormal);

            // Если угол больше лимита в настройках контроллера - мы скользим
            return angle > characterController.slopeLimit && angle < 89f; // < 89 чтобы не скользить по стенам
        }
        return false;
    }

    // Метод для внешнего толчка (Джамп-пады, взрывы)
    public void LaunchPlayer(float force)
    {
        // 1. Сбрасываем текущую вертикальную скорость (чтобы не было конфликта с падением)
        velocityCH.y = 0;
        if (mainWeaponAnimator != null)
        {
            StartCoroutine(RestartFlyAnimation());
        }

        velocityCH.y = Mathf.Sqrt(force * -2f * gravity);

        // 3. Сбрасываем флаги, чтобы не мешало
        serverIsJumping = false;
        isSliding = false; // Отменяем подкат, если влетели в подкате

        // 4. (Важно) Немного приподнимаем игрока, чтобы isGrounded отключился мгновенно
        characterController.Move(Vector3.up * 0.1f);
    }

    private IEnumerator RestartFlyAnimation()
    {
        // 1. Принудительно ВЫКЛЮЧАЕМ
        forceFlyAnim = false;
        mainWeaponAnimator.GetComponent<Animator>().SetBool("Fly", false);

        // 2. Ждем ровно ОДИН кадр (этого достаточно, чтобы Аниматор сбросился)
        yield return null;

        // 3. ВКЛЮЧАЕМ заново (анимация стартанет с 0 секунды)
        forceFlyAnim = true;
        mainWeaponAnimator.GetComponent<Animator>().SetBool("Fly", true);

        // 4. Ждем твои 0.25 секунд (замена Invoke)
        yield return new WaitForSeconds(0.25f);

        // 5. Возвращаем как было
        //forceFlyAnim = false;
    }
    private void UpdateWind()
    {
        float currentSpeed = characterController.velocity.magnitude;

        float windFactor = Mathf.InverseLerp(minWindSpeed, maxWindSpeed, currentSpeed);

        float targetVolume = windFactor / 10;
        if (characterController.isGrounded)
        {
            targetVolume *= 0.3f; // На земле только легкий шум
        }

        highWind.volume = Mathf.Lerp(highWind.volume, targetVolume, Time.deltaTime * windLerpSpeed);

        float targetPitch = Mathf.Lerp(minPitch, maxPitch, windFactor);
        highWind.pitch = Mathf.Lerp(highWind.pitch, targetPitch, Time.deltaTime * windLerpSpeed);
    }

    private void LandingEffect(bool isGround, float currentSpeed)
    {
        if (!characterController.isGrounded)
        {
            fallSpeed = velocityCH.y;
        }

        if (characterController.isGrounded && !wasGroundedLastFrame)
        {
            if (fallSpeed < -11f)
            {
                PlayLandingEffect();
            }
        }

        wasGroundedLastFrame = characterController.isGrounded;
    }
    private void PlayLandingEffect()
    {
        if (landing_effect == null || legs_effects_targer == null)
            return;

        GameObject effect = null;

        for (int i = landingEffectPool.Count - 1; i >= 0; i--)
        {
            GameObject pooledEffect = landingEffectPool[i];

            // Если объект был уничтожен — удаляем его из списка
            if (pooledEffect == null)
            {
                landingEffectPool.RemoveAt(i);
                continue;
            }

            // Если объект выключен — используем повторно
            if (!pooledEffect.activeInHierarchy)
            {
                effect = pooledEffect;
                break;
            }
        }

        // Если свободного нет — создаём новый
        if (effect == null)
        {
            effect = Instantiate(
                landing_effect,
                legs_effects_targer.position,
                legs_effects_targer.rotation
            );

            effect.SetActive(false);
            landingEffectPool.Add(effect);
        }

        // Перемещаем эффект к месту приземления
        effect.transform.position = legs_effects_targer.position;
        effect.transform.rotation = legs_effects_targer.rotation;

        // Активируем
        effect.SetActive(true);

        // Через 2 секунды возвращаем в пул
        StartCoroutine(ReturnLandingEffect(effect));
    }

    private IEnumerator ReturnLandingEffect(GameObject effect)
    {
        yield return new WaitForSeconds(2f);

        if (effect != null)
            effect.SetActive(false);
    }

    [ClientRpc]
    public void JumpingRpc()
    {
        playerPerson.GetComponent<Animator>().SetTrigger("Jump");
    }

    [ClientRpc]
    public void VailtRpc(Vector3 hit, float time)
    {
        StartCoroutine(LerpVaultRpc(hit, time));
    }


    [ClientRpc]
    public void StartRunningShakeRpc()
    {
        cameraShaker.StartRunningShake();
    }

    [ClientRpc]
    public void StopRunningShakeRpc()
    {
        cameraShaker.StopRunningShake();
    }

    [ClientRpc]
    public void StartWalkingShakeRpc()
    {
        cameraShaker.StartWalkingShake();
    }

    [ClientRpc]
    public void StopWalkingShakeRpc()
    {
        cameraShaker.StopWalkingShake();
    }

    [Command(requiresAuthority = false)]
    public void CmdChangeMainWeapon(string newWeaponPath)
    {
        string oldPath = currentMainWeaponPrefabPath;
        currentMainWeaponPrefabPath = newWeaponPath; // Изменяем SyncVar на сервере

        ChangeMainWeaponLocal(oldPath, newWeaponPath);
    }
    [Command(requiresAuthority = false)]
    public void CmdChangeSecondWeapon(string newWeaponPath)
    {
        string oldPath = currentSecondWeaponPrefabPath;
        currentSecondWeaponPrefabPath = newWeaponPath; // Изменяем SyncVar на сервере

        ChangeSecondWeaponLocal(oldPath, newWeaponPath);
    }
    [Command(requiresAuthority = false)]
    public void CmdChangeClassGadget(string newWeaponPath)
    {
        string oldPath = currentClassGadgetPrefabPath;
        currentClassGadgetPrefabPath = newWeaponPath; // Изменяем SyncVar на сервере

        ChangeClassGadgetWeaponLocal(oldPath, newWeaponPath);
    }
    [Command(requiresAuthority = false)]
    public void CmdChangeGranade(string newWeaponPath)
    {
        string oldPath = currentGranadePrefabPath;
        currentGranadePrefabPath = newWeaponPath; // Изменяем SyncVar на сервере

        ChangeGranadeLocal(oldPath, newWeaponPath);
    }

    private void ChangeMainWeaponLocal(string oldPath, string newPath)
    {
        if (!cachedLocalWeapons.TryGetValue(newPath, out GunComponent mainWeaponHolder) || mainWeaponHolder == null)
        {
            GameObject prefab = LoadWeaponPrefabCached(newPath + "_Local");
            GameObject instance = Instantiate(prefab, mainWeaponAnimator.transform);
            SetLayerRecursively(instance, isLocalPlayer ? LayerMask.NameToLayer("Default") : invisibleLayer);
            mainWeaponHolder = instance.GetComponent<GunComponent>();
            cachedLocalWeapons[newPath] = mainWeaponHolder;
        }
        else
        {
            mainWeaponHolder.gameObject.SetActive(true);
        }

        if (mainWeaponHolder != null)
        {
            if (mainWeaponUI != null && mainWeaponHolder.gun != null)
            {
                mainWeaponUI.weapon_part_1.sprite = mainWeaponHolder.gun.weapon_part_1;
                mainWeaponUI.weapon_part_2.sprite = mainWeaponHolder.gun.weapon_part_2;
                CopyAimingVariables(mainWeaponHolder.aiming, mainActiveWeapon?.aiming);
                CopyProceduralRecoilVariables(mainWeaponHolder.proceduralRecoil, mainActiveWeapon?.proceduralRecoil);
                CopyGunVariables(mainWeaponHolder.gun, mainActiveWeapon?.gun);
            }

            SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
            playerHands = mainWeaponHolder.gun?.HandsMesh?.GetComponent<SkinnedMeshRenderer>();
            ChangeHandsSkin(previousSkin);
        }

        if (isLocalPlayer && currentWeapon?.Switch != null) currentWeapon.Switch.Play();

        GameObject weaponGlobalPrefabResource = Resources.Load<GameObject>(newPath + "_Global");

        mainActiveWeapon = mainWeaponHolder;

        int totalBullets = mainActiveWeapon.gun.totalBullets + mainActiveWeapon.gun.bulletsLeft;
        mainWeaponUI.totalPatrons.text = totalBullets.ToString();

        if (isClient)
        {
            CmdUpdateCurrentWeapon(0);
        }
        else
        {
            // Логика сервера: напрямую обновить currentWeapon
            currentWeaponIndex = 0; // Если это SyncVar
            if (mainActiveWeapon != null) currentWeapon = mainActiveWeapon.gun;
        }

        GameObject oldWeapon = PersonActiveWeapon.gameObject;
        PersonActiveWeapon.gameObject.SetActive(false);
        GameObject weaponGlobalPrefab = Resources.Load<GameObject>(mainActiveWeapon.gun.name + "/" + mainActiveWeapon.gun.name + "_Global");
        Debug.Log(mainActiveWeapon.gun.name + "/" + mainActiveWeapon.gun.name + "_Global");
        if (weaponGlobalPrefab != null)
        {
            GunComponentGlobal gunComponentGlobal = weaponGlobalPrefab.GetComponent<GunComponentGlobal>();
            playerPerson.BodySpine.GetComponent<Animator>().runtimeAnimatorController = gunComponentGlobal.armsAnimation.runtimeAnimatorController;
            playerPerson.BodySpine.GetComponent<Animator>().SetTrigger("Start"); 

            GameObject globalGun = Instantiate(gunComponentGlobal.FakeGun, playerPerson.gunHolder);
            if (isLocalPlayer)
            {
                SetLayerRecursively(globalGun, invisibleLayer);
            }
            Destroy(oldWeapon);
            fakeWeapon = gunComponentGlobal.FakeGun.GetComponent<FakeGun>();
            PersonActiveWeapon = globalGun.GetComponent<Animator>();
        }
    }


    private void ChangeSecondWeaponLocal(string oldPath, string newPath)
    {
        if (secondActiveWeapon != null) secondActiveWeapon.gameObject.SetActive(false);

        GameObject weaponLocalPrefabResource = Resources.Load<GameObject>(newPath + "_Local");

        GameObject weaponLocalPrefab = Instantiate(weaponLocalPrefabResource, secondWeaponAnimator.transform);

        if (!isLocalPlayer)
        {
            SetLayerRecursively(weaponLocalPrefab, invisibleLayer);
        }

        GunComponent secondWeaponHolder = weaponLocalPrefab.GetComponent<GunComponent>();

        secondWeaponUI.weapon_part_1.sprite = secondWeaponHolder.gun.weapon_part_1;
        secondWeaponUI.weapon_part_2.sprite = secondWeaponHolder.gun.weapon_part_2;
        CopyAimingVariables(secondWeaponHolder.aiming, secondActiveWeapon.aiming);
        CopyProceduralRecoilVariables(secondWeaponHolder.proceduralRecoil, secondActiveWeapon.proceduralRecoil);
        CopyGunVariables(secondWeaponHolder.gun, secondActiveWeapon.gun);

        SkinnedMeshRenderer previousSkin = playerHands.GetComponent<SkinnedMeshRenderer>();
        playerHands = secondWeaponHolder.gun.HandsMesh.GetComponent<SkinnedMeshRenderer>();
        ChangeHandsSkin(previousSkin);

        secondActiveWeapon = secondWeaponHolder;

        int totalBullets = secondActiveWeapon.gun.totalBullets + secondActiveWeapon.gun.bulletsLeft;
        secondWeaponUI.totalPatrons.text = totalBullets.ToString();
    }

    private void ChangeClassGadgetWeaponLocal(string oldPath, string newPath)
    {
        if (activeClassGadget != null) activeClassGadget.gameObject.SetActive(false);

        GameObject weaponLocalPrefabResource = Resources.Load<GameObject>(newPath + "_Local");

        GameObject weaponLocalPrefab = Instantiate(weaponLocalPrefabResource, classGadgetAnimator.transform);

        if (!isLocalPlayer)
        {
            SetLayerRecursively(weaponLocalPrefab, invisibleLayer);
        }
        else
        {
            SetLayerRecursively(weaponLocalPrefab, LayerMask.NameToLayer("Default"));
        }

        GunComponent gadgetHolder = weaponLocalPrefab.GetComponent<GunComponent>();

        classGadgetUI.weapon_part_1.sprite = gadgetHolder.gun.weapon_part_1;
        classGadgetUI.weapon_part_2.sprite = gadgetHolder.gun.weapon_part_2;

        // Копируем параметры только если они есть у старого гаджета
        if (activeClassGadget != null)
        {
            CopyAimingVariables(gadgetHolder.aiming, activeClassGadget.aiming);
            CopyProceduralRecoilVariables(gadgetHolder.proceduralRecoil, activeClassGadget.proceduralRecoil);
            CopyGunVariables(gadgetHolder.gun, activeClassGadget.gun);
        }

        SkinnedMeshRenderer previousSkin = playerHands?.GetComponent<SkinnedMeshRenderer>();
        playerHands = gadgetHolder.gun.HandsMesh?.GetComponent<SkinnedMeshRenderer>();

        ChangeHandsSkin(previousSkin);

        activeClassGadget = gadgetHolder;

        int totalBullets = activeClassGadget.gun.totalBullets;
        classGadgetUI.totalPatrons.text = totalBullets.ToString();

    }
    private void CopyAimingVariables(Aiming source, Aiming target)
    {
        if (source.scopes == null) source.scopes = target.scopes;
        if (source.mainWeaponTransform == null) source.mainWeaponTransform = target.mainWeaponTransform;
        if (source.weaponSway == null) source.weaponSway = target.weaponSway;
        if (source.camera == null) source.camera = target.camera;
        if (source.player == null) source.player = target.player;
    }

    private void CopyProceduralRecoilVariables(ProceduralRecoil source, ProceduralRecoil target)
    {
        if (source.player == null) source.player = target.player;
    }

    private void CopyGunVariables(Gun source, Gun target)
    {
        if (source.Player == null) source.Player = target.Player;
        if (source.fpsCam == null) source.fpsCam = target.fpsCam;
        if (source.fpsCamVirt == null) source.fpsCamVirt = target.fpsCamVirt;
        if (source.CurrentAmmoText == null) source.CurrentAmmoText = target.CurrentAmmoText;
        if (source.TotalAmmoText == null) source.TotalAmmoText = target.TotalAmmoText;
        if (source.Recoil == null) source.Recoil = target.Recoil;
    }

    [Command]
    private void ChangeGranadeLocal(string oldPath, string newPath)
    {
        GameObject weaponLocalPrefabResource = Resources.Load<GranateScript>(newPath + "_Local").gameObject;
        if (weaponLocalPrefabResource == null)
        {
            Debug.LogError($"ChangeMainWeaponLocal: Не удалось загрузить префаб {newPath}_Local");
            return;
        }

        granate = weaponLocalPrefabResource;
        granatesCount = granate.GetComponent<GranateScript>().maxCountOfGranates;
        iconGranate.sprite = granate.GetComponent<GranateScript>().icon;

        ChangeGranadeLocalRpc(newPath);
    }

    [ClientRpc]
    private void ChangeGranadeLocalRpc(string newPath)
    {
        GameObject weaponLocalPrefabResource = Resources.Load<GranateScript>(newPath + "_Local").gameObject;
        if (weaponLocalPrefabResource == null)
        {
            Debug.LogError($"ChangeMainWeaponLocal: Не удалось загрузить префаб {newPath}_Local");
            return;
        }

        granate = weaponLocalPrefabResource;
        granatesCount = granate.GetComponent<GranateScript>().maxCountOfGranates;
        iconGranate.sprite = granate.GetComponent<GranateScript>().icon;
    }

    IEnumerator LerpVaultSmall(Vector3 targetPosition, float duration)
    {
        if (!isVault)
        {
            mainWeaponAnimator.GetComponent<Animator>().SetTrigger("Vault");
            secondWeaponAnimator.GetComponent<Animator>().SetTrigger("Vault");
            classGadgetAnimator.GetComponent<Animator>().SetTrigger("Vault");
            currentWeapon.GetComponent<Animator>().SetTrigger("Removing");
            //cameraShakerAnimation.SetTrigger("Vault");
        }
        isVault = true;
        float time = 0;
        Vector3 startPosition = transform.position;
        float height = 0.5f; // Высота дуги, настрой под свою сцену

        while (time < duration)
        {
            float t = time / duration; // Нормализованное время (0 до 1)
                                       // Линейная интерполяция по X и Z
            Vector3 horizontalPosition = Vector3.Lerp(startPosition, targetPosition, t);
            // Парабола для Y: максимум в середине (t=0.5)
            float heightOffset = height * 4 * t * (1 - t); // Параболическая формула
                                                           // Учитываем начальную и конечную высоту
            float yPosition = Mathf.Lerp(startPosition.y, targetPosition.y, t) + heightOffset;

            transform.position = new Vector3(horizontalPosition.x, yPosition + 0.352f, horizontalPosition.z);
            time += Time.deltaTime;
            yield return null;
        }

        // Устанавливаем точную конечную позицию
        //transform.position = targetPosition;
        //mainWeaponAnimator.GetComponent<Animator>().SetBool("Vault", false);
        isVault = false;
        yield return new WaitForSeconds(0.2f);
        currentWeapon.GetComponent<Animator>().SetTrigger("Existing");
        soundMixManager_Hands.AudioSource.volume = 1f;
    }

    IEnumerator LerpVaultRpc(Vector3 targetPosition, float duration)
    {
        if (!isVault)
        {
            mainWeaponAnimator.GetComponent<Animator>().SetTrigger("Vault");
            secondWeaponAnimator.GetComponent<Animator>().SetTrigger("Vault");
            classGadgetAnimator.GetComponent<Animator>().SetTrigger("Vault");
            currentWeapon.GetComponent<Animator>().SetTrigger("Removing");
            //cameraShakerAnimation.SetTrigger("Vault");
        }
        soundMixManager_Hands.AudioSource.volume = 0.14f;
        soundMixManager_Hands.invokeClip(1);


        //mainWeaponAnimator.GetComponent<Animator>().SetBool("Vault", false);
        yield return new WaitForSeconds(duration + 0.075f);
        currentWeapon.GetComponent<Animator>().SetTrigger("Existing");
        soundMixManager_Hands.AudioSource.volume = 1f;
    }

    private void ChangeIsGround(bool oldValue, bool newValue)
    {
        if (newValue == true && isFlyWhileJumping == true)
        {
            isFlyWhileJumping = false;
            playerPerson.GetComponent<Animator>().SetTrigger("Down");
        }
    }

    private void OnBandageCountsChanged(int oldValue, int newValue)
    {
        UpdateBandageCountsUI(newValue);

        isBandagesFull();
    }
    private void UpdateBandageCountsUI(int hp)
    {
        if (bandageText != null)
        {
            bandageText.text = hp.ToString();
        }
    }

    private void OnisHealingChanged(bool oldValue, bool newValue)
    {
        UpdateisHealingUI(newValue);
    }
    private void UpdateisHealingUI(bool hp)
    {
        if (scrollbarHpScript != null)
        {
            if (hp)
            {
                cameraEffects.SetTrigger("Healing");
                scrollbarHpScript.switchColorHeal();
            }
            else
            {
                scrollbarHpScript.switchColorMain();
            }
        }
    }

    private void OnhpChanged(float oldValue, float newValue)
    {
        UpdateHpUI(oldValue, newValue);
    }

    private void UpdateHpUI(float oldHP, float newHP)
    {
        scrollbar.rectTransform.localScale = new Vector3(newHP / BaseHp, 0.19f, 1f);
        if (hpText != null && scrollbarHpScript != null)
        {
            hpText.text = ((int)newHP).ToString();
            scrollbar.rectTransform.localScale = new Vector3(newHP / BaseHp, 0.19f, 1f);
        }
        if (newHP <= 40 && !isHealing)
        {
            cameraEffects.SetTrigger("LowHP");
            soundMixManager_Health.invokeClip(0);
            soundMixManager_Health.AudioSource.loop = true;
        }
        if (!isHealing && newHP < oldHP)
        {
            SpawnHitIndicator();
        }
    }
    private void serverIsSpintintChanged(bool oldValue, bool newValue)
    {
        if (newValue == true)
        {
            serverIsBlockShooting = true;
        }
        if (newValue == false)
        {
            Invoke("serverIsBlockShootingDisable", 0.15f);
        }
    }

    private void serverIsBlockShootingDisable()
    {
        serverIsBlockShooting = false;
    }

    private void serverIsCrouchingChanged(bool oldValue, bool newValue)
    {
        // --- ЛОГИКА ФИЗИКИ (Нужна Везде: и на Сервере, и на Клиенте) ---
        if (newValue) // Сели
        {
            if (currentCrouchCoroutine != null) StopCoroutine(currentCrouchCoroutine);

            // Запускаем изменение высоты коллайдера
            currentCrouchCoroutine = StartCoroutine(CrouchTransition(standingHeight, crouchHeight, standingCenter, crouchingCenter, standingCameraY, crouchingCameraY, standingWeaponRotation, crouchingWeaponRotation));
        }
        else // Встали
        {
            if (currentCrouchCoroutine != null) StopCoroutine(currentCrouchCoroutine);

            currentCrouchCoroutine = StartCoroutine(CrouchTransition(crouchHeight, standingHeight, crouchingCenter, standingCenter, crouchingCameraY, standingCameraY, crouchingWeaponRotation, standingWeaponRotation));
        }
        if (playerPerson != null)
            playerPerson.GetComponent<Animator>().SetBool("Crouching", newValue);
        // --- ЛОГИКА ВИЗУАЛА И ЗВУКА (Только для Клиентов) ---
        // На сервере (isServerOnly) звуки и аниматор не нужны/могут вызвать ошибку
        if (!isServerOnly)
        {
            // Аниматор

            // Звуки
            if (soundMixManager_Walking != null)
            {
                if (newValue)
                {
                    soundMixManager_Walking.invokeClip(21);
                    soundMixManager_Walking.invokeClipGlobal(21);
                }
                else
                {
                    soundMixManager_Walking.invokeClip(22);
                    soundMixManager_Walking.invokeClipGlobal(22);
                }
            }
        }
    }
    [ClientRpc]
    public void InvokeLogKill(string name)
    {
        hitTrigger.GetComponent<Animator>().SetTrigger("Shot");
        logKill.Invoke(name);
    }

    [ClientRpc]
    public void InvokeTriggerDefault()
    {
        hitTrigger.GetComponent<Animator>().SetTrigger("Default");
    }

    [ClientRpc]
    public void InvokeTriggerCritical()
    {
        hitTrigger.GetComponent<Animator>().SetTrigger("Critical");
    }

    [ClientRpc]
    public void InvokeTriggerKill()
    {
        hitTrigger.GetComponent<Animator>().SetTrigger("Kill");
    }

    [ClientRpc]
    public void RpcDamageHP(float damage, Transform source)
    {
        playerKiller = source;
        // Вызываем метод на сервере
        CmdDamageHP(damage, source);
    }

    [Command]
    public void CmdDamageHP(float damage, Transform source)
    {
        hp -= damage;
        hp = Mathf.Clamp(hp, 0f, BaseHp);
        if (hp <= 0)
        {
            death = true;
        }
        CheckHP(source);
    }

    private void CheckHP(Transform source)
    {
        if (hp <= 0)
        {
            scrollbar.rectTransform.localScale = new Vector3(hp / BaseHp, 0.19f, 1f);
            playerPerson.DeathClientRpc();
            playerPerson.Heal_dropSpawn();
        }
    }
    private void SpawnHitIndicator()
    {
        if (playerKiller != null)
        {
            cameraShaker.ShakeCamera();

            RectTransform Indicator = Instantiate(hitIndicatorPrefabDefault, hitIndicatorParent);

            Vector3 direction = transform.position - playerKiller.position;
            Quaternion sourceRot = Quaternion.LookRotation(direction);

            sourceRot.z = sourceRot.y;
            sourceRot.x = sourceRot.y = 0;

            Vector3 northDirection = new Vector3(0, 0, -playerBodyCam.transform.eulerAngles.y);
            Indicator.localRotation = sourceRot * Quaternion.Euler(northDirection);

            // Получаем текущие углы поворота индикатора
            Vector3 eulerRotation = Indicator.localRotation.eulerAngles;

            // Устанавливаем rotation.y в 180 градусов
            eulerRotation.y = 180f;

            // Применяем изменённые углы обратно к Indicator
            Indicator.localRotation = Quaternion.Euler(eulerRotation);

            Indicator.GetComponent<HitIndicatorPrefab>().playerBodyCam = camera;
        }
        if (playerKiller != null)
        {
            cameraShaker.ShakeCamera();

            RectTransform Indicator = Instantiate(hitIndicatorPrefabGranate, hitIndicatorParent);

            Vector3 direction = transform.position - playerKiller.position;
            Quaternion sourceRot = Quaternion.LookRotation(direction);

            sourceRot.z = sourceRot.y;
            sourceRot.x = sourceRot.y = 0;

            Vector3 northDirection = new Vector3(0, 0, -playerBodyCam.transform.eulerAngles.y);
            Indicator.localRotation = sourceRot * Quaternion.Euler(northDirection);

            // Получаем текущие углы поворота индикатора
            Vector3 eulerRotation = Indicator.localRotation.eulerAngles;

            // Устанавливаем rotation.y в 180 градусов
            eulerRotation.y = 180f;

            // Применяем изменённые углы обратно к Indicator
            Indicator.localRotation = Quaternion.Euler(eulerRotation);

            Indicator.GetComponent<HitIndicatorPrefab>().playerBodyCam = camera;
        }
    }

    private Vector3 previousPosition;
    public float CalculateSpeed()
    {
        Vector3 currentPosition = transform.position;
        float distance = Vector3.Distance(currentPosition, previousPosition);
        float speed = distance / Time.deltaTime;
        previousPosition = currentPosition;

        return speed;
    }

    private void Look()
    {
        if (!isLocalPlayer) return;

        // Локальный ввод мыши для плавного движения
        float mouseX = Input.GetAxisRaw("Mouse X") * sensitivity;
        float mouseY = Input.GetAxisRaw("Mouse Y") * sensitivity;

        // Обновляем углы
        desiredX += mouseX; // Горизонтальный поворот
        xRotation -= mouseY; // Вертикальный поворот (инвертируем)
        xRotation = Mathf.Clamp(xRotation, -90f, 90f); // Ограничиваем вертикальный угол

        // Ограничиваем угол наклона
        zRotation = Mathf.Clamp(zRotation, -maxTiltAngle, maxTiltAngle);

        // Применяем поворот камеры локально (с учетом наклона)
        playerBodyCam.transform.localRotation = Quaternion.Euler(xRotation, desiredX, zRotation);
    }

    [ClientRpc]
    public void UpdateHeadRotation(float rotationX, float desiredX)
    {
        playerBodyCam.transform.localRotation = Quaternion.Euler(rotationX, desiredX, 0);
    }
    [Command(requiresAuthority = false)]
    public void Healing()
    {
        StartCoroutine(HealOverTime());
        soundMixManager_Health.invokeClip(1);
        soundMixManager_Hands.invokeClip(0);
        soundMixManager_Health.AudioSource.loop = false;
        currentWeapon.GetComponent<Animator>().SetTrigger("Removing");
        Invoke("HealingAnim", 0.1f);
        HealingRpc();
    }

    [ClientRpc]
    public void HealingRpc()
    {
        soundMixManager_Health.invokeClip(1);
        soundMixManager_Hands.invokeClip(0);
        soundMixManager_Health.AudioSource.loop = false;
        currentWeapon.GetComponent<Animator>().SetTrigger("Removing");
        Invoke("HealingAnim", 0.1f);
    }

    private IEnumerator HealOverTime()
    {
        isHealing = true;
        /*float elapsedTime = 0f;
        while (elapsedTime < 5f)
        {
            Heal();
            elapsedTime += Time.deltaTime;
        }*/
        hp += 50;
        hp = Mathf.Clamp(hp, 0, BaseHp);

        yield return new WaitForSeconds(3.5f);
        isHealing = false;
    }
    private void Heal()
    {
        hp += 20 * Time.deltaTime;
        hp = Mathf.Clamp(hp, 0, 100);
    }

    private void HealingAnim()
    {
        bandage.gameObject.SetActive(true);
        HealingClientRpc();
    }

    [ClientRpc]
    private void HealingClientRpc()
    {
        bandage.gameObject.SetActive(true);
    }

    public void AmmoFull()
    {
        if (isServer)
        {
            if (mainActiveWeapon.gun != null)
            {
                mainActiveWeapon.gun.AmmoFull();
            }
            if (secondActiveWeapon.gun != null)
            {
                secondActiveWeapon.gun.AmmoFull();
            }
            if (activeClassGadget.gun != null)
            {
                activeClassGadget.gun.AmmoFull();
                //activeClassGadget.gun.GadgetFull();
            }
            granatesCount = granate.GetComponent<GranateScript>().maxCountOfGranates;
            bulletsLeft = currentWeapon.bulletsLeft;
            totalBullets = currentWeapon.totalBullets;

            //UpdateAllWeaponHoldersUI();
            //UpdateAmmoUI(bulletsLeft);
            int totalBulletsNew = activeClassGadget.gun.magazineSize;
            classGadgetUI.totalPatrons.text = totalBulletsNew.ToString();
            GranatesCount.text = granatesCount.ToString();

            UpdateAllWeaponHoldersUIRpc();

            AmmoFullRpc();
        }
    }

    [ClientRpc]
    public void AmmoFullRpc()
    {
        currentWeapon.GetComponent<Animator>().SetTrigger("Removing");
        Invoke("AmmoFullAnim", 0.1f);
        soundMixManager_Hands.invokeClip(0);
    }

    public void AmmoFullAnim()
    {
        ammoBag.gameObject.SetActive(true);
        //ammoBag.LeftGunTargetArmsEnable();
        AmmoFullClientRpc();
    }


    public void AmmoFullClientRpc()
    {
        ammoBag.gameObject.SetActive(true);

    }
    [ClientRpc]// Добавляем RequireOwnership = false
    public void BandagesFull()
    {
        if (hp >= 100)
        {
            bandageCounts = 1;
            currentWeapon.GetComponent<Animator>().SetTrigger("Removing");
            Invoke("HealingAnim", 0.1f);
        }
        if (hp < 100)
        {
            Healing();
        }
    }

    [ClientRpc]
    public void isBandagesFull()
    {
        if (bandageCounts > 0)
        {
            isNeedToBandages = false;
        }
        else
        {
            isNeedToBandages = true;
        }
    }

    [ClientRpc]
    public void PartialReloadPlay()
    {
        if (isLocalPlayer)
        {
            currentWeapon.PartialReload.Play();
        }
        if (!isLocalPlayer)
        {
            currentWeapon.PartialReload.spatialBlend = 1;
            currentWeapon.PartialReload.volume = 0.25f;
            currentWeapon.PartialReload.Play();
        }
    }
    [ClientRpc]
    public void FullReloadPlay()
    {
        if (isLocalPlayer)
        {
            currentWeapon.FullReload.Play();
        }
        if (!isLocalPlayer)
        {
            currentWeapon.FullReload.spatialBlend = 1;
            currentWeapon.FullReload.volume = 0.25f;
            currentWeapon.FullReload.Play();
        }
    }
    [ClientRpc]
    public void PreReloadPlay()
    {
        if (isLocalPlayer)
        {
            currentWeapon.PreReload.Play();
        }
        if (!isLocalPlayer)
        {
            currentWeapon.PreReload.spatialBlend = 1;
            currentWeapon.PreReload.volume = 0.25f;
            currentWeapon.PreReload.Play();
        }
    }
    [ClientRpc]
    public void ExistngReloadPlay()
    {
        if (isLocalPlayer)
        {
            currentWeapon.ExistReload.Play();
        }
        if (!isLocalPlayer)
        {
            currentWeapon.ExistReload.spatialBlend = 1;
            currentWeapon.ExistReload.volume = 0.25f;
            currentWeapon.ExistReload.Play();
        }
    }

    void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;

        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }

    private void OnDestroy()
{
    StopAllCoroutines();
    CancelInvoke();

    foreach (GameObject effect in landingEffectPool)
    {
        if (effect != null)
            Destroy(effect);
    }

    landingEffectPool.Clear();
    cachedLocalWeapons.Clear();
    cachedGlobalWeapons.Clear();
}
}