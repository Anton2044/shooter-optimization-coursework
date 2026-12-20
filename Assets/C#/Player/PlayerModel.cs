using UnityEngine;
using Mirror;

public class PlayerModel : NetworkBehaviour
{
    [SerializeField] public SkinnedMeshRenderer body;
    [SerializeField] public SkinnedMeshRenderer hands;
}
