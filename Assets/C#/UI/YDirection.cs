using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class YDirection : MonoBehaviour
{
    [SerializeField] public Transform Player;
    [SerializeField] public bool Sector;
    void Update()
    {
        if (Sector)
        {
            NetworkIdentity player = NetworkClient.connection.identity;
            Transform playerCamera = player.GetComponent<PlayerScript>().camera.transform;

            Player = playerCamera;
        }
        Quaternion _rotation = transform.rotation;
        _rotation.eulerAngles = new Vector3(_rotation.eulerAngles.x, Player.transform.rotation.eulerAngles.y, _rotation.eulerAngles.z);
        transform.rotation = _rotation;
    }
}
