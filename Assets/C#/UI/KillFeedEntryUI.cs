using UnityEngine;
using UnityEngine.UI;

public class KillFeedEntryUI : MonoBehaviour
{
    public Text KillerNameText;
    public Text VictimNameText;
    public Image WeaponImagePart1;
    public Image WeaponImagePart2;

    public void SetData(KillFeedEntry entry)
    {
        KillerNameText.text = entry.KillerName;
        KillerNameText.color = entry.KillerColor;
        VictimNameText.text = entry.VictimName;
        VictimNameText.color = entry.VictimColor;

        WeaponImagePart1.sprite = Resources.Load<GameObject>($"{entry.WeaponName}/{entry.WeaponName}_Local").GetComponent<GunComponent>().gun.weapon_part_1;
        WeaponImagePart2.sprite = Resources.Load<GameObject>($"{entry.WeaponName}/{entry.WeaponName}_Local").GetComponent<GunComponent>().gun.weapon_part_2;

        //WeaponImagePart1.sprite = Resources.Load<GameObject>($"{entry.WeaponName}_Local").GetComponent<GunComponent>().gun.weapon_part_1;
        //WeaponImagePart2.sprite = Resources.Load<GameObject>($"{entry.WeaponName}_Local").GetComponent<GunComponent>().gun.weapon_part_2;
    }
}