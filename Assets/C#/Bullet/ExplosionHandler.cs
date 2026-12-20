using UnityEngine;
using Mirror;
using UnityEngine.UI;

public static class ExplosionHandler
{
    [Server]
    public static void ProcessExplosion(Vector3 position, PlayerScript owner, ExplosionData data)
    {
        // 1. Создаем визуальный эффект взрыва
        if (data.explosionEffect != null)
        {
            var effect = Object.Instantiate(data.explosionEffect, position, Quaternion.identity);
            NetworkServer.Spawn(effect.gameObject);
        }

        // 2. Находим все объекты в радиусе
        Collider[] colliders = Physics.OverlapSphere(position, data.radius);

        foreach (var hitCollider in colliders)
        {
            // 3. Наносим урон игрокам
            if (hitCollider.TryGetComponent<PlayerScript>(out PlayerScript player))
            {
                if (player == owner) continue; // Не наносим урон себе

                float distance = Vector3.Distance(position, player.transform.position);
                float damage = CalculateExplosionDamage(distance, data);
                int adjustedDamage = Mathf.FloorToInt(damage + 0.5f);
                if (!player.death && damage < player.hp)
                {
                    owner.soundMixManager_Projectiles.invokeClip(Random.Range(4, 8));
                    owner.RpcAddEntry("Player_Kill", "ENEMY HIT", adjustedDamage);
                }

                if (!player.death && adjustedDamage >= player.hp)
                {
                    owner.InvokeLogKill(player.gameObject.name);
                    owner.InvokeTriggerKill();
                    player.soundMixManager_Hit.invokeClip(2);
                    KillFeed.Instance.AddKillFeedEntry($"{owner.name}", Color.red, owner.currentWeapon.name, $"{player.name}", Color.blue);
                    owner.soundMixManager_Projectiles.invokeClip(Random.Range(4, 8));
                    owner.RpcAddEntry("Player_Kill", "ENEMY KILLED", 100);
                }

                player.RpcDamageHP(adjustedDamage, owner.transform);
            }

            // 4. Применяем физическую силу
            if (hitCollider.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                rb.AddExplosionForce(data.explosionForce, position, data.radius, 1f, ForceMode.Impulse);
            }
        }
    }

    private static float CalculateExplosionDamage(float distance, ExplosionData data)
    {
        if (distance <= data.fullDamageRadius) return data.maxDamage;
        if (distance >= data.minDamageRadius) return 0f;

        float t = (distance - data.fullDamageRadius) / (data.minDamageRadius - data.fullDamageRadius);
        return Mathf.Lerp(data.maxDamage, 0, t);
    }
}