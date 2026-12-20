using Mirror;
using System.Collections;
using UnityEngine;

public class Claymore : NetworkBehaviour
{
    [SerializeField] public PlayerScript localPlayer;
    [SerializeField] public GameObject BloodRemains;
    public GameObject explosionEffect;
    public int radius = 5;
    public int damage = 100;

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
            if (rb != null && rb.gameObject != gameObject) // Убеждаемся, что не толкаем сам снаряд
            {
                // Рассчитываем направление от взрыва к Rigidbody
                Vector3 explosionDirection = (collider.transform.position - transform.position).normalized;

                float verticalMultiplayer = 0.4f;

                Vector3 upwardsForce = Vector3.up * verticalMultiplayer;

                Vector3 combinedForceDirection = (explosionDirection + upwardsForce).normalized;
                // Применяем силу к Rigidbody для отбрасывания
                rb.AddForce(combinedForceDirection * 65f, ForceMode.Impulse); // ForceMode.Impulse для мгновенного эффекта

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

    [Server]
    private void OnTriggerEnter(Collider other)
    {
        PlayerScript player = other.GetComponent<PlayerScript>();
        if (player != null && !player.death)
        {
            Explode();
        }
    }


    float CalculateDamage(float distance)
    {
        if (distance <= 2f)
        {
            return damage; // Полный урон
        }
        else if (distance >= 5f)
        {
            return 0; // Урона нет
        }
        else
        {
            // Линейная интерполяция урона в зависимости от расстояния
            float normalizedDistance = Mathf.InverseLerp(2f, 5f, distance);
            return Mathf.Lerp(damage, 0, normalizedDistance);
        }
    }
}
