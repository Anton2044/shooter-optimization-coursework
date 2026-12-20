using UnityEngine;
using Mirror;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.UIElements;

[RequireComponent(typeof(Rigidbody))]
public class Bullet : NetworkBehaviour
{
    [Header("Configuration")]
    [SerializeField] public BulletData bulletData;
    [SerializeField] private BulletVFX bulletVFX;
    [SerializeField] private ExplosionData explosionData; // Может быть null, если пуля не взрывается

    [SyncVar]
    private Vector3 initialVelocity;

    private Vector3 spawnPosition;
    [SyncVar(hook = nameof(OnOwnerChanged))]
    public PlayerScript owner;

    private Rigidbody rb;

    public struct CollisionData
    {
        public Vector3 Point;
        public Vector3 Normal;
        public Vector3 BulletDirection; // Добавляем направление пули
        public GameObject OtherObject;
    }
    private Queue<CollisionData> collisionQueue = new Queue<CollisionData>();
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        spawnPosition = transform.position;
        StartCoroutine(SelfDestruct());
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        // Устанавливаем скорость на клиенте для плавной интерполяции
        if (rb != null)
        {
            rb.linearVelocity = initialVelocity;
        }
    }

    [Server]
    public void Initialize(Vector3 direction)
    {
        // Owner уже задан до спавна, тут просто считаем скорость
        initialVelocity = direction.normalized * bulletData.speed;
        rb.linearVelocity = initialVelocity;
    }


    // Хук SyncVar-а
    private void OnOwnerChanged(PlayerScript oldOwner, PlayerScript newOwner)
    {
        if (newOwner != null)
        {
            IgnoreOwnerColliders(newOwner);
        }
    }

    private void IgnoreOwnerColliders(PlayerScript player)
    {
        Collider bulletCollider = GetComponent<Collider>();
        // Берем коллайдеры владельца (ищем и в родителях, и в детях на всякий случай)
        Collider[] playerColliders = player.GetComponentsInChildren<Collider>();

        foreach (var col in playerColliders)
        {
            if (col != null && bulletCollider != null)
            {
                Physics.IgnoreCollision(bulletCollider, col, true);
            }
        }
    }

    private IEnumerator SelfDestruct()
    {
        yield return new WaitForSeconds(bulletData.lifetime);

        // Если пуля должна взорваться по истечении времени
        if (explosionData != null && explosionData.explodeAfterTime)
        {
            HandleExplosion();
        }

        NetworkServer.Destroy(gameObject);
    }

    [ServerCallback]
    private void OnCollisionEnter(Collision collision)
    {
        var hitObject = collision.gameObject;

        PlayerScript hitPlayer = null;
        if (hitObject.TryGetComponent(out PlayerHitBox box)) hitPlayer = box.player;
        else hitObject.TryGetComponent(out hitPlayer);

        if (hitPlayer != null && hitPlayer == owner)
        {
            return;
        }

        collisionQueue.Enqueue(new CollisionData
        {
            Point = collision.contacts[0].point,
            Normal = collision.contacts[0].normal,
            BulletDirection = rb.linearVelocity.normalized,
            OtherObject = collision.gameObject
        });

        CollisionData data = collisionQueue.Dequeue();

        // Ищем обработчик столкновений на объекте, в который попали
        var impactHandler = collision.gameObject.GetComponent<IImpactHandler>();

        if (impactHandler != null)
        {
            float distance = Vector3.Distance(spawnPosition, data.Point);
            impactHandler.HandleImpact(this, data.Point, data.Normal, distance);
        }

        if (data.OtherObject.TryGetComponent(out PlayerHitBox hitBox))
        {
            if (hitBox.player != owner)
            {
                float dist = Vector3.Distance(spawnPosition, data.Point);
                float rawDamage = CalculateDamage(dist) * hitBox.multiply;

                // 2. Округляем по твоему правилу (x.5 -> вверх, x.49 -> вниз)
                // Используем int, так как урон стал целочисленным
                int adjustedDamage = Mathf.FloorToInt(rawDamage + 0.5f);

                Vector3 bulletDir = data.BulletDirection;
                Vector3 normal = data.Normal;

                Vector3 up = Vector3.Cross(bulletDir, normal).normalized;
                Quaternion decalRotation = Quaternion.LookRotation(data.BulletDirection);
                ParticleSystem hitEffectInstance2 = Instantiate(bulletVFX.defaultHitEffect, data.Point, decalRotation);
                NetworkServer.Spawn(hitEffectInstance2.gameObject);

                PlayerScript player = hitBox.player;
                player.playerKiller = owner.transform;
                Debug.Log(owner.classData.mainWeaponPath);

                if (player.hp > 0 && player.hp <= 100)
                {
                    if (!hitBox.isCrit)
                    {
                        owner.InvokeTriggerDefault();
                        owner.soundMixManager_Projectiles.invokeClip(Random.Range(0, 2));
                        player.soundMixManager_Hit.invokeClip(Random.Range(0, 2));
                    }
                    else
                    {
                        owner.InvokeTriggerCritical();
                        owner.soundMixManager_Projectiles.invokeClip(Random.Range(2, 4));
                        player.soundMixManager_Hit.invokeClip(Random.Range(0, 2));
                    }

                    if (player.hp - adjustedDamage <= 0 && !player.death)
                    {
                        owner.GetComponent<PlayerScript>().RpcAddEntry("Player_Damage", "ENEMY HIT", player.hp);
                        owner.GetComponent<PlayerScript>().RpcAddEntry("Player_Kill", "ENEMY KILLED", 25);
                        owner.GetComponent<PlayerScript>().AddOneKillCmd();
                    }
                    else
                    {
                        owner.GetComponent<PlayerScript>().RpcAddEntry("Player_Damage", "ENEMY HIT", adjustedDamage);
                    }
                }

                if (hitBox.isDis == true)
                {
                    //hitBox.Dismember();
                    //Debug.Log("Dis");
                    //GameObject spawnedObject = Instantiate(bulletVFX.bloodRemains, data.Point, decalRotation);
                    //NetworkServer.Spawn(spawnedObject);
                }
                if (player.hp - adjustedDamage <= 0)
                {
                    //CmdCreateExplosion(player.transform.position, 50000f, 50f); // Позиция, сила, радиус

                    if (!player.death)
                    {
                        owner.InvokeLogKill(player.gameObject.name);
                        owner.InvokeTriggerKill();
                        player.soundMixManager_Hit.invokeClip(2);
                        KillFeed.Instance.AddKillFeedEntry($"{owner.name}", Color.red, owner.currentWeapon.name, $"{player.name}", Color.blue);
                        owner.soundMixManager_Projectiles.invokeClip(Random.Range(4, 8));
                    }
                }
                player.RpcDamageHP(adjustedDamage, owner.transform);
            }
        }
        else if (data.OtherObject.TryGetComponent(out Claymore claymore))
        {
            claymore.Explode();
        }

        if (explosionData != null && explosionData.explodeOnImpact)
        {
            HandleExplosion();
            NetworkServer.Destroy(gameObject);
            return; // Прекращаем дальнейшую обработку
        }

        if (data.OtherObject.GetComponent<DecalHandler>())
        {
            HandleSpecialImpact(data.Point, data.Normal, data.OtherObject.GetComponent<DecalHandler>());
        }
        else // Если специального обработчика нет, используем стандартный
        {
            HandleDefaultImpact(data.Point, data.Normal);
        }

        if (data.OtherObject.GetComponent<Target>())
        {
            if (data.OtherObject.GetComponent<Target>().hp > 0)
            {
                data.OtherObject.GetComponent<Target>().hp -= (int)bulletData.maxDamage;
                if (data.OtherObject.GetComponent<Target>().hp <= 0)
                {
                    data.OtherObject.GetComponent<Target>().Push_Down();
                }
            }
        }

        NetworkServer.Destroy(gameObject);
    }

    [Server]
    private void HandleExplosion()
    {
        // Логика взрыва теперь будет в отдельном компоненте/методе.
        // Для простоты можно пока оставить здесь или вызвать ExplosionHandler
        ExplosionHandler.ProcessExplosion(transform.position, owner, explosionData);
    }

    [Server]
    private void HandleDefaultImpact(Vector3 point, Vector3 normal)
    {
        // Создание стандартного эффекта попадания и декали
        /*if (bulletVFX.defaultHitEffect != null)
        {
            var effect = Instantiate(bulletVFX.defaultHitEffect, point, Quaternion.LookRotation(normal));
            NetworkServer.Spawn(effect.gameObject);
        }*/

        if (bulletVFX.wallHoleDecal != null)
        {
            // Логика создания декали...
            var decal = Instantiate(bulletVFX.wallHoleDecal, point, Quaternion.LookRotation(-normal));
            NetworkServer.Spawn(decal);
        }
    }

    [Server]
    private void HandleSpecialImpact(Vector3 point, Vector3 normal, DecalHandler decalHandler)
    {
        if (decalHandler.decal != null)
        {
            // Логика создания декали...
            var decal = Instantiate(decalHandler.decal, point, Quaternion.LookRotation(-normal));
            NetworkServer.Spawn(decal);
        }
        else
        {
            var decal = Instantiate(bulletVFX.wallHoleDecal, point, Quaternion.LookRotation(-normal));
            NetworkServer.Spawn(decal);
        }
    }

    // Метод для расчета урона можно вынести в BulletData
    public float CalculateDamage(float distance)
    {
        if (distance <= bulletData.falloffStartDistance) return bulletData.maxDamage;
        if (distance >= bulletData.falloffEndDistance) return bulletData.minDamage;

        float t = (distance - bulletData.falloffStartDistance) / (bulletData.falloffEndDistance - bulletData.falloffStartDistance);
        return Mathf.Lerp(bulletData.maxDamage, bulletData.minDamage, t);
    }


}
