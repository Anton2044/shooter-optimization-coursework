using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParentNull : MonoBehaviour
{
    void Start()
    {
        gameObject.transform.parent = null;
    }
}
