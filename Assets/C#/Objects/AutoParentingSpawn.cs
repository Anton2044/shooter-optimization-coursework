using UnityEngine;
using System.Collections;
using Mirror;

public class AutoParentingSpawn : NetworkBehaviour
{
    public Transform parent;

    [ClientRpc]
    private void SetParentOnServer()
    {
        if (parent != null)
        {
            transform.SetParent(parent);
            Debug.Log("Parent set on server: " + parent.name, gameObject);
        }
    }

    // Вызывается на клиенте после завершения спавна объекта
    public override void OnStartClient()
    {
        base.OnStartClient();

        // Для надежности, вызываем метод установки родителя и на сервере
        SetParentOnServer();

    }
}
