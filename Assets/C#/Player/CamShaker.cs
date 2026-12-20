using UnityEngine;
using EZCameraShake;

public class CamShaker : MonoBehaviour
{
    public void Update()
    {
        if (Input.GetKeyDown(KeyCode.K))
        {
            ShakeShot();
        }
    }
    public void ShakeShot()
    {
        CameraShaker.Instance.ShakeOnce(0.5f, 0.5f, 0.1f, 0.15f);
    }
}
