using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroyConditioner : MonoBehaviour
{
    public GameObject destroyableConditioner;
    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Bullet")
        {
            destroyableConditioner.SetActive(true);
            Destroy(gameObject);
        }
    }
}
