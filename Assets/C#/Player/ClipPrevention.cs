using UnityEngine;

public class ClipPrevention : MonoBehaviour
{
    public Transform clipProjector;
    public float checkDistance;
    public Vector3 newDirection;

    public float lerpPos;
    RaycastHit hit;

    
    void Update()
    {
        if (Physics.Raycast(clipProjector.position, clipProjector.forward, out hit, checkDistance))
        {
            lerpPos = 1 - (hit.distance / checkDistance);
        }
        else
        {
            lerpPos = 0;
        }

        Mathf.Clamp01(lerpPos);
        if (lerpPos > 0.5f)
        {
                transform.rotation =
        Quaternion.Lerp(
        Quaternion.Euler(Vector3.zero),
        Quaternion.Euler(newDirection),
        lerpPos);
        }
    }
}
