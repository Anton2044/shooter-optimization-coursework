using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MiniAntenna : MonoBehaviour
{
    [SerializeField] public float hp;
    [SerializeField] public List<GameObject> parts;
    [SerializeField] public List<GameObject> explosions;
    [SerializeField] public GameObject explosionTarget;
   
    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Bullet") 
        { 

        }
        if (hp <= 0)
        {
            foreach (var i in parts)
            {
                i.GetComponent<Rigidbody>().isKinematic = false;
            }
            foreach (var i in explosions)
            {
                i.SetActive(true);
            }

            Collider[] colliders = Physics.OverlapSphere(explosionTarget.transform.position, 20);
            for (int i = 0; i < colliders.Length; i++)
            {
                Rigidbody rigidbody = colliders[i].attachedRigidbody;
                if (rigidbody)
                {
                    if (rigidbody.isKinematic == false || (rigidbody.isKinematic == true && rigidbody.GetComponent<MeshCollider>().convex == true))
                    {
                        rigidbody.isKinematic = false;
                        rigidbody.AddExplosionForce(2000, explosionTarget.transform.position, 20);
                    }
                }
            }
        }
    }
}
