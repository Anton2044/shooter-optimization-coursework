using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Laser : MonoBehaviour
{
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] public GameObject startLaser;
    [SerializeField] public Camera fpsCam;

    private void Update()
    {
        Ray ray = new Ray(startLaser.transform.position, new Vector3(0f,0f,0f));

        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            lineRenderer.enabled = true;
            var secondPosition = hit.point;
            lineRenderer.SetPosition(0, startLaser.transform.position);
            lineRenderer.SetPosition(1, secondPosition);
        }
        else
        {
            lineRenderer.enabled = false;
        }
    }
}