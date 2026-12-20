using UnityEngine;

public class GraplinGun : MonoBehaviour
{
    private LineRenderer lr;
    private Vector3 grapplePoint;
    public PlayerScript PlayerScript;
    public LayerMask whatIsGrappleable;
    public Transform gunTip, camera, player;
    private float maxDistance = 200f;
    private SpringJoint joint;
    private bool isMain, isSecond;
    [SerializeField] public AudioSource grapStartSound;
    [SerializeField] public bool isGrap;
    [SerializeField] public GameObject MainWeapon;
    [SerializeField] public GameObject SecondWeapon;
    [SerializeField] public GameObject Player;
    [SerializeField] public GameObject Hand;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            StartGrapple();
        }
        if(isGrap && Input.GetKey(KeyCode.E))
        {

            Vector3 lowestPoint = new Vector3(transform.position.x, transform.position.y - 1f, transform.position.z);

            float grapplePointRelativeYPos = grapplePoint.y - lowestPoint.y;
            float highestPointOnArc = grapplePointRelativeYPos;

            StopGrapple();
        }
        else if (Input.GetMouseButtonUp(1))
        {
            StopGrapple();
            if (Input.GetKey(KeyCode.LeftShift))
            {
                player.GetComponent<Rigidbody>().AddRelativeForce(0, 4000, 0);
            }
        }
    }

    //Called after Update
    void LateUpdate()
    {
        DrawRope();
    }

    /// <summary>
    /// Call whenever we want to start a grapple
    /// </summary>
    void StartGrapple()
    {
        RaycastHit hit;
        if (Physics.SphereCast(camera.position, 4f ,camera.forward, out hit, maxDistance, whatIsGrappleable))
        {
            Hand.SetActive(true);
            Hand.GetComponent<Animator>().SetTrigger("Start");
            Hand.GetComponent<Animator>().SetBool("Now", true);
            if (MainWeapon.activeSelf == true)
            {
                MainWeapon.SetActive(false);
                isMain = true;
                isSecond = false;
            }
            if (SecondWeapon.activeSelf == true)
            {
                SecondWeapon.SetActive(false);
                isSecond = true;
                isMain = false;
            }
            SecondWeapon.SetActive(false);
            isGrap = true;
            grapStartSound.Play();
            grapplePoint = hit.point;
            joint = player.gameObject.AddComponent<SpringJoint>();
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = grapplePoint;

            float distanceFromPoint = Vector3.Distance(player.position, grapplePoint);

            //The distance grapple will try to keep from grapple point. 
            joint.maxDistance = distanceFromPoint * 0.8f;
            joint.minDistance = distanceFromPoint * 0.25f;

            //Adjust these values to fit your game.
            joint.spring = 4.5f;
            joint.damper = 7f;
            joint.massScale = 4.5f;

            lr.positionCount = 2;
            currentGrapplePosition = gunTip.position;
        }

    }


    void StopGrapple()
    {
        if (Hand.GetComponent<Animator>().GetBool("Now"))
        {
            Hand.GetComponent<Animator>().SetTrigger("End");
            Hand.GetComponent<Animator>().SetBool("Now", false);
        }
        isGrap = false;
        lr.positionCount = 0;
        Destroy(joint);
        if (isMain)
        {
            MainWeapon.SetActive(true);
        }
        if (isSecond)
        {
            SecondWeapon.SetActive(true);
        }
    }

    private Vector3 currentGrapplePosition;

    void DrawRope()
    {
        //If not grappling, don't draw rope
        if (!joint) return;

        currentGrapplePosition = Vector3.Lerp(currentGrapplePosition, grapplePoint, Time.deltaTime * 8f);

        lr.SetPosition(0, gunTip.position);
        lr.SetPosition(1, currentGrapplePosition);
    }

    public bool IsGrappling()
    {
        return joint != null;
    }

    public Vector3 GetGrapplePoint()
    {
        return grapplePoint;
    }
} 