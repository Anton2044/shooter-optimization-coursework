using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Mirror;
using Unity.Cinemachine;
using UnityEngine.Audio;

public class FakeGun : NetworkBehaviour
{
    [SerializeField] public PlayerScript Player;
    [SerializeField] public GameObject BoomTarget;
    [SerializeField] public Transform BulletTarget;
    [SerializeField] public GameObject BulletDown;

}
