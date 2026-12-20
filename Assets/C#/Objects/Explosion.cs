using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Explosion : MonoBehaviour
{
    [SerializeField] public GameObject exp;
    [SerializeField] public bool boom;
    [SerializeField] public bool ifBoom = true;
    [SerializeField] public float time = 0.5f;


    private void Update()
    {
        if (boom)
        {
            time -= Time.deltaTime;
            if (time < 0 && ifBoom)
            {
                ifBoom = false;
                Explode();
            }
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Bullet")
        {
            Explode();
        }
    }
    public void Explode()
    {
        Instantiate(exp, transform.position, transform.rotation);
        Instantiate(exp, transform.position, transform.rotation);
        Collider[] overlapeCol = Physics.OverlapSphere(transform.position, 25f);

        for (int i = 0; i < overlapeCol.Length; i++)
        {
            Rigidbody rigidbody = overlapeCol[i].attachedRigidbody;
            if (rigidbody)
            {
                if (rigidbody.tag == "Destroyable")
                {
                    rigidbody.isKinematic = false;
                }
                if (rigidbody.tag == "Enemy")
                {
                    //if (rigidbody.GetComponent<Explosion>())
                    {
                        //rigidbody.GetComponent<Explosion>().Explode();
                    }

                }
                else
                {
                    Destroy(gameObject);
                }
                rigidbody.AddExplosionForce(10000, transform.position, 25f);
            }
        }
        Destroy(gameObject);
    }
}
