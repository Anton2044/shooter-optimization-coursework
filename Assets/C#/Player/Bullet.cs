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

    private Collider bulletCollider;
    private static readonly List<Collider> s_ownerCollidersCache = new List<Collider>(16);

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        bulletCollider = GetComponent<Collider>();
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
        if (rb != null)
        {
            rb.linearVelocity = initialVelocity;
        }
    }

    [Server]
    public void Initialize(Vector3 direction)
    {
        initialVelocity = direction.normalized * bulletData.speed;
        rb.linearVelocity = initialVelocity;
    }

    private void OnOwnerChanged(PlayerScript oldOwner, PlayerScript newOwner)
    {
        if (newOwner != null)
        {
            IgnoreOwnerColliders(newOwner);
        }
    }

    private void IgnoreOwnerColliders(PlayerScript player)
    {
        if (bulletCollider == null || player == null) return;

        s_ownerCollidersCache.Clear();
        player.GetComponentsInChildren(s_ownerCollidersCache);

        for (int i = 0; i < s_ownerCollidersCache.Count; i++)
        {
            Collider col = s_ownerCollidersCache[i];
            if (col != null)
            {
                Physics.IgnoreCollision(bulletCollider, col, true);
            }
        }
    }

    private IEnumerator SelfDestruct()
    {
        yield return new WaitForSeconds(bulletData.lifetime);

        if (explosionData != null && explosionData.explodeAfterTime)
        {
            HandleExplosion();
        }

        NetworkServer.Destroy(gameObject);
    }

    [ServerCallback]
    private void OnCollisionEnter(Collision collision)
    {
        GameObject hitObject = collision.gameObject;

        PlayerScript hitPlayer = null;
        if (hitObject.TryGetComponent(out PlayerHitBox box))
            hitPlayer = box.player;
        else
            hitObject.TryGetComponent(out hitPlayer);

        if (hitPlayer != null && hitPlayer == owner)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        Vector3 hitPoint = contact.point;
        Vector3 hitNormal = contact.normal;
        Vector3 bulletDir = rb.linearVelocity.sqrMagnitude > 0.0001f ? rb.linearVelocity.normalized : transform.forward;
        float distance = Vector3.Distance(spawnPosition, hitPoint);

        if (hitObject.TryGetComponent(out IImpactHandler impactHandler))
        {
            impactHandler.HandleImpact(this, hitPoint, hitNormal, distance);
        }

        if (box != null)
        {
            if (box.player != owner)
            {
                float rawDamage = CalculateDamage(distance) * box.multiply;
                int adjustedDamage = Mathf.FloorToInt(rawDamage + 0.5f);

                Quaternion decalRotation = Quaternion.LookRotation(bulletDir);
                ParticleSystem hitEffectInstance = Instantiate(bulletVFX.defaultHitEffect, hitPoint, decalRotation);
                NetworkServer.Spawn(hitEffectInstance.gameObject);

                PlayerScript player = box.player;
                player.playerKiller = owner.transform;

                if (player.hp > 0 && player.hp <= 100)
                {
                    if (!box.isCrit)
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
                        owner.RpcAddEntry("Player_Damage", "ENEMY HIT", player.hp);
                        owner.RpcAddEntry("Player_Kill", "ENEMY KILLED", 25);
                        owner.AddOneKillCmd();
                    }
                    else
                    {
                        owner.RpcAddEntry("Player_Damage", "ENEMY HIT", adjustedDamage);
                    }
                }

                if (player.hp - adjustedDamage <= 0 && !player.death)
                {
                    owner.InvokeLogKill(player.gameObject.name);
                    owner.InvokeTriggerKill();
                    player.soundMixManager_Hit.invokeClip(2);
                    KillFeed.Instance.AddKillFeedEntry(owner.name, Color.red, owner.currentWeapon.name, player.name, Color.blue);
                    owner.soundMixManager_Projectiles.invokeClip(Random.Range(4, 8));
                }

                player.RpcDamageHP(adjustedDamage, owner.transform);
            }
        }
        else if (hitObject.TryGetComponent(out Claymore claymore))
        {
            claymore.Explode();
        }

        if (explosionData != null && explosionData.explodeOnImpact)
        {
            HandleExplosion();
            NetworkServer.Destroy(gameObject);
            return;
        }

        if (hitObject.TryGetComponent(out DecalHandler decalHandler))
        {
            HandleSpecialImpact(hitPoint, hitNormal, decalHandler);
        }
        else
        {
            HandleDefaultImpact(hitPoint, hitNormal);
        }

        if (hitObject.TryGetComponent(out Target target) && target.hp > 0)
        {
            target.hp -= (int)bulletData.maxDamage;
            if (target.hp <= 0)
            {
                target.Push_Down();
            }
        }

        NetworkServer.Destroy(gameObject);
    }

    [Server]
    private void HandleExplosion()
    {
        ExplosionHandler.ProcessExplosion(transform.position, owner, explosionData);
    }


    [Server]
    private void HandleDefaultImpact(Vector3 point, Vector3 normal)
    {
        if (bulletVFX.wallHoleDecal != null)
        {
            var decal = Instantiate(bulletVFX.wallHoleDecal, point, Quaternion.LookRotation(-normal));
            NetworkServer.Spawn(decal);
        }
    }

    [Server]
    private void HandleSpecialImpact(Vector3 point, Vector3 normal, DecalHandler decalHandler)
    {
        GameObject prefab = decalHandler.decal != null ? decalHandler.decal : bulletVFX.wallHoleDecal;
        var decal = Instantiate(prefab, point, Quaternion.LookRotation(-normal));
        NetworkServer.Spawn(decal);
    }

    public float CalculateDamage(float distance)
    {
        if (distance <= bulletData.falloffStartDistance) return bulletData.maxDamage;
        if (distance >= bulletData.falloffEndDistance) return bulletData.minDamage;

        float t = (distance - bulletData.falloffStartDistance) / (bulletData.falloffEndDistance - bulletData.falloffStartDistance);
        return Mathf.Lerp(bulletData.maxDamage, bulletData.minDamage, t);
    }
}