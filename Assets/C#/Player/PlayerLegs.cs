using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLegs : MonoBehaviour
{
    [SerializeField] public Transform player;

    private void Update()
    {
        UpdateLegsRotation();
    }

    private void UpdateLegsRotation()
    {
        Quaternion _rotation = transform.rotation;
        _rotation.eulerAngles = new Vector3(_rotation.eulerAngles.x, player.transform.rotation.eulerAngles.y, _rotation.eulerAngles.z);

        // Синхронизируем вращение на сервере
        CmdUpdateLegsRotation(_rotation);
    }

    private void CmdUpdateLegsRotation(Quaternion rotation)
    {
        transform.rotation = rotation; // Обновляем на сервере

        // Отправляем новое вращение клиентам
        RpcUpdateLegsRotation(rotation);
    }

    private void RpcUpdateLegsRotation(Quaternion rotation)
    {
        transform.rotation = rotation; // Обновляем на клиентах (кроме владельца)
    }
}
