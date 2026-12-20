using Mirror;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SpawnPointTarget : NetworkBehaviour
{
    public Canvas canvas;
    public CanvasGroup canvasGroup;
    [SyncVar] public int teamIndex;
    public RawImage selectedRing;
    public RawImage rimImage;
    public Image sectorFiller;
    public GameObject spawnTarget;
    public AudioSource click_sound;
    public List<AudioClip> clipList;
    void Update()
    {
        NetworkIdentity player = NetworkClient.connection.identity;
        canvas.worldCamera = player.GetComponent<PlayerSpawner>().camera;
        if (player.isLocalPlayer)
        {
            canvasGroup.alpha = 1f;
        }
        else
        {
            canvasGroup.alpha = 0f;
        }
        if (player.GetComponent<PlayerSpawner>().classSelection.classData.teamIndex == teamIndex || teamIndex == 2)
        {
            canvasGroup.interactable = true;
            sectorFiller.color = new Color(0.2f, 0.2f, 1f, 0.7f);
            rimImage.enabled = true;
        }
        else if (teamIndex == 3)
        {
            canvasGroup.interactable = false;
            sectorFiller.color = new Color(0.4f, 0.4f, 0.4f, 0.7f);
            rimImage.enabled = false;
        }
        else
        {
            canvasGroup.interactable = false;
            sectorFiller.color = new Color(0.9f, 0.0f, 0.0f, 0.7f);
            rimImage.enabled = false;
        }
        Transform playerCamera = player.GetComponent<PlayerSpawner>().camera.transform;

        // Получаем текущий поворот canvas
        Quaternion currentRotation = rimImage.transform.rotation;

        // Вычисляем поворот, смотрящий на камеру только по оси X
        Quaternion targetRotation = Quaternion.LookRotation(playerCamera.position - rimImage.transform.position);
        targetRotation.y = 0;
        targetRotation.z = 0;

        // Применяем поворот по оси X, сохраняя остальные оси
        rimImage.transform.rotation = Quaternion.Euler(targetRotation.eulerAngles.x, currentRotation.eulerAngles.y, currentRotation.eulerAngles.z);
    }
    //[Command(requiresAuthority = false)]
    public void SetSpawnPoint()
    {
        NetworkIdentity player = NetworkClient.connection.identity;
        if (player.isLocalPlayer)
        {
            if (player.GetComponent<PlayerSpawner>().spawnPoint == null)
            {
                player.GetComponent<PlayerSpawner>().spawnPoint = this;
                click_sound.PlayOneShot(clipList[0]);
                if (player.isLocalPlayer)
                {
                    click_sound.PlayOneShot(clipList[0]);
                }
                //selectedRing.color = Color.blue;
                selectedRing.GetComponent<Animator>().SetTrigger("Select");
                SetSpawnPointСmd(player);
            }
            if (player.GetComponent<PlayerSpawner>().spawnPoint != this)
            {
                player.GetComponent<PlayerSpawner>().spawnPoint.selectedRing.GetComponent<Animator>().SetTrigger("Disable");
                player.GetComponent<PlayerSpawner>().spawnPoint = this;
                click_sound.PlayOneShot(clipList[0]);
                if (player.isLocalPlayer)
                {
                    click_sound.PlayOneShot(clipList[0]);
                }
                //selectedRing.color = Color.blue;
                selectedRing.GetComponent<Animator>().SetTrigger("Select");
                SetSpawnPointСmd(player);
            }
        }
        //SetSpawnPointRpc();
    }

    [Command(requiresAuthority = false)]
    void SetSpawnPointСmd(NetworkIdentity player)
    {
        player.GetComponent<PlayerSpawner>().spawnPoint = this;
    }

    [ClientRpc]
    public void SetSpawnPointRpc()
    {
        NetworkIdentity player = NetworkClient.connection.identity;
        if (player.isLocalPlayer)
        {
            if (player.GetComponent<PlayerSpawner>().spawnPoint == null)
            {
                player.GetComponent<PlayerSpawner>().spawnPoint = this;
                click_sound.PlayOneShot(clipList[0]);
                if (player.isLocalPlayer)
                {
                    click_sound.PlayOneShot(clipList[0]);
                }
                //selectedRing.color = Color.blue;
                selectedRing.GetComponent<Animator>().SetTrigger("Select");
            }
            if (player.GetComponent<PlayerSpawner>().spawnPoint != this)
            {
                player.GetComponent<PlayerSpawner>().spawnPoint.selectedRing.GetComponent<Animator>().SetTrigger("Disable");
                player.GetComponent<PlayerSpawner>().spawnPoint = this;
                click_sound.PlayOneShot(clipList[0]);
                if (player.isLocalPlayer)
                {
                    click_sound.PlayOneShot(clipList[0]);
                }
                //selectedRing.color = Color.blue;
                selectedRing.GetComponent<Animator>().SetTrigger("Select");
            }
        }
    }
}
