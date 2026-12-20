using UnityEngine;
using Mirror;
using System.Collections.Generic;

public class PlayerHitBox : NetworkBehaviour
{
    [SerializeField] public PlayerScript player;
    [SerializeField] public float multiply;
    [SerializeField] public bool isDis;
    [SerializeField] public bool isCrit;
    [SerializeField] public AudioSource Shot;
    [SerializeField] public List<AudioClip> shots;
    [SerializeField] public List<GameObject> blood;
    [SerializeField] public List<GameObject> decails;
    private Vector3 dism = new Vector3(0.001f, 0.001f, 0.001f);

    public void Dismember()
    {
        /*int randomIndex = 0;

        randomIndex = Random.Range(0, 4);
        Shot = gameObject.GetComponent<AudioSource>();
        // Присваиваем случайный звук AudioSource
        Shot.clip = shots[randomIndex];

        // Проигрываем звук
        Shot.PlayOneShot(shots[randomIndex]);

        gameObject.transform.localScale = dism;
        foreach (var i in blood)
        {
            i.SetActive(true);
        }
        foreach (var i in decails)
        {
            Destroy(i.gameObject);
        }
        RpcDismember();*/
    }
    [ClientRpc]
    public void RpcDismember()
    {
        gameObject.transform.localScale = dism;
        foreach (var i in blood)
        {
            i.SetActive(true);
        }
        foreach (var i in decails)
        {
            Destroy(i.gameObject);
        }
    }

}
