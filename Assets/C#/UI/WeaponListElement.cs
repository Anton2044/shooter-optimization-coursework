using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class WeaponListElement : MonoBehaviour
{
    public ClassSelection classSelection;
    public Image weaponIcon;
    public Text weaponName;
    public PlayerWeapon weapon;

    public void SetWeaponData(PlayerWeapon baseWeapon)
    {
        weapon = baseWeapon;
        weaponName.text = weapon.Weapon.Name;
        weaponIcon.sprite = Resources.Load<GunComponent>(weapon.Weapon.PrefabPath + "_Local").gun.weapon_part_1;
    }

    public void SetWeapon()
    {
        classSelection.SetWeapon(weapon);
    }
}
