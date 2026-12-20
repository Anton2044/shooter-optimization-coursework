using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class ProceduralRecoil : MonoBehaviour
{
    public PlayerScript player;

    public Vector3 currentRotation, targerRotation, targetPosition, currentPosition, initialGunPosition;

    public float recoilX;
    public float recoilY;
    public float recoilZ;
    public float kickBackZ;

    public float snappiness, returnAmount;

    void OnEnable()
    {
        transform.localPosition = initialGunPosition;
        returnAmount = 3.25f;
        recoilX = -1.35f;
        kickBackZ = 0.03f;
    }

    public void SetDefaultPosition()
    {
        player.recoilPositionSync = initialGunPosition;
        currentPosition = initialGunPosition;
        transform.localPosition = initialGunPosition;
    }

    void Update()
    {
        player.recoilRotationSync = Vector3.Lerp(player.recoilRotationSync, Vector3.zero, Time.deltaTime * returnAmount);
        currentRotation = Vector3.Slerp(currentRotation, player.recoilRotationSync, Time.fixedDeltaTime * snappiness);
        transform.localRotation = Quaternion.Euler(currentRotation);

        Back();
    }

    public void Back()
    {
        player.recoilPositionSync = Vector3.Lerp(player.recoilPositionSync, initialGunPosition, Time.deltaTime * returnAmount);
        currentPosition = Vector3.Lerp(currentPosition, player.recoilPositionSync, Time.fixedDeltaTime * snappiness);
        transform.localPosition = currentPosition;
    }

    public void RecoilHigh()
    {
        player.recoilPositionSync -= new Vector3(0,0,kickBackZ);
        player.recoilRotationSync += new Vector3(recoilX, Random.Range(-recoilY, recoilY), Random.RandomRange(-recoilZ, recoilZ));
    }

    public void RecoilLow()
    {
        player.recoilPositionSync -= new Vector3(0, 0, kickBackZ / 5);
        player.recoilRotationSync += new Vector3(0, Random.Range(-recoilY, recoilY) / 4, Random.RandomRange(-recoilZ, recoilZ) / 4);
    }
}
