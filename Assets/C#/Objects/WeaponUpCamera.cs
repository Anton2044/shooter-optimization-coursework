using UnityEngine;

public class WeaponUpCamera : MonoBehaviour
{
    void Update()
    {
        Debug.DrawRay(transform.position, transform.forward * 100, Color.red);
        Ray ray = new Ray(transform.position, transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            Debug.Log("sas");
            if (hit.distance < 3 && hit.collider.tag == "WeaponUp" && Input.GetKeyDown(KeyCode.E))
            {
                hit.collider.gameObject.GetComponent<WeaponUp>().ChangeWeapon();
            }
        }
    }
}
