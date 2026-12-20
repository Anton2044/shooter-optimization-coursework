using System.Collections.Generic;
using Mirror;
using Mirror.Experimental;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class PlayerPerson : NetworkBehaviour
{
    [SerializeField] public PlayerScript player;
    [SerializeField] public bool isCompleteRagdoll;
    [SerializeField] public bool isCompleteCmdDrop;
    [SerializeField] public Transform BodySpine;
    [SerializeField] public Transform playerLegs;
    [SerializeField] public Transform orientation;
    [SerializeField] public Recoil recoil;
    [SerializeField] public Transform gunHolder;
    [SerializeField] public Animator SpineAnimator;
    [SerializeField] public GameObject metarig;

    [SerializeField] public List<GameObject> weaponsHolders;
    [SerializeField] public LookAtObject lookAtEnemyWhoKill;
    [SerializeField] public List<CapsuleCollider> ragdols_1;
    [SerializeField] public List<SphereCollider> ragdols_2;
    [SerializeField] public List<BoxCollider> ragdols_3;
    [SerializeField] public List<GameObject> mesh;
    [SerializeField] public List<Rigidbody> rigidbodies;
    [SerializeField] public List<Animator> animators;

    private void Update()
    {
        /*if (Input.GetKeyDown(KeyCode.I))
        {
            foreach (Animator i in animators)
            {
                i.enabled = false;
            }
            foreach (var i in ragdols_1)
            {
                i.isTrigger = false;
            }
            foreach (var i in ragdols_2)
            {
                i.isTrigger = false;
            }
            foreach (var i in ragdols_3)
            {
                i.isTrigger = false;
            }
            foreach (var i in rigidbodies)
            {
                i.isKinematic = false;
            }
            foreach (var i in rigidbodies)
            {
                //i.interpolation = RigidbodyInterpolation.Interpolate;
                //i.angularVelocity = Vector3.zero;
            }
        }*/
        if (!player.death && isLocalPlayer)
        {
            // Вращение только на клиенте-владельце
            Quaternion targetRotation = player.playerBodyCam.rotation;
            BodySpine.rotation = targetRotation;
            transform.rotation = Quaternion.Euler(0f, targetRotation.eulerAngles.y, 0f);
            BodySpine.rotation = targetRotation * recoil.virtCam.localRotation;
            // Синхронизация с сервером и остальными клиентами
            CmdUpdateRotation(targetRotation);
        }
    }

    [Command]
    private void CmdUpdateRotation(Quaternion bodyRotation)
    {
        // Обновление на сервере (не требуется, если сервер не занимается визуализацией)
        // BodySpine.rotation = bodyRotation;
        // transform.rotation = Quaternion.Euler(0f, bodyRotation.eulerAngles.y, 0f); 

        // Синхронизация с остальными клиентами (включая хост)
        RpcUpdateRotation(bodyRotation);
    }

    [ClientRpc]
    private void RpcUpdateRotation(Quaternion bodyRotation)
    {
        // Обновление на всех клиентах, кроме клиента-владельца
        if (!isLocalPlayer)
        {
            //RecoilHolder.transform.localRotation = recoil.virtCam.localRotation;
            BodySpine.rotation = bodyRotation;
            transform.rotation = Quaternion.Euler(0f, bodyRotation.eulerAngles.y, 0f);
            BodySpine.rotation = bodyRotation * recoil.virtCam.localRotation;
        }
    }

    [Command(requiresAuthority = false)]
    public void DeathCmd()
    {
        foreach (var i in rigidbodies)
        {
            i.isKinematic = false;
        }

        player.GetComponent<CharacterController>().enabled = false;

        foreach (Animator i in animators)
        {
            i.enabled = false;
        }
        lookAtEnemyWhoKill.enabled = true;
        lookAtEnemyWhoKill.targetObject = player.playerKiller.gameObject.transform;
        foreach (var i in weaponsHolders)
        {
            i.SetActive(false);
        }
        foreach (var i in ragdols_1)
        {
            i.isTrigger = false;
        }
        foreach (var i in ragdols_2)
        {
            i.isTrigger = false;
        }
        foreach (var i in ragdols_3)
        {
            i.isTrigger = false;
        }
        DeathClientRpc();
    }

    [ClientRpc]
    public void DeathClientRpc()
    {
        if (!isCompleteRagdoll)
        {
            foreach (var i in rigidbodies)
            {
                i.isKinematic = false;
            }
            player.GetComponent<CharacterController>().enabled = false;

            foreach (Animator i in animators)
            {
                i.enabled = false;
            }
            lookAtEnemyWhoKill.enabled = true;
            lookAtEnemyWhoKill.targetObject = player.playerKiller.gameObject.transform;
            foreach (var i in weaponsHolders)
            {
                i.SetActive(false);
            }
            foreach (var i in ragdols_1)
            {
                i.isTrigger = false;
            }
            foreach (var i in ragdols_2)
            {
                i.isTrigger = false;
            }
            foreach (var i in ragdols_3)
            {
                i.isTrigger = false;
            }
            isCompleteRagdoll = true;
        }
    }
    [Command(requiresAuthority = false)]
    public void Heal_dropSpawn()
    {
        if (!isCompleteCmdDrop)
        {
            //GameObject medkit_drop = Instantiate(Resources.Load<GameObject>("Medkit_drop/Medkit_drop"), player.drops_spawn.position, Quaternion.identity);
            GameObject medkit_drop = Instantiate(Resources.Load<GameObject>("Ammokit_drop/Ammokit_drop"), player.drops_spawn.position, Quaternion.identity);
            Rigidbody rb = medkit_drop.GetComponent<Rigidbody>();

            if (rb != null)
            {
                // НАСТРОЙКИ СИЛЫ
                float upForce = 6f;        // Сила подлета вверх
                float sideForce = 4f;      // Сила разлета в стороны

                // 1. Генерируем случайное направление в плоскости XZ (круг)
                Vector2 randomCircle = Random.insideUnitCircle.normalized; // Дает точку на окружности

                // 2. Собираем вектор: (Рандом X, Вверх, Рандом Z)
                Vector3 throwVector = new Vector3(randomCircle.x * sideForce, upForce, randomCircle.y * sideForce);

                // 3. Применяем импульс движения
                rb.AddForce(throwVector, ForceMode.Impulse);
            }
            NetworkServer.Spawn(medkit_drop);
            isCompleteCmdDrop = true;
        }
    }
}
