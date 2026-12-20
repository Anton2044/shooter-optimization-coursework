using UnityEngine;
using UnityEngine.UI;

public class FeedEntryUI : MonoBehaviour
{
    public Text DescriptionText;
    public Text AmountText;
    public Animator mainAnimator;
    public Animator countAnimator;

    public void SetData(LocalFeedEntry entry)
    {
        DescriptionText.text = entry.Title;
        AmountText.text = entry.Amount.ToString();
    }
}
