using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Sector : NetworkBehaviour
{
    [SyncVar] public float firstTeamPlayers = 0; // Количество игроков первой команды в секторе
    [SyncVar] public float secondTeamPlayers = 0; // Количество игроков второй команды в секторе
    [SerializeField] public SectorUI sectorUIGLobal;
    [SerializeField] public SectorUI sectorUILocal;

    [SerializeField] public SpawnPointTarget spawnPointTarget;

    [SyncVar(hook = nameof(OnFirstTeamBalanceChanged))]
    public bool firstTeamControll = false;
    [SyncVar(hook = nameof(OnSecondTeamBalanceChanged))]
    public bool secondTeamControll = false; 
    [SyncVar] public string sectorName = "A"; 
    public Material firstTeamMaterialFlag; 
    public Material secondTeamMaterialFlag; 
    public Color firstTeamMaterialFiller; 
    public Color secondTeamMaterialFiller; 

    public Image SectorImageBlue;
    public Image SectorImageRed;
    public Image SectorImageLocal;
    public Text SectorUINameLocal;
    public Transform flagTransform; // Трансформ флага
    public float minValue = 0.5f; // Минимальное значение Y
    public float maxValue = 7f; // Максимальное значение Y
    [SyncVar(hook = nameof(OnTeamBalanceChanged))]
    [Range(-1, 1)]
    public float teamBalance = 0;
    [SyncVar] public float Y_valueFlag = 0;

    [SerializeField] float baseCaptureSpeed = 0.02f; // Базовая скорость захвата одним игроком
    [SerializeField] float maxCaptureSpeed = 0.1f; // Максимальная скорость захвата

    public GameObject interactIcon;
    [SyncVar] public bool isInside = false;


    [SerializeField] public float pointsPerCaptureCycle = 30f; // Количество очков за цикл захвата
    [SerializeField] public float captureCycleInterval = 1.95f;    // Интервал цикла захвата в секундах
    public AudioSource SoundsEntering;
    public AudioSource SoundsSingleCapturing;
    public AudioSource SoundsDuringCapturing;
    public List<AudioClip> clipList;

    public float timeSinceLastCaptureReward = 0f;
    public List<PlayerScript> playersInside = new List<PlayerScript>();

    public static Sector Instance { get; private set; }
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

    private void Start()
    {
        SectorUINameLocal.text = sectorName;
        sectorUILocal.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (isServer)
        {
            CalculateTeamBalance();
            HandleCaptureReward();
        }
    }

    [Server]
    void CalculateTeamBalance()
    {
        float playerDifference = firstTeamPlayers - secondTeamPlayers;
        float captureSpeed = CalculateCaptureSpeed(playerDifference);

        if (playerDifference > 0)
        {
            teamBalance += Time.deltaTime * captureSpeed;
        }
        else if (playerDifference < 0)
        {
            teamBalance -= Time.deltaTime * captureSpeed;
        }

        teamBalance = Mathf.Clamp(teamBalance, -1f, 1f);
        flagTransform.position = new Vector3(flagTransform.position.x, Y_valueFlag, flagTransform.position.z);
        Y_valueFlag = Mathf.Lerp(minValue, maxValue, Mathf.Abs(teamBalance));

        if (teamBalance >= 1)
        {
            firstTeamControll = true;
            secondTeamControll = false;

            spawnPointTarget.teamIndex = 0;
        }
        else if (teamBalance <= 0.02f && spawnPointTarget.teamIndex >= -0.02f)
        {
            spawnPointTarget.teamIndex = 3;
        }
        else if (teamBalance <= -1)
        {
            secondTeamControll = true;
            firstTeamControll = false;

            spawnPointTarget.teamIndex = 1;
        }
        else
        {
            firstTeamControll = false;
            secondTeamControll = false;
        }
    }

    float CalculateCaptureSpeed(float playerDifference)
    {
        // Линейная зависимость скорости захвата от разницы в игроках:
        float speed = baseCaptureSpeed + Mathf.Abs(playerDifference) * (maxCaptureSpeed - baseCaptureSpeed) / 4f; // 4 - разница в игроках, при которой достигается maxCaptureSpeed
        return Mathf.Clamp(speed, baseCaptureSpeed, maxCaptureSpeed);
    }

    [Server]
    void HandleCaptureReward()
    {
        timeSinceLastCaptureReward += Time.deltaTime;

        if (timeSinceLastCaptureReward >= captureCycleInterval)
        {
            timeSinceLastCaptureReward = 0f;

            // Определяем, какая команда получает очки
            int teamToReward = -1; // -1 = никому
            if (teamBalance > 0 && firstTeamControll) // Захват в пользу первой команды
            {
                teamToReward = 0;
            }
            else if (teamBalance < 0 && secondTeamControll) // Захват в пользу второй команды
            {
                teamToReward = 1;
            }

            if (teamBalance != 1 && teamBalance != -1)
            {
                // Начисляем очки всем игрокам нужной команды, находящимся в секторе
                foreach (PlayerScript player in playersInside)
                {
                    player.GetComponent<PlayerScript>().RpcAddEntry("Flag_Capture", "CAPTURING", pointsPerCaptureCycle);  // Отправляем инфу на клиент

                    if (player.classData.teamIndex == teamToReward)
                    {
                        // Начисляем очки (вызовите метод на игроке, который обновит его счет)
                        player.localFeed.AddEntry("Flag_Capture", "CAPTURING", UnityEngine.Random.Range(0, 100));
                    }
                }
            }
        }
    }

    [TargetRpc]
    public void startingDisactivating()
    {
        sectorUILocal.gameObject.SetActive(false);
    }

    public void flagColorChange()
    {
        if (teamBalance > 0)
        {
            SectorImageBlue.fillAmount = Mathf.Abs(teamBalance);
            SectorImageRed.fillAmount = 0;

            SectorImageLocal.color = firstTeamMaterialFiller;
            if (sectorUIGLobal != null)
            {
                sectorUIGLobal.filler.color = firstTeamMaterialFiller;
            }
            if (sectorUILocal != null && isInside)
            {
                sectorUILocal.filler.color = sectorUIGLobal.filler.color;
            }
        }
        else
        {
            SectorImageBlue.fillAmount = 0;
            SectorImageRed.fillAmount = Mathf.Abs(teamBalance);

            SectorImageLocal.color = secondTeamMaterialFiller;
            if (sectorUIGLobal != null)
            {
                sectorUIGLobal.filler.color = secondTeamMaterialFiller;
            }
            if (sectorUILocal != null && isInside)
            {
                sectorUILocal.filler.color = sectorUIGLobal.filler.color;
            }
        }

        SectorImageLocal.fillAmount = Mathf.Abs(teamBalance);

        if (sectorUIGLobal != null)
        {
            sectorUIGLobal.filler.fillAmount = Mathf.Abs(teamBalance);
        }
        if (sectorUILocal != null && isInside)
        {
            sectorUILocal.filler.fillAmount = sectorUIGLobal.filler.fillAmount;
        }
    }

    [Server]
    public bool getFirstTeamControll()
    {
        if (firstTeamControll)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    [Server]
    public bool getSecondTeamControll()
    {
        if (secondTeamControll)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    [Server]
    private void OnTriggerEnter(Collider other)
    {
        PlayerScript player = other.GetComponent<PlayerScript>();
        if (player != null && !player.death)
        {
            isInside = true;
            TargetHideInteractIcon(player.connectionToClient); // Скрыть иконку только для вошедшего игрока

            // Добавляем игрока в список находящихся внутри
            playersInside.Add(player);

            if (player.classData.teamIndex == 0)
            {
                firstTeamPlayers++;
            }
            else if (player.classData.teamIndex == 1)
            {
                secondTeamPlayers++;
            }
        }
    }

    [Server]
    private void OnTriggerExit(Collider other)
    {
        PlayerScript player = other.GetComponent<PlayerScript>();
        if (player != null)
        {
            isInside = false;
            TargetShowInteractIcon(player.connectionToClient); // Показать иконку только для вышедшего игрока

            // Удаляем игрока из списка находящихся внутри
            playersInside.Remove(player);

            if (player.classData.teamIndex == 0)
            {
                firstTeamPlayers--;
            }
            else if (player.classData.teamIndex == 1)
            {
                secondTeamPlayers--;
            }
        }
    }

    [TargetRpc]
    private void TargetHideInteractIcon(NetworkConnection target)
    {
        if (interactIcon != null)
        {
            // interactIcon.SetActive(false);
            interactIcon.GetComponent<Animator>().SetTrigger("Hide");
            sectorUIGLobal.GetComponent<Animator>().SetTrigger("ToZero");
            sectorUILocal.text.text = sectorName;
            sectorUILocal.gameObject.SetActive(true);
            SoundsEntering.PlayOneShot(clipList[0]);
            if (teamBalance != 1 && teamBalance != -1)
            {
                SoundsDuringCapturing.Play();
            }
        }
    }

    [TargetRpc]
    private void TargetShowInteractIcon(NetworkConnection target)
    {
        if (interactIcon != null)
        {
            // interactIcon.SetActive(true);
            interactIcon.GetComponent<Animator>().SetTrigger("Out");
            sectorUIGLobal.GetComponent<Animator>().SetTrigger("ToOne");
            sectorUILocal.GetComponent<Animator>().SetTrigger("ToZero");
            SoundsDuringCapturing.Stop();
            StartCoroutine(DisableSectorUIAfterDelay(0.2f));
        }
    }

    private void OnTeamBalanceChanged(float oldBalance, float newBalance)
    {
        if (newBalance > 0)
        {
            flagTransform.gameObject.GetComponent<SkinnedMeshRenderer>().material = firstTeamMaterialFlag;
        }
        else
        {
            flagTransform.gameObject.GetComponent<SkinnedMeshRenderer>().material = secondTeamMaterialFlag;
        }

        if (newBalance == 1 || newBalance == -1)
        {
            SoundsDuringCapturing.Stop();
        }
        RpcUpdateUI(newBalance);
    }

    private void OnFirstTeamBalanceChanged(bool oldBalance, bool newBalance)
    {
        SoundsSingleCapturing.PlayOneShot(clipList[1]);
    }

    private void OnSecondTeamBalanceChanged(bool oldBalance, bool newBalance)
    {
        SoundsSingleCapturing.PlayOneShot(clipList[1]);
    }

    void RpcUpdateUI(float currentTeamBalance)
    {
        flagColorChange(currentTeamBalance); // Передаем текущее значение teamBalance
    }


    // Измененная функция flagColorChange, теперь принимает teamBalance как аргумент
    public void flagColorChange(float currentTeamBalance)
    {
        if (currentTeamBalance > 0)
        {
            SectorImageBlue.fillAmount = Mathf.Abs(currentTeamBalance);
            SectorImageRed.fillAmount = 0;

            SectorImageLocal.color = firstTeamMaterialFiller;
            if (sectorUIGLobal != null)
            {
                sectorUIGLobal.filler.color = firstTeamMaterialFiller;
            }
            if (sectorUILocal != null && isInside)
            {
                sectorUILocal.filler.color = sectorUIGLobal.filler.color;
            }
        }
        else
        {
            SectorImageBlue.fillAmount = 0;
            SectorImageRed.fillAmount = Mathf.Abs(currentTeamBalance);

            SectorImageLocal.color = secondTeamMaterialFiller;
            if (sectorUIGLobal != null)
            {
                sectorUIGLobal.filler.color = secondTeamMaterialFiller;
            }
            if (sectorUILocal != null && isInside)
            {
                sectorUILocal.filler.color = sectorUIGLobal.filler.color;
            }
        }

        SectorImageLocal.fillAmount = Mathf.Abs(currentTeamBalance);
        if (sectorUIGLobal != null)
        {
            sectorUIGLobal.filler.fillAmount = Mathf.Abs(currentTeamBalance);
        }
        if (sectorUILocal != null)
        {
            sectorUILocal.filler.fillAmount = Mathf.Abs(currentTeamBalance);
        }
    }
    private IEnumerator DisableSectorUIAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (sectorUILocal != null)
        {
            sectorUILocal.gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning("sectorUILocal is not assigned!");
        }
    }
}