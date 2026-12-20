using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestUp : MonoBehaviour
{
    [SerializeField] SpringJoint joint;
    void Start()
    {
        joint = GetComponent<SpringJoint>();
    }

    void Update()
    {
        joint.maxDistance -= 0.01f;
    }
}
