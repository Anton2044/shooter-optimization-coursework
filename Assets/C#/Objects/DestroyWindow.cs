using System.Collections.Generic;
using UnityEngine;

public class DestroyWindow : MonoBehaviour
{
    [SerializeField] public GameObject DestoyableWindow;

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Bullet")
        {
            Instantiate(DestoyableWindow, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
