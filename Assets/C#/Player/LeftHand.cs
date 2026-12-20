using UnityEngine;
using Mirror;

public class LeftHand : NetworkBehaviour
{
    Animator animator;
    void Start()
    {
        animator = GetComponent<Animator>();
    }

    public void MedicsWeapons()
    {
        animator.SetTrigger("HealingWeapons");
    }

    public void Weapon_Grab_1()
    {
        animator.SetTrigger("Weapon_Grab_1");
    }
}
