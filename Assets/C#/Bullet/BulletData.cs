using Mirror;
using UnityEngine;


public class BulletData : NetworkBehaviour
{
    [Header("Core Stats")]
    public float speed = 100f;
    public float lifetime = 2f;

    [Header("Damage Falloff")]
    public float maxDamage = 50f;
    public float minDamage = 10f;
    public float falloffStartDistance = 10f; // Дистанция, до которой урон максимальный
    public float falloffEndDistance = 50f;   // Дистанция, после которой урон минимальный
}