using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class WeaponSway : NetworkBehaviour
{
    [Header("Position Sway")]
    public float amount;
    public float maxAmount;
    public float smoothAmount;

    [Header("Rotation Sway")]
    public float rotationAmount = 4f;
    public float maxRotationAmount = 10f;
    public float smoothRotation = 8f;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    void Start()
    {
        initialPosition = transform.localPosition;
        initialRotation = transform.localRotation;
    }

    void Update()
    {
        if (isLocalPlayer)
        {
            // Position Sway
            float movementX = -Input.GetAxis("Mouse X") * amount;
            float movementY = -Input.GetAxis("Mouse Y") * amount;
            movementX = Mathf.Clamp(movementX, -maxAmount, maxAmount);
            movementY = Mathf.Clamp(movementY, -maxAmount, maxAmount);

            Vector3 finalPosition = new Vector3(movementX, movementY, 0);
            transform.localPosition = Vector3.Lerp(transform.localPosition, finalPosition + initialPosition, Time.deltaTime * smoothAmount);

            // Rotation Sway
            float rotationX = -Input.GetAxis("Mouse Y") * rotationAmount;
            float rotationY = Input.GetAxis("Mouse X") * rotationAmount;
            rotationX = Mathf.Clamp(rotationX, -maxRotationAmount, maxRotationAmount);
            rotationY = Mathf.Clamp(rotationY, -maxRotationAmount, maxRotationAmount);

            Quaternion targetRotation = initialRotation * Quaternion.Euler(rotationX, rotationY, 0);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, Time.deltaTime * smoothRotation);
        }
    }
}
