using UnityEngine;
using Mirror;

public class LookToPlayerIconsOnline : NetworkBehaviour
{
    public GameObject canvas; // Ссылка на Canvas
    public float referenceDistance = 1f; // Расстояние, на котором Canvas имеет масштаб 1
    public float scaleFactor = 0.1f; // Коэффициент масштабирования. Настрой его!
    public float maxScale = 2f; // Максимальный масштаб, чтобы иконка не была слишком большой.
    public bool scalable = false; // Максимальный масштаб, чтобы иконка не была слишком большой.

    void Update()
    {
        if (NetworkClient.connection.identity != null)
        {
            if (scalable)
            {
                NetworkIdentity player = NetworkClient.connection.identity;
                Transform playerCamera = player.GetComponent<PlayerScript>().camera.transform;

                // Поворот Canvas к камере
                canvas.transform.LookAt(playerCamera);
                //Инвертируем поворот, чтобы текст не был зеркальным
                canvas.transform.Rotate(0, 180, 0);

                // Вычисление расстояния до игрока
                float distance = Vector3.Distance(transform.position, playerCamera.position);

                // Вычисление масштаба
                float scale = distance * scaleFactor;

                //Ограничиваем максимальный размер
                scale = Mathf.Min(scale, maxScale);


                // Применение масштаба
                canvas.transform.localScale = Vector3.one * scale;
            }
            else
            {
                NetworkIdentity player = NetworkClient.connection.identity;
                Transform playerCamera = player.GetComponent<PlayerScript>().camera.transform;

                // Поворот Canvas к камере
                canvas.transform.LookAt(playerCamera);
            }
        }
    }
}
