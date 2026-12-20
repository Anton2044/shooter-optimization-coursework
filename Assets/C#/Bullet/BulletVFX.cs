using UnityEngine;
using System.Collections.Generic;
using Mirror;

public class BulletVFX : NetworkBehaviour
{
    [Header("Player Hit")]
    public ParticleSystem playerHitEffect; // Раньше HitEffect2
    public GameObject bloodRemains;

    [Header("Environment Hit")]
    public ParticleSystem defaultHitEffect;
    public ParticleSystem electronicHitEffect;
    public ParticleSystem trashHitEffect;
    public GameObject wallHoleDecal;

    // Сюда можно добавить и звуки, если хотите
}