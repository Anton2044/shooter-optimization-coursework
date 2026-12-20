using Mirror;
using UnityEngine;

public class PlayerParameters : NetworkBehaviour
{
    [SyncVar] public int defaultCount_HP;
    [SyncVar] public float defaultCount_walkSpeed;
    [SyncVar] public float defaultCount_runSpeed;
    [SyncVar] public int defaultCount_jumpForce;
}
