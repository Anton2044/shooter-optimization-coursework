using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AirDefence : MonoBehaviour
{
    public float AttackTime = 10;

    public List<GameObject> Planes;
    public AudioSource AttackAir;

    void Update()
    {
        AttackTime -= Time.deltaTime;
        if (AttackTime < 0)
        {
            foreach (var i in Planes)
            {
                i.SetActive(true);
            }
            AttackAir.Play();
        }
    }
}
