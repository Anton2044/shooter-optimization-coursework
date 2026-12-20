using UnityEngine;
using UnityEngine.UI;

public class SlowlyDestroyUI : MonoBehaviour
{
    public RawImage image;
    public float timeToStartDissapper = 1f; // Задержка перед началом
    public float DissapperSpeed = 0.5f;     // Скорость исчезновения

    private float timer = 0f;
    private Color startColor;
    private Color targetColor;
    private bool isFading = false;
    private float fadeProgress = 0f;

    private void Start()
    {
        // 1. Запоминаем исходный цвет картинки
        startColor = image.color;

        // 2. Создаем целевой цвет (тот же самый, но прозрачность 0)
        targetColor = new Color(startColor.r, startColor.g, startColor.b, 0f);
    }

    private void Update()
    {
        timer += Time.deltaTime;

        // Ждем, пока пройдет время задержки
        if (timer >= timeToStartDissapper)
        {
            // Начинаем отсчет прогресса затухания
            // Увеличиваем прогресс от 0 до 1 в зависимости от скорости и времени
            fadeProgress += Time.deltaTime * DissapperSpeed;

            // Плавно меняем цвет от начального к прозрачному
            image.color = Color.Lerp(startColor, targetColor, fadeProgress);

            // Опционально: Удалить объект, когда он стал полностью прозрачным
            if (fadeProgress >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
