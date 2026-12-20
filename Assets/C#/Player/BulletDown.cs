using System.Collections;
using UnityEngine;

public class BulletDown : MonoBehaviour
{
    public float speed = 30f; 
    public float upwardForce = 4f; // Сила, толкающая пулю вверх
    public float gravity = 9.8f; // Сила притяжения
    public float spinSpeed = 300f; // Скорость вращения пули

    private Vector3 velocity; // Текущая скорость пули
    private Vector3 spinAxis; // Ось вращения пули

    private void Start()
    {
        velocity = transform.right * speed; // <-- Устанавливаем velocity ЗДЕСЬ 
        spinAxis = Random.insideUnitSphere.normalized;
    }

    public IEnumerator DetachBullet()
    {
        yield return new WaitForSeconds(0.05f);
        transform.parent = null; // Отключаем родителя
    }
    void Update()
    {
        // Применение силы притяжения
        velocity.y -= gravity * Time.deltaTime;

        // Перемещение пули
        transform.position += velocity * Time.deltaTime;

        // Добавление небольшого движения вверх в начале
        transform.position += transform.up * upwardForce * Time.deltaTime;

        // Вращение пули
        transform.Rotate(spinAxis, spinSpeed * Time.deltaTime);
    }
}
