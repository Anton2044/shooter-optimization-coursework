using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class Vaulting : NetworkBehaviour
{
    public float jumpHeight = 2f;
    public float jumpDistance = 1f;
    public float minSpeed = 5f;
    public Transform vaultTrigger;

    private CharacterController controller;

    void Start()
    {
        
    }

    private void Update()
    {
        
    }

}
