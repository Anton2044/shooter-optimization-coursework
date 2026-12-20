using Mirror;
using UnityEngine;
using UnityEngine.UI;

public class ClassButton : NetworkBehaviour
{
    [SerializeField] public Image iconImage;
    [SyncVar] public string ClassName;
    /*[SyncVar] public int ClassId;
    [SyncVar] public string ClassName;
    [SyncVar] public Weapon MainWeapon;
    [SyncVar] public Weapon SecondaryWeapon;
    [SyncVar] public Weapon Gadget;*/

}
