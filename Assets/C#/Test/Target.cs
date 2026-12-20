using UnityEngine;

public class Target : MonoBehaviour
{
    public int hp;
    public Animator animator_target;
    public AudioSource push_down_sound;
    public AudioSource reload_sound;

    public void Push_Down()
    {
        animator_target.SetTrigger("Push_Down");
        push_down_sound.Play();
    }

    public void Reload()
    {
        hp = 100;
        animator_target.SetTrigger("Reload");
        reload_sound.Play();
    }
}
