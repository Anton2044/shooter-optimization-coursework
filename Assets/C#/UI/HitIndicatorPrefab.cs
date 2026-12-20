using UnityEngine;

public class HitIndicatorPrefab : MonoBehaviour
{
    public Camera playerBodyCam; // Ссылка на камеру игрока (перетащить в инспекторе)
    private RectTransform rectTransform;
    private float initialCameraYRotation; // Начальный поворот камеры
    private float initialIndicatorAngle;  // Начальный угол индикатора

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    void Start()
    {
        if (playerBodyCam == null)
        {
            Debug.LogError("HitIndicator: playerBodyCam не назначен!");
            enabled = false;
            return;
        }

        // Инициализируем начальные значения
        initialCameraYRotation = playerBodyCam.transform.eulerAngles.y;
        initialIndicatorAngle = rectTransform.localEulerAngles.z; // Берём текущий угол Z после спавна
    }

    void Update()
    {
        // Текущий поворот камеры
        float currentCameraYRotation = playerBodyCam.transform.eulerAngles.y;

        // Разница между текущим и начальным поворотом камеры
        float cameraRotationDelta = currentCameraYRotation - initialCameraYRotation;

        // Новый угол индикатора: начальный угол минус изменение поворота камеры
        float newAngle = initialIndicatorAngle - cameraRotationDelta;

        // Применяем поворот
        rectTransform.localRotation = Quaternion.Euler(0, 0, newAngle);
    }
}
