using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ElectroStation : MonoBehaviour
{
    [SerializeField] public float hp = 1000;
    [SerializeField] public bool isDestroy = false;
    void Start()
    {
        
    }


    void Update()
    {
        if (hp <= 0)
        {
            isDestroy = true;
        }
            
    }
}
