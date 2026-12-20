using Mirror;
using UnityEngine;

public class ClassData : NetworkBehaviour
{
    [SyncVar] public string className;
    [SyncVar] public string mainWeaponPath;
    [SyncVar] public string secondWeaponPath;
    [SyncVar] public string classGadgetPath;
    [SyncVar] public string granatePath; // Путь к префабу гранаты
    [SyncVar] public int teamIndex;
    [SyncVar] public PlayerWeapon mainWeapon;
    [SyncVar] public PlayerWeapon secondWeapon;
    [SyncVar] public PlayerWeapon classGadget;
    [SyncVar] public PlayerGranate granate; // Новая граната
    /*    [SyncVar] public string mainWeaponPath;
    [SyncVar] public string secondWeaponPath;*/
}