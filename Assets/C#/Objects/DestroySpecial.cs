using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroySpecial : MonoBehaviour
{
    [SerializeField] public float time = 5;
    Rigidbody rigidbody;

    private void Start()
    {
        rigidbody = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (rigidbody.isKinematic == false)
        {
            if (time > 0)
            {
                time -= Time.deltaTime;
            }
            if (time <= 0)
            {
                Destroy(gameObject);
            }
        }
    }
}
