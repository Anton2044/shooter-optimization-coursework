using UnityEngine;

public class LookAtObject : MonoBehaviour
{
    public Transform targetObject;  // Ссылка на объект, на который должна смотреть камера
    public float smoothSpeed = 5f; // Скорость сглаживания (чем больше, тем быстрее)

    void Update()
    {
        // Проверяем, существует ли целевой объект 
        if (targetObject != null)
        {
            // Вычисляем желаемое вращение
            Vector3 direction = targetObject.position - transform.position;
            Quaternion lookRotation = Quaternion.LookRotation(direction);

            // Плавно вращаем камеру к желаемому вращению
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, smoothSpeed * Time.deltaTime);
        }
    }
}