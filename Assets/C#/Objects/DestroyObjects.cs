using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroyObjects : MonoBehaviour
{
    [SerializeField] List<Rigidbody> rb;
    [SerializeField] GameObject destroyTarget;
    [SerializeField] List<GameObject>  destroyNull;

    void Update()
    {
        if (destroyTarget.GetComponent<DestroySpecialObject>().hp <= 0)
        {
            for (int i = 0; i < rb.Count; i++)
            {
                rb[i].isKinematic = false;
                rb[i].transform.SetParent(null);
            }
            Destroy(gameObject);
        }
    }
}
