using Mirror;
using UnityEngine;

public class AutoDeath : NetworkBehaviour
{
    [ServerCallback]
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerScript>())
        {
            other.GetComponent<PlayerScript>().death = true;
        }
        if (other.GetComponent<Medkit_drop>())
        {
            NetworkServer.Destroy(other.gameObject);
        }
        if (other.GetComponent<Ammokit_drop>())
        {
            NetworkServer.Destroy(other.gameObject);
        }
    }
}
