using UnityEngine;
using UnityEngine.UI;
using Mirror;

public class ScrollBarHp : NetworkBehaviour
{
    public Color colorMain;
    public Color colorHeal;
    public Image handle;
    public void switchColorHeal()
    {
        handle.color = colorHeal;
    }

    public void switchColorMain()
    {
        handle.color = colorMain;
    }
}
