using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bomber : MonoBehaviour
{
    public float speed = -1;

    void Update()
    {
        gameObject.transform.position += new Vector3(0,0,speed);
    }
}
