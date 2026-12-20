using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tv : MonoBehaviour
{
    [SerializeField] public List<GameObject> explosions;

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Bullet")
        {
            foreach (var i in explosions)
            {
                i.SetActive(true);
            }
        }
    }
}
