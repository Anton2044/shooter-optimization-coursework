using Mirror;
using UnityEngine;

public class ExplosionData : NetworkBehaviour
{
    public bool explodeOnImpact = false;
    public bool explodeAfterTime = false;
    public float radius = 5f;
    public float explosionForce = 65f; // Сила отбрасывания
    public float maxDamage = 100f;

    [Header("Damage Falloff")]
    public float fullDamageRadius = 2f; // Радиус, в котором урон максимальный
    public float minDamageRadius = 5f;  // Радиус, на границе которого урон минимальный (или 0)

    [Header("VFX")]
    public ParticleSystem explosionEffect; // ExpEffect, BigExpEffect и т.д.
}