using UnityEngine;

public class DestroyNotNetworking : MonoBehaviour
{
    public float time = 1f;
    void Start()
    {
        Destroy(gameObject, time);   
    }
}
