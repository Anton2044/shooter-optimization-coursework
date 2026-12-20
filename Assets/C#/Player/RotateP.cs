using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RotateP : MonoBehaviour
{
    public GraplinGun graplinGun;

    private void Update()
    {
        if (!graplinGun.IsGrappling()) return;
        transform.LookAt(graplinGun.GetGrapplePoint());
    }
}
