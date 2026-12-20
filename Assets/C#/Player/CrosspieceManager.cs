using UnityEngine;
using UnityEngine.UI;

public class CrosspieceManager : MonoBehaviour
{
    [SerializeField] public RectTransform crosspieceRightX;
    [SerializeField] public RectTransform crosspieceLeftX;
    [SerializeField] public RectTransform crosspieceRightY;
    [SerializeField] public RectTransform crosspieceDownY;
    [SerializeField] public Sprite defaultCrossBacketSprite;
    [SerializeField] public Sprite shotgunCrossBacketSprite;
    [SerializeField] public GameObject point;
    [SerializeField] public PlayerScript player;

    [Header("Offsets")]
    [SerializeField] private float horizontalOffset = 10f; // Максимальное отклонение по горизонтали
    [SerializeField] private float verticalOffset = 10f; // Максимальное отклонение по вертикали

    [Header("Shooting Offsets")]
    [SerializeField] private float horizontalShootOffset = 20f; // Отклонение по горизонтали при выстреле
    [SerializeField] private float verticalShootOffset = 20f; // Отклонение по вертикали при выстреле
    [SerializeField] private float shootOffsetDuration = 0.1f; // Длительность отклонения при выстреле

    [Header("Return Speed")]
    [SerializeField] private float returnSpeed = 4f; // Скорость возврата в исходное положение

    private Vector3 crosspieceRightXStartPos;
    private Vector3 crosspieceLeftXStartPos;
    private Vector3 crosspieceRightYStartPos;
    private Vector3 crosspieceDownYStartPos;

    public float shootTimer = 0f; // Таймер для отсчета длительности отклонения при выстреле
    private bool isMoving = false; // Флаг, указывающий, двигается ли персонаж

    void Start()
    {
        // Запоминаем начальные позиции
        crosspieceRightXStartPos = crosspieceRightX.anchoredPosition;
        crosspieceLeftXStartPos = crosspieceLeftX.anchoredPosition;
        crosspieceRightYStartPos = crosspieceRightY.anchoredPosition;
        crosspieceDownYStartPos = crosspieceDownY.anchoredPosition;
    }

    void Update()
    {
        if (shootTimer > 0)
        {
            ApplyShootOffsets();
            shootTimer -= Time.deltaTime; // Уменьшаем таймер
        }
        // Если таймер выстрела закончился, возвращаемся к обычному поведению
        else
        {
            // Возвращаем крестовину в исходное положение, если персонаж не двигается
            if (player.speed < 6.75f)
            {
                ReturnToStartPosition();
            }
            else
            {
                ApplyOffsets();
            }
        }
    }

    // Метод для установки состояния движения персонажа.  Вызывается из скрипта персонажа.
    public void SetMoving(bool moving)
    {
        isMoving = moving;

        if (isMoving)
        {
            ApplyOffsets();
        }
    }

    public void SetPointActive()
    {
        point.SetActive(true);
        crosspieceDownY.gameObject.SetActive(false);
        crosspieceLeftX.gameObject.SetActive(false);
        crosspieceRightX.gameObject.SetActive(false);
        crosspieceRightY.gameObject.SetActive(false);
    }

    public void SetCrosspieceActive()
    {
        point.SetActive(false);
        crosspieceDownY.gameObject.SetActive(true);
        crosspieceLeftX.gameObject.SetActive(true);
        crosspieceRightX.gameObject.SetActive(true);
        crosspieceRightY.gameObject.SetActive(true);
    }

    public void ChangeCrossBacketsToDefault()
    {
        crosspieceDownY.GetComponent<Image>().sprite = defaultCrossBacketSprite;
        crosspieceLeftX.GetComponent<Image>().sprite = defaultCrossBacketSprite;
        crosspieceRightX.GetComponent<Image>().sprite = defaultCrossBacketSprite;
        crosspieceRightY.GetComponent<Image>().sprite = defaultCrossBacketSprite;
    }

    public void ChangeCrossBacketsToShotgun()
    {
        crosspieceDownY.GetComponent<Image>().sprite = shotgunCrossBacketSprite;
        crosspieceLeftX.GetComponent<Image>().sprite = shotgunCrossBacketSprite;
        crosspieceRightX.GetComponent<Image>().sprite = shotgunCrossBacketSprite;
        crosspieceRightY.GetComponent<Image>().sprite = shotgunCrossBacketSprite;
    }

    // Метод для применения смещений крестовине (когда персонаж двигается). Вызывается, когда `isMoving = true`.
    private void ApplyOffsets()
    {
        crosspieceRightX.anchoredPosition = Vector3.Lerp(crosspieceRightX.anchoredPosition, crosspieceRightXStartPos + Vector3.right * horizontalOffset, Time.deltaTime * returnSpeed);
        crosspieceLeftX.anchoredPosition = Vector3.Lerp(crosspieceLeftX.anchoredPosition, crosspieceLeftXStartPos + Vector3.left * horizontalOffset, Time.deltaTime * returnSpeed);
        crosspieceRightY.anchoredPosition = Vector3.Lerp(crosspieceRightY.anchoredPosition, crosspieceRightYStartPos + Vector3.up * verticalOffset, Time.deltaTime * returnSpeed);
        crosspieceDownY.anchoredPosition = Vector3.Lerp(crosspieceDownY.anchoredPosition, crosspieceDownYStartPos + Vector3.down * verticalOffset, Time.deltaTime * returnSpeed);
    }


    // Метод для возврата крестовины в исходное положение
    private void ReturnToStartPosition()
    {
        // Используем Lerp для плавного возврата
        crosspieceRightX.anchoredPosition = Vector3.Lerp(crosspieceRightX.anchoredPosition, crosspieceRightXStartPos, Time.deltaTime * returnSpeed);
        crosspieceLeftX.anchoredPosition = Vector3.Lerp(crosspieceLeftX.anchoredPosition, crosspieceLeftXStartPos, Time.deltaTime * returnSpeed);
        crosspieceRightY.anchoredPosition = Vector3.Lerp(crosspieceRightY.anchoredPosition, crosspieceRightYStartPos, Time.deltaTime * returnSpeed);
        crosspieceDownY.anchoredPosition = Vector3.Lerp(crosspieceDownY.anchoredPosition, crosspieceDownYStartPos, Time.deltaTime * returnSpeed);
    }

    private void ApplyShootOffsets()
    {
        crosspieceRightX.anchoredPosition = Vector3.Lerp(crosspieceRightX.anchoredPosition, crosspieceRightXStartPos + Vector3.right * horizontalShootOffset, Time.deltaTime * returnSpeed);
        crosspieceLeftX.anchoredPosition = Vector3.Lerp(crosspieceLeftX.anchoredPosition, crosspieceLeftXStartPos + Vector3.left * horizontalShootOffset, Time.deltaTime * returnSpeed);
        crosspieceRightY.anchoredPosition = Vector3.Lerp(crosspieceRightY.anchoredPosition, crosspieceRightYStartPos + Vector3.up * verticalShootOffset, Time.deltaTime * returnSpeed);
        crosspieceDownY.anchoredPosition = Vector3.Lerp(crosspieceDownY.anchoredPosition, crosspieceDownYStartPos + Vector3.down * verticalShootOffset, Time.deltaTime * returnSpeed);
    }
}
