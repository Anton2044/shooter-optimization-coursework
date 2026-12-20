using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class Destroy : NetworkBehaviour
{
    [SerializeField] public float time = 2;

    private void Start()
    {
        StartCoroutine(DestroyAfterDelay());
    }

    private IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(time);
        NetworkServer.Destroy(gameObject);
    }
}
