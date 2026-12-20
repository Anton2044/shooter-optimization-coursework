using Mirror;
using Mirror.Examples.Benchmark;
using UnityEngine;

public class JumpPad : NetworkBehaviour
{
    [Header("Settings")]
    public float jumpHeight = 10f; // На какую высоту подкинет (в метрах)

    [Header("Effects")]
    public AudioSource audioSource;
    public AudioClip jumpSound;
    public ParticleSystem jumpVFX;

    private void OnTriggerEnter(Collider other)
    {
        PlayerScript player = other.GetComponent<PlayerScript>();

        if (player != null)
        {
            player.LaunchPlayer(jumpHeight);
            player.StopSlide();
            if (player.mainWeaponAnimator.activeInHierarchy)
            {
                player.mainWeaponAnimator.GetComponent<Animator>().SetBool("Fly", false);
                player.mainWeaponAnimator.GetComponent<Animator>().SetBool("Fly", true);
            }

            // Для второго оружия
            if (player.secondWeaponAnimator.activeInHierarchy)
            {
                player.secondWeaponAnimator.GetComponent<Animator>().SetBool("Fly", false);
                player.secondWeaponAnimator.GetComponent<Animator>().SetBool("Fly", true);
            }

            // Для гаджета
            if (player.classGadgetAnimator.activeInHierarchy)
            {
                player.classGadgetAnimator.GetComponent<Animator>().SetBool("Fly", false);
                player.classGadgetAnimator.GetComponent<Animator>().SetBool("Fly", true);
            }

            if (audioSource && jumpSound) audioSource.PlayOneShot(jumpSound);
            Instantiate(jumpVFX, player.legs_effects_targer.transform.position, player.legs_effects_targer.transform.rotation);
        }
    }
}