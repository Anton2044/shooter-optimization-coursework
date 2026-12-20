using UnityEngine;

public class WallRun : MonoBehaviour
{
    [SerializeField] Transform orientation;

    [SerializeField] float wallDistance = 0.5f;
    [SerializeField] float minimumJumpHeidht = 1.5f;
    [SerializeField] private float wallRunJumpForce;
    [SerializeField] Camera cam;

    public float camTilt;
    public float camTiltTime;
    public float tilt { get; private set; }

    bool wallLeft = false;
    bool wallRigth = false;

    private Rigidbody rb;

    RaycastHit LeftWallHit;
    RaycastHit RightWallHit;

    bool CanWallRun()
    {
        return !Physics.Raycast(transform.position, Vector3.down, minimumJumpHeidht);
    }

    void CheckWall()
    {
        wallLeft = Physics.Raycast(transform.position, -orientation.right, out LeftWallHit, wallDistance);
        wallRigth = Physics.Raycast(transform.position, orientation.right, out RightWallHit, wallDistance);
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        CheckWall();

        if (CanWallRun())
        {
            if (wallLeft)
            {
                StartWallRun();
            }
            else if (wallRigth)
            {
                StartWallRun();
            }

            else
            {
                StopWallRun();
            }
        }
    }

    void StartWallRun()
    {
        rb.useGravity = false;

        rb.AddForce(Vector3.down * 1f, ForceMode.Force);

        if (wallLeft)
        {
            tilt = Mathf.Lerp(tilt, -camTilt, camTiltTime * Time.deltaTime);
            cam.transform.rotation = Quaternion.Euler(0, 180, tilt);
        }

        else if (wallRigth)
        {
            tilt = Mathf.Lerp(tilt, camTilt, camTiltTime * Time.deltaTime);
            cam.transform.rotation = Quaternion.Euler(0, 180, tilt);
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (wallLeft)
            {
                Vector3 wallRunJumpDirection = transform.up + LeftWallHit.normal;
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
                rb.AddForce(wallRunJumpDirection * wallRunJumpForce * 100, ForceMode.Force);
            }

            if (wallRigth)
            {
                Vector3 wallRunJumpDirection = transform.up + RightWallHit.normal;
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
                rb.AddForce(wallRunJumpDirection * wallRunJumpForce * 100, ForceMode.Force);
            }
        }
    }

    void StopWallRun()
    {
        rb.useGravity = true;
        tilt = Mathf.Lerp(tilt, 0, camTiltTime * Time.deltaTime);
    }

}