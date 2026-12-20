using UnityEngine;
using EZCameraShake;
using Mirror;

public class Recoil : NetworkBehaviour
{
    private Vector3 currentRotation;

    [SerializeField] private float recoilX;
    [SerializeField] private float recoilY;
    [SerializeField] private float recoilZ;

    [SerializeField] private float snappness;
    [SerializeField] private float returnSpeed;
    [SerializeField] public Transform virtCam;
    [SyncVar] private Vector3 targetRotationSync = Vector3.zero;
    Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        targetRotationSync = Vector3.Lerp(targetRotationSync, Vector3.zero, returnSpeed * Time.deltaTime);
        currentRotation = Vector3.Slerp(currentRotation, targetRotationSync, snappness * Time.deltaTime);
        virtCam.transform.localRotation = Quaternion.Euler(currentRotation);
    }

    public void RecoilFire()
    {
        if (isServer)
        {
            targetRotationSync += new Vector3(recoilX, Random.RandomRange(-recoilY, recoilY), Random.RandomRange(-recoilZ, recoilZ));
        }
    }

    public void RunYes()
    {
        animator.SetBool("Run", true);
    }
    public void RunNo()
    {
        animator.SetBool("Run", false);
    }
}
