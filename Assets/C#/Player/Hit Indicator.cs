using System.Collections;
using UnityEngine;

public class HitIndicator : MonoBehaviour
{
    [SerializeField] Transform source;
    [SerializeField] GameObject dmgIndicator;
    [SerializeField] PlayerController playerController;
    // Update is called once per frame
    void Update()
    {
        Vector3 direction = transform.position - source.position;
        Quaternion sourceRoot = Quaternion.LookRotation(direction);
        sourceRoot.z = -sourceRoot.y;
        sourceRoot.x = sourceRoot.y = 0;

        //Vector3 northDirection = new Vector3(0, 0, playerController.ori)
    }
}
