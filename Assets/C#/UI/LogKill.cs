using UnityEngine;
using UnityEngine.UI;

public class LogKill : MonoBehaviour
{
    [SerializeField] public Text killedPlayer;
    [SerializeField] public Animator animator;

    public void Invoke(string name)
    {
        killedPlayer.text = name;
        animator.SetTrigger("Invoke");
    }
}
