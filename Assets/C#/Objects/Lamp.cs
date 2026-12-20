using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Lamp : MonoBehaviour
{
    [SerializeField] HingeJoint joint1;
    [SerializeField] HingeJoint joint2;
    [SerializeField] HingeJoint joint3;
    [SerializeField] HingeJoint joint4;

    [SerializeField] GameObject sparks1;
    [SerializeField] GameObject sparks2;
    [SerializeField] GameObject sparks3;
    [SerializeField] GameObject sparks4;

    void Update()
    {
        if (joint1 == null)
        {
            sparks1.SetActive(true);
        }
        if (joint2 == null)
        {
            sparks2.SetActive(true);
        }
        if (joint3 == null)
        {
            sparks3.SetActive(true);
        }
        if (joint4 == null)
        {
            sparks4.SetActive(true);
        }
    }
}
