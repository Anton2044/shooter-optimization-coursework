using UnityEngine;
using Mirror;

public class DestructibleObjectWithReplace : MonoBehaviour
{
    public Mesh meshFilter;
    public float hp = 100;
    public ParticleSystem HitEffect;

    [ServerCallback]
    public void Destroy()
    {
        ParticleSystem hitEffectInstance = Instantiate(HitEffect, transform.position, transform.rotation);
        NetworkServer.Spawn(hitEffectInstance.gameObject);
        gameObject.GetComponent<MeshFilter>().mesh = meshFilter;
        gameObject.GetComponent<DestructibleObjectWithReplace>().enabled = false;
    }
}

