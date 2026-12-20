using System.Collections;
using UnityEngine;

public class AntiAircraftGun : MonoBehaviour
{
    public GameObject shellPrefab; // Префаб снаряда
    public Transform firePoint; // Точка, из которой вылетают снаряды
    public float fireRate = 0.7f; // Интервал между выстрелами в очереди
    public float fireRateVariation = 0.15f; // Случайное отклонение интервала
    public int burstSize = 5; // Количество выстрелов в очереди
    public float minDelay = 4f; // Минимальная задержка между очередями
    public float maxDelay = 11f; // Максимальная задержка между очередями
    public float shellLifeTime = 5f;
    public float shellSpeed = 50f;

    private bool isFiring = false; // Флаг, чтобы избежать перекрытия корутин

    void Start()
    {
        if (firePoint == null)
        {
            firePoint = transform; // Если не указана точка выстрела, используем позицию объекта
        }

        StartCoroutine(FireRoutine()); // Запускаем основную корутину
    }

    // Корутина, управляющая очередями выстрелов
    IEnumerator FireRoutine()
    {
        while (true) // Бесконечный цикл
        {
            isFiring = true;
            // Стреляем очередью
            for (int i = 0; i < burstSize; i++)
            {
                Fire(); // Выстрел
                // Генерируем случайное отклонение для fireRate
                float randomFireRate = fireRate + Random.Range(-fireRateVariation, fireRateVariation);
                randomFireRate = Mathf.Max(0, randomFireRate); // Убеждаемся, что интервал не отрицательный

                yield return new WaitForSeconds(randomFireRate); // Ждем fireRate секунд
            }

            isFiring = false;

            // Ждем случайный промежуток времени
            float delay = Random.Range(minDelay, maxDelay);
            yield return new WaitForSeconds(delay); // Ждем delay секунд
        }
    }

    void Fire()
    {
        GameObject shell = Instantiate(shellPrefab, firePoint.position, firePoint.rotation);
        AntiAircraftShell shellScript = shell.GetComponent<AntiAircraftShell>();
        if (shellScript != null)
        {
            shellScript.lifeTime = shellLifeTime;
            shellScript.speed = shellSpeed;
        }
    }
}