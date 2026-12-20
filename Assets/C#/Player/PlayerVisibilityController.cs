using UnityEngine;
using Mirror;

public class PlayerVisibilityController : NetworkBehaviour
{
    [SerializeField] private string invisibleLayerName = "Invisible"; 
    [SerializeField] public PlayerScript player;
    [SyncVar] public int invisibleLayer;

    public override void OnStartServer()
    {
        invisibleLayer = LayerMask.NameToLayer(invisibleLayerName);
        if (invisibleLayer == -1)
        {
            //Debug.LogError("Layer "" + invisibleLayerName + "" not found!");
        }
    }

    public override void OnStartLocalPlayer()
    {

        // Выполняется только для владельца (и Хоста, и Клиента)
        HideVisualsLocally();
    }

    private void HideVisualsLocally()
    {
        // 1. Ищем все рендереры (тело, руки, броня)
        Renderer[] renderers = player.playerPerson.GetComponentsInChildren<Renderer>();

        foreach (var r in renderers)
        {
            // ВАЖНО: Мы не меняем слой! Мы меняем режим тени.
            // ShadowsOnly = Модель невидима, но тень отбрасывает.
            // Это решает проблему "камера внутри головы" и выглядит круто (тень есть).
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        // Если нужно скрыть прям полностью (без тени), используй: r.enabled = false; 
        // Но тогда и другие игроки не увидят тень, если это SyncVar... стоп.
        // MeshRenderer.shadowCastingMode НЕ синхронизируется по сети. 
        // Это изменение будет работать ТОЛЬКО локально у тебя.
        // Другие игроки будут видеть тебя нормально.
    }

    public override void OnStartClient()
    {
        if (!isLocalPlayer && invisibleLayer != -1)
        {
            SetLayerRecursively(player.playerBodyCam.gameObject, invisibleLayer);
            //Debug.Log("Global");
        }
    }

    void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;

        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}