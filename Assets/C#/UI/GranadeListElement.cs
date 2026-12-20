using UnityEngine;
using UnityEngine.UI;

public class GranadeListElement : MonoBehaviour
{
    public ClassSelection classSelection;
    public Image granadeIcon;
    public Text granadeName;
    public PlayerGranate granade;


    public void SetGranadeData(PlayerGranate baseGranade)
    {
        granade = baseGranade;
        granadeName.text = baseGranade.Granate.Name;
        granadeIcon.sprite = Resources.Load<GranateScript>(baseGranade.Granate.PrefabPath + "_Local").icon;
    }
    public void SetGranade()
    {
        classSelection.SetGranade(granade);
    }
}
