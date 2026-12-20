using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SplashDamage : NetworkBehaviour
{
    [SyncVar] public bool isInside = false;
    [SerializeField] public MeshCollider collider;
    [SyncVar] public float damageCycleInterval = 1.95f;    // Интервал цикла захвата в секундах
    [SyncVar] public float damageToApply = 4f;
    [SyncVar] public bool isActive = true;

    [SyncVar] public bool isFire;

    public List<PlayerScript> playersInside = new List<PlayerScript>();
    [SerializeField] public float time = 10;

    private void Start()
    {
        StartCoroutine(DestroyAfterDelay());
    }

    private IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(time - 0.2f);
        isActive = false;
        foreach (var i in playersInside)
        {

            PlayerScript player = i.GetComponent<PlayerScript>();
            player.isBurning = false;

        }
        yield return new WaitForSeconds(0.2f);
        NetworkServer.Destroy(gameObject);
    }
    private void Update()
    {
        damageCycleInterval += Time.deltaTime;
        if (isServer)
        {
            HandleCaptureReward();
        }
    }

    [Server]
    void HandleCaptureReward()
    {
        damageCycleInterval += Time.deltaTime;

        if (damageCycleInterval >= 1f)
        {
            damageCycleInterval = 0f;
            foreach (PlayerScript player in playersInside)
            {
                player.RpcDamageHP(damageToApply, gameObject.transform);
            }
        }
    }


    [Server]
    private void OnTriggerEnter(Collider other)
    {
        PlayerScript player = other.GetComponent<PlayerScript>();
        if (player != null && !player.death)
        {
            isInside = true;
            if (isFire)
            {
                player.isBurning = true;
            }
            playersInside.Add(player);
        }
    }

    [Server]
    private void OnTriggerExit(Collider other)
    {
        PlayerScript player = other.GetComponent<PlayerScript>();
        if (player != null)
        {
            isInside = false;
            if (isFire)
            {
                player.isBurning = false;
            }
            playersInside.Remove(player);
        }
    }

}
