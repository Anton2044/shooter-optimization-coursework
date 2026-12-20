using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Parkour : MonoBehaviour
{
    [SerializeField] PlayerScript player;
    [SerializeField] Camera camera;
    [SerializeField] BoxCollider TriggerBox;

    private void OnTriggerEnter(Collider other)
    {
        if (Input.GetKey(KeyCode.Space))
        {
            //transform.transform.position = Vector3.Lerp(transform.transform.position, player.transform.position + new Vector3(0, 150, 0), Time.deltaTime * 1f);
        }
    }
}
