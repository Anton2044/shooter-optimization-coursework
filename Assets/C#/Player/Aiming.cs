using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using Unity.Cinemachine;

public class Aiming : MonoBehaviour
{
    public Scope scopes;
    public Transform mainWeaponTransform;
    Transform OriginalmainWeaponTransform;
    public bool isAiming = false;
    public float aimingSpeed = 5f;
    public float clippingSpeed = 20f;
    public WeaponSway weaponSway;
    public Camera camera;

    public Vector3 originalWeaponPosition;
    public Quaternion originalWeaponRotation;
    public PlayerScript player;

    public bool isColliding = false;
    public Vector3 clipPreventionPosition = new Vector3(0, -0.14f, -0.28f);
    public Quaternion clipPreventionRotation;

    void Start()
    {
        originalWeaponPosition = transform.localPosition;
        originalWeaponRotation = transform.localRotation;
        clipPreventionPosition = new Vector3(transform.localPosition.x, -0.14f, -0.21f);
        clipPreventionRotation = originalWeaponRotation * Quaternion.Euler(-5f, 0, 0);
        clippingSpeed = 20f;
        //OriginalmainWeaponTransform = mainWeaponTransform;
    }
    private void Update()
    {
        AimWeapon();
        HandleClipPrevention();
    }

    void AimWeapon()
    {
        if (player.serverIsAiming) 
        {
            //mainWeaponTransform.rotation = Quaternion.identity;
            //gameObject.transform.localPosition = Vector3.Lerp(gameObject.transform.localPosition, scopes.aimCordinates, aimingSpeed * Time.deltaTime);
            //weaponSway.maxAmount = 0.01f;
            //camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, 50f, aimingSpeed * Time.deltaTime);
        }
        else
        {
            //mainWeaponTransform = OriginalmainWeaponTransform;
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, player.fov, aimingSpeed * Time.deltaTime);
            //weaponSway.maxAmount = 0.04f;
            //gameObject.transform.localPosition = Vector3.Lerp(gameObject.transform.localPosition, originalWeaponPosition, aimingSpeed * Time.deltaTime);
        }
    }

    void HandleClipPrevention()
    {
        if (!player.isColliding)
        {
            gameObject.transform.localPosition = Vector3.Lerp(gameObject.transform.localPosition, originalWeaponPosition, aimingSpeed * Time.deltaTime);
            gameObject.transform.localRotation = Quaternion.Lerp(gameObject.transform.localRotation, originalWeaponRotation, clippingSpeed * Time.deltaTime);
        }
        else
        {
            gameObject.transform.localPosition = Vector3.Lerp(gameObject.transform.localPosition, clipPreventionPosition, aimingSpeed * Time.deltaTime);
            gameObject.transform.localRotation = Quaternion.Lerp(gameObject.transform.localRotation, clipPreventionRotation, clippingSpeed * Time.deltaTime);
        }
    }
}