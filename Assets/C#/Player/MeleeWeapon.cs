using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MeleeWeapon : MonoBehaviour
{
    public GameObject mainWeapon;
    public GameObject secondWeapon;
    public GameObject meleeWeapon;
    public GameObject exp;
    public PlayerScript Player;
    Animator anim;
    void Start()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (Input.GetKey(KeyCode.Mouse0))
        {
            anim.SetTrigger("Attack");
        }
    }

 
}
