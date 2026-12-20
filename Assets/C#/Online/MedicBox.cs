using UnityEngine;
using UnityEngine.UI;
using Mirror;
using System.Collections.Generic;

public class MedicBox : NetworkBehaviour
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

    void CheckPlayerProximity()
    {
        // Получаем объект игрока, который владеет этим объектом (на клиенте это будет локальный игрок)
        NetworkIdentity player = NetworkClient.connection.identity;

        if (player != null && player.GetComponent<PlayerScript>())
        {
            distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);
            PlayerScript playerScript = player.GetComponent<PlayerScript>();

            if (distanceToPlayer <= interactDistance && playerScript.isNeedToBandages && player.isLocalPlayer)
            {
                ShowInteractIcon();
                if (distanceToPlayer < 6)
                {
                    details.SetActive(true);
                    if (playerScript.serverIsIteraction && !playerScript.isHealing)
                    {
                        CmdPickupBandageOn(player);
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

    [Command(requiresAuthority = false)]// Добавляем RequireOwnership = false
    private void CmdPickupBandageOn(NetworkIdentity player)
    {
        // Получаем компонент PlayerScript у переданного игрока
        PlayerScript playerScript = player.GetComponent<PlayerScript>();

        if (playerScript != null)
        {
            playerScript.BandagesFull();
            RpcHideInteractIcon(); //  Вызываем Rpc для скрытия иконки на всех клиентах
        }
    }

    [ClientRpc]
    void RpcHideInteractIcon()
    {
        HideInteractIcon();
    }
}