using UnityEngine;
using Mirror;
using Telepathy;
using System.Collections;

public class Medkit_drop : NetworkBehaviour
{
    public float upForce = 5f;        // Сила подлета вверх
    public float sideForce = 3f;      // Сила разлета в стороны
    public float duration = 2.0f; // Время уменьшения
    private float elapsed = 0f;
    public bool isActivated = false;

    public SphereCollider physicalCollider;

    private Vector3 initialScale;
    private Vector3 targetScale = Vector3.zero;

    void Start()
    {
        initialScale = transform.localScale;
    }

    private void Update()
    {
        if (isActivated && elapsed < duration)
        {
            elapsed += Time.deltaTime;

            transform.localScale = Vector3.Lerp(initialScale, targetScale, elapsed / duration);
        }
    }


    private IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(duration);
        NetworkServer.Destroy(gameObject);
    }

    [ServerCallback]
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerScript>())
        {
            PlayerScript player = other.GetComponent<PlayerScript>();
            if (!player.death && !isActivated && !player.isHealing && player.hp < player.BaseHp)
            {
                isActivated = true;
                physicalCollider.enabled = false;
                player.Healing();
                StartCoroutine(DestroyAfterDelay());
            }
        }
    }
}
