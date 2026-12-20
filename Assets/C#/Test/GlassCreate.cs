using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GlassCreate : MonoBehaviour
{
    public List<GameObject> newGlass;

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Bullet" || other.tag == "Player")
        {
            Destroy(gameObject);
            foreach (var i in newGlass)
            {
                i.SetActive(true);
                i.transform.parent = null;
            }
        }
    }
}
