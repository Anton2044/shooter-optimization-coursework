using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class FakeBullet : MonoBehaviour
{
    [SerializeField] public float time = 2;
    [SerializeField] public Vector3 direction;
    [SerializeField] public TrailRenderer trail;

    public float speed = 100f;
    private RaycastHit currentHit;
    private Ray currentRay;

    private void Start()
    {
        // Запускаем корутину для самоуничтожения
        StartCoroutine(SelfDestruct());
        StartCoroutine(TrailActivating());

        // Устанавливаем начальную скорость
        GetComponent<Rigidbody>().linearVelocity = direction.normalized * speed;
    }

    private IEnumerator TrailActivating()
    {
        yield return new WaitForSeconds(0.05f);
        trail.enabled = true;
    }

    private IEnumerator SelfDestruct()
    {
        yield return new WaitForSeconds(time);
        Destroy(gameObject); // Просто Destroy, без NetworkServer
    }

    private void OnCollisionEnter(Collision collision)
    {
        Destroy(gameObject); // Просто Destroy
    }
}
