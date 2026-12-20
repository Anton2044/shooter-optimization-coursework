using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExplosiomTrailer : MonoBehaviour
{
    public List<GameObject> exp1;
    public List<GameObject> exp2;
    public List<GameObject> exp3;

    void Update()
    {
        if (Input.GetKey(KeyCode.B))
        {
            foreach (var i in exp1)
            {
                i.SetActive(true);
            }
        }
        if (Input.GetKey(KeyCode.N))
        {
            foreach (var i in exp2)
            {
                i.SetActive(true);
            }
        }
        if (Input.GetKey(KeyCode.M))
        {
            foreach (var i in exp3)
            {
                i.SetActive(true);
            }
        }
    }
}
