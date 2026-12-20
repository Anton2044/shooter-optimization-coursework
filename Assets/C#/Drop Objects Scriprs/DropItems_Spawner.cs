using UnityEngine;
using Mirror;

public class DropItems_Spawner : NetworkBehaviour
{
    public GameObject dropItem;
    public GameObject CurrentdropItem;
    public Transform spawnTarget;
    [SyncVar(hook = nameof(ResetParameters))] bool Instantiated;

    [SyncVar] public float spawnPeriodTime;
    [SyncVar] public float currentPeriodTime;

    [ServerCallback]
    void Update()
    {
        currentPeriodTime -= Time.deltaTime;
        if (CurrentdropItem == null && currentPeriodTime < 0)
        {
            if (Instantiated == false)
            {
                GameObject newDropItem = Instantiate(dropItem, spawnTarget.position, Quaternion.identity);
                NetworkServer.Spawn(newDropItem);
                Instantiated = true;
                CurrentdropItem = newDropItem;
            }
            else
            {
                currentPeriodTime = spawnPeriodTime;
                Instantiated = false;
            }
        }
    }

    private void ResetParameters(bool oldValue, bool newValue)
    {
        if (newValue == false)
        {
            //currentPeriodTime = spawnPeriodTime;
        }
    }
}
