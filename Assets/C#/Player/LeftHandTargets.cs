using Mirror;
using UnityEngine;

public class LeftHandTargets : MonoBehaviour
{
    [SerializeField] PlayerScript Player;
    [SerializeField] public bool isGunTargetArmsLeft = true;
    [SerializeField] public Transform leftTargetWeapon;
    [SerializeField] public Transform leftHintWeapon;

    public void LeftGunTargetArmsEnable()
    {
        isGunTargetArmsLeft = true;
    }

    public void LeftGunTargetArmsDisable()
    {
        isGunTargetArmsLeft = false;
        Player.currentWeapon.GetComponent<Animator>().SetTrigger("Existing");
        gameObject.SetActive(false);
    }

}
