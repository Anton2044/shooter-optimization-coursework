using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroySpecialObject : MonoBehaviour
{
    [SerializeField] public int hp = 5;

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Bullet")
        {
            hp--;
        }
    }
}
