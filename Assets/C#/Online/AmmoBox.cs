using UnityEngine;
using UnityEngine.UI;
using Mirror;
using System.Collections.Generic;

public class AmmoBox : NetworkBehaviour
{
    [SyncVar] public float interactDistance = 2f;
    [SerializeField] public PlayerScript localPlayer;
    public RawImage interactIcon;
    public GameObject details;
    public float distanceToPlayer;

    void Update()
    {
        CheckPlayerProximity();
    }

    [ClientRpc]
    void CheckPlayerProximity()
    {
        // Получаем объект игрока, который владеет этим объектом (на клиенте это будет локальный игрок)
        NetworkIdentity player = NetworkClient.connection.identity;

        if (player != null && player.GetComponent<PlayerScript>())
        {
            distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);
            PlayerScript playerScript = player.GetComponent<PlayerScript>();

            if (distanceToPlayer <= interactDistance && player.isLocalPlayer)
            {
                ShowInteractIcon();
                if (distanceToPlayer < 6)
                {
                    details.SetActive(true);
                    //  Переносим логику взаимодействия на сервер
                    if (playerScript.serverIsIteraction)
                    {
                        Debug.Log("5");
                        CmdPickupAmmo(player);  // Вызываем Command на сервере
                    }
                }
                else
                {
                    details.SetActive(false);
                }
            }
            else
            {
                HideInteractIcon();
            }
        }
    }

    void ShowInteractIcon()
    {
        if (interactIcon != null)
        {
            interactIcon.enabled = true;
            details.SetActive(true);
        }
    }

    void HideInteractIcon()
    {
        if (interactIcon != null)
        {
            interactIcon.enabled = false;
            details.SetActive(false);
        }
    }

    //  Command вызывается на клиенте, но выполняется на сервере.  Это нужно для надежного изменения состояния.
    [Command(requiresAuthority = false)]// Добавляем RequireOwnership = false
    void CmdPickupAmmo(NetworkIdentity player)
    {
        Debug.Log("0");
        PlayerScript playerScript = player.GetComponent<PlayerScript>();
        Debug.Log("1");
        if (playerScript != null)
        {
            Debug.Log("2");
            playerScript.AmmoFull();
           // playerScript.AmmoFullRpc();
            Debug.Log("3");
            RpcHideInteractIcon(); //  Вызываем Rpc для скрытия иконки на всех клиентах
            Debug.Log("4");
        }
    }

    [ClientRpc]
    void RpcHideInteractIcon()
    {
        HideInteractIcon();
    }
}
