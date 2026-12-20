using UnityEngine;
using UnityEngine.UI;

public class UIWeaponHolder : MonoBehaviour
{
    [SerializeField] public Image weapon_part_1;
    [SerializeField] public Image weapon_part_2;
    [SerializeField] public RawImage weaponSpace;
    [SerializeField] public RawImage number;
    [SerializeField] public Text numberText; 
    [SerializeField] public Text totalPatrons; 
    [SerializeField] public Color blackFull;
    [SerializeField] public Color blackTransparent;
    [SerializeField] public Color whiteFull; 
    [SerializeField] public Color whiteTransparent; 

    public void HolderPressed() 
    {
        weapon_part_1.color = blackFull;
        weapon_part_2.color = whiteFull;
        weaponSpace.color = whiteTransparent;
        number.color = blackFull;
        numberText.color = whiteFull;
        totalPatrons.color = blackFull;
    }
    public void HolderUnpressed()
    {
        weapon_part_1.color = whiteFull;
        weapon_part_2.color = blackFull;
        weaponSpace.color = blackTransparent;
        number.color = whiteFull;
        numberText.color = blackFull;
        totalPatrons.color = whiteFull;
    }
}
