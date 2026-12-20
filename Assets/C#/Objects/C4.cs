using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Bullet;

public class C4 : NetworkBehaviour
{
    [SerializeField] public PlayerScript localPlayer;
    [SyncVar] public bool isDeployed = false;
    [SyncVar] public int damage = 100;
    [SyncVar] public int radius = 5;
    [SyncVar] public GameObject explosionEffect;
    [SyncVar] public GameObject BloodRemains;
    public struct CollisionData
    {
        public Vector3 Point;
        public Vector3 Normal;
        public Vector3 BulletDirection; // Добавляем направление пули
        public GameObject OtherObject;
    }

    // Queue для хранения данных о коллизиях, которые нужно обработать на сервере
    private Queue<CollisionData> collisionQueue = new Queue<CollisionData>();

    private void OnCollisionEnter(Collision collision)
    {
        if (!isDeployed)
        {
            isDeployed = true;
            Rigidbody rb = GetComponent<Rigidbody>();
            Vector3 bulletDirection = rb != null ? rb.linearVelocity.normalized : (collision.contacts[0].point - transform.position).normalized;
            // Сохраняем данные о коллизии в очередь
            collisionQueue.Enqueue(new CollisionData
            {
                Point = collision.contacts[0].point,
                Normal = collision.contacts[0].normal,
                BulletDirection = bulletDirection,
                OtherObject = collision.gameObject
            });

            // Вызываем метод на сервере для обработки очереди коллизий
            ProcessCollisionQueue();
        }
    }
    [ServerCallback]
    private void ProcessCollisionQueue()
    {
        while (collisionQueue.Count > 0)
        {
            CollisionData data = collisionQueue.Dequeue();

            Vector3 bulletDir = data.BulletDirection;
            Vector3 normal = data.Normal;

            // Проецируем направление пули на плоскость поверхности, чтобы получить "право" или "вверх"
            Vector3 projectedRight = Vector3.ProjectOnPlane(bulletDir, normal).normalized;
            // Если projectedRight равен нулю (пуля параллельна нормали), используем альтернативный вектор
            if (projectedRight.sqrMagnitude < 0.0001f)
            {
                projectedRight = Vector3.ProjectOnPlane(Vector3.right, normal).normalized;
                if (projectedRight.sqrMagnitude < 0.0001f)
                {
                    projectedRight = Vector3.ProjectOnPlane(Vector3.up, normal).normalized;
                }
            }

            // Вычисляем "вверх" как векторное произведение нормали и спроецированного направления
            Vector3 up = Vector3.Cross(normal, projectedRight).normalized;

            // Ориентация декали: ось Z смотрит вдоль нормали, "вверх" совпадает с up
            Quaternion decalRotation = Quaternion.LookRotation(normal, up);

            GetComponent<Rigidbody>().isKinematic = true;
            gameObject.transform.position = data.Point;
            gameObject.transform.rotation = decalRotation;
        }
    }

    [Server]
    public void Explode()
    {
        // 1. Спавним эффект взрыва (только на сервере)
        GameObject explosion = Instantiate(explosionEffect, transform.position, Quaternion.identity);
        NetworkServer.Spawn(explosion);

        Collider[] colliders = Physics.OverlapSphere(transform.position, radius);
        foreach (Collider collider in colliders)
        {
            // Попытка нанести урон игроку, если это игрок
            PlayerScript player = collider.gameObject.GetComponent<PlayerScript>();
            if (player != null && player != localPlayer && !player.death)
            {
                // Рассчитываем урон в зависимости от расстояния
                float distance = Vector3.Distance(transform.position, collider.transform.position);
                float damageToApply = CalculateDamage(distance);

                // Наносим урон игроку (вызываем RPC)
                Debug.Log(player);
                player.RpcDamageHP(damageToApply, gameObject.transform);
                localPlayer.GetComponent<PlayerScript>().RpcAddEntry("Player_Damage", "ENEMY HIT", damageToApply);  // Отправляем инфу на клиент
            }

            // Теперь обрабатываем отбрасывание для ЛЮБОГО Rigidbody в радиусе
            Rigidbody rb = collider.GetComponent<Rigidbody>();
            Debug.Log(rb);

            // Если у коллайдера есть Rigidbody, толкаем его
            if (rb != null) // Убеждаемся, что не толкаем сам снаряд
            {
                // Рассчитываем направление от взрыва к Rigidbody
                Vector3 explosionDirection = (collider.transform.position - transform.position).normalized;

                float verticalMultiplayer = 0.4f;

                Vector3 upwardsForce = Vector3.up * verticalMultiplayer;

                Vector3 combinedForceDirection = (explosionDirection + upwardsForce).normalized;
                // Применяем силу к Rigidbody для отбрасывания
                rb.AddForce(combinedForceDirection * 275f, ForceMode.Impulse); // ForceMode.Impulse для мгновенного эффекта

                if (rb.GetComponent<PlayerHitBox>())
                {
                    if (rb.GetComponent<PlayerHitBox>().player != localPlayer && rb.GetComponent<PlayerHitBox>().isDis == true && rb.GetComponent<PlayerHitBox>().gameObject.transform.localScale.x != 0.001f)
                    {
                        rb.GetComponent<PlayerHitBox>().Dismember();
                        Debug.Log("Dis");
                        GameObject spawnedObject = Instantiate(BloodRemains, rb.transform.position, Quaternion.identity);
                        NetworkServer.Spawn(spawnedObject);
                    }
                }
            }
        }
        StartCoroutine(DestroyGranateDelayed(0.01f));
    }

    IEnumerator DestroyGranateDelayed(float delay)
    {
        yield return new WaitForSeconds(delay);
        NetworkServer.Destroy(gameObject);
    }

    float CalculateDamage(float distance)
    {
        if (distance <= 2)
        {
            return damage; // Полный урон
        }
        else if (distance >= radius)
        {
            return 0; // Урона нет
        }
        else
        {
            // Линейная интерполяция урона в зависимости от расстояния
            float normalizedDistance = Mathf.InverseLerp(2, radius, distance);
            return Mathf.Lerp(damage, 0, normalizedDistance);
        }
    }
}
