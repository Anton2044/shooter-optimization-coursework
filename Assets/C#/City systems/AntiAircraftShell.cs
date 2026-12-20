using UnityEngine;

public class AntiAircraftShell : MonoBehaviour
{
    public float speed = 50f;
    public float lifeTime = 5f;
    public float inaccuracy = 5f; // Угол отклонения в градусах
    public float speedVariation = 100f; // Случайное отклонение скорости
    public ParticleSystem ps1;
    public ParticleSystem ps2;
    private Rigidbody rb;
    private float startTime;

    void Start()
    {
        Debug.Log("Spawn");
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("Rigidbody component missing!");
            Destroy(gameObject);
            return;
        }

        // Генерируем случайный угол отклонения
        float randomAngleX = Random.Range(-inaccuracy, inaccuracy);
        float randomAngleY = Random.Range(-inaccuracy, inaccuracy);
        float randomAngleZ = Random.Range(-inaccuracy, inaccuracy);


        // Создаем поворот на основе случайных углов
        Quaternion randomRotation = Quaternion.Euler(randomAngleX, randomAngleY, randomAngleZ);

        // Применяем поворот к направлению вверх (transform.up)
        Vector3 fireDirection = randomRotation * transform.up;

        // Нормализуем вектор, чтобы длина оставалась равной 1
        fireDirection.Normalize();

        // Генерируем случайное отклонение скорости
        float randomSpeed = speed + Random.Range(-speedVariation, speedVariation);
        randomSpeed = Mathf.Max(0, randomSpeed); // Убеждаемся, что скорость не отрицательная


        // Придаем начальную скорость в случайном направлении
        rb.linearVelocity = fireDirection * randomSpeed;
        startTime = Time.time;
    }

    void Update()
    {
        if (Time.time - startTime > lifeTime)
        {
            // Запускаем остановку эмиссии частиц
            if (ps1 != null) ps1.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (ps2 != null) ps2.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            // Запоминаем время остановки
            float stopTime = Time.time;

            // Подсчитываем предполагаемое время окончания жизни частиц
            float maxParticleLifetime = 0;
            if (ps2 != null)
            {
                maxParticleLifetime = ps2.main.startLifetime.constantMax;
            }
            //float maxParticleLifetime = ps2 != null ? ps2.main.startLifetime.constantMax : 0;

            float timeToDie = stopTime + maxParticleLifetime;

            // Уничтожаем только после завершения воспроизведения частиц
            Destroy(gameObject, timeToDie - Time.time);

        }
    }

    void OnCollisionEnter(Collision collision)
    {
        Debug.Log("Столкновение!");
        //Destroy(gameObject);
    }
}