using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GranateLaucher : MonoBehaviour
{
    Animator animator;
    public GameObject granate;
    public Transform Spawner;
    public ParticleSystem exp;
    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (Input.GetKey(KeyCode.G))
        {
            animator.SetTrigger("Wake");
        }
    }
    public void granadeSpawn()
    {
        Instantiate(exp, Spawner.transform.position, Spawner.transform.rotation);
        GameObject granateInstantiat = Instantiate(granate, Spawner.transform.position, Spawner.rotation);
        granateInstantiat.GetComponent<Rigidbody>().AddForce(-Spawner.forward * 50, ForceMode.Impulse);
    }
}
