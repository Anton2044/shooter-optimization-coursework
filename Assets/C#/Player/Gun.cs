using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Mirror;

using UnityEngine.Audio;
using System.Collections;

/// Thanks, Dave :)


public class Gun : NetworkBehaviour
{
    [Header("Core References")]
    public PlayerScript Player;
    public Camera fpsCam;
    public Unity.Cinemachine.CinemachineVirtualCamera fpsCamVirt;
    public Aiming aiming;
    public Transform attackPoint;   // ������ �������� ����
    public Transform BulletTarget;  // ���� ����� (���� ������������)
    public GameObject BoomTarget;   // ����� ��� ������ ������� ��������

    [Header("Weapon Configuration")]
    [SerializeField] bool isMainWeapon;
    [SerializeField] bool isSecondWeapon;

    [Header("Weapon Type Flags")]
    public bool isShotgun;
    public bool isGranateLauncher;
    public bool isRPG;
    public bool isC4;
    public bool isAction; // ������ ��������?
    public bool allowButtonHold; // �������������� �����

    [Header("Combat Stats")]
    public int Damage;
    public float timeBetweenShooting;
    public float speedModificator = 1f; // ������� �� �������� ����

    [Header("Ballistics")]
    public float shootForce;
    public float upwardForce;


    [Header("Ammo & Reloading")]
    public int bulletsLeft;  // ������� � ��������
    public int magazineSize;  // ������� � ��������
    public int totalBullets; // �����
    public float reloadTime;


    [Header("Spread Settings")]
    public float maxSpread;      // ������������ �������
    public float baseSpreadAdd = 0.1f; // ������� ��������� 1 �������
    public float burstResetTime = 0.5f; // ����� ������ �������
    public AnimationCurve spreadIncreaseCurve; // ������ ���������� ��������

    [Header("Recoil Reference")]
    public Recoil Recoil;
    public ProceduralRecoil proceduralRecoil;

    [Header("Prefabs & Mesh")]
    public GameObject bullet; // ������ ���� (������)
    public GameObject bulletfakeBulletLocal;  // ��� �������
    public GameObject bulletfakeBulletGlobal; // ��� ���������
    public GameObject BulletDown; // ������?
    public Mesh bulletMesh;
    public SkinnedMeshRenderer HandsMesh;

    [Header("Particles")]
    public ParticleSystem Boom; // ������� �������

    [Header("Animations")]
    public Animator animatorHands;
    public Animator animatorGun;

    [Header("UI Elements")]
    public Sprite weapon_part_1; // ������ ������ ������?
    public Sprite weapon_part_2;
    public Text CurrentAmmoText;
    public Text TotalAmmoText;


    [Header("Audio Sources")]
    public AudioSource StartSound;
    public AudioSource Shot;
    public AudioSource PartialReload;
    public AudioSource FullReload;
    public AudioSource PreReload;
    public AudioSource ExistReload;
    public AudioSource Switch;

    [Header("Audio Clips")]
    public List<AudioClip> shots;

    // ==========================================
    [Header("Runtime State (Debug Only)")]
    public float spread; // ������� �������
    public int shotsFiredInBurst = 0;
    public float lastFireTime;
    public bool readyToShoot;
    public bool reloading;
    public bool allowInvoke = true; // Bug fixing
    private void Start()
    {
        readyToShoot = true;

        if (isMainWeapon)
        {
            speedModificator = 1f;
        }

        if (isSecondWeapon)
        {
            speedModificator = 1f;
        }

        maxSpread = 0.035f;
        baseSpreadAdd = 0.01f;
        spreadIncreaseCurve = new AnimationCurve(
            new Keyframe(0f, 0f),      // 0 �������: ������ ��� (�����)
            new Keyframe(3f, 0.1f),    // 3 �������: ����� ����������� (�������� �������� �������)
            new Keyframe(5f, 0.4f),    // 5 �������: �������� �����
            new Keyframe(10f, 1f)      // 10 �������: ������������ ��������� ��������
        );
    }

    private void OnEnable()
    {
        readyToShoot = true;

        maxSpread = 0.035f;
        baseSpreadAdd = 0.01f;
        spreadIncreaseCurve = new AnimationCurve(
            new Keyframe(0f, 0f),      // 0 �������: ������ ��� (�����)
            new Keyframe(3f, 0.1f),    // 3 �������: ����� ����������� (�������� �������� �������)
            new Keyframe(5f, 0.4f),    // 5 �������: �������� �����
            new Keyframe(10f, 1f)      // 10 �������: ������������ ��������� ��������
        );
    }

    public void PlayRandomSound()
    {
        int randomIndex = 0;
        randomIndex = Random.Range(0, 6);
        if (bulletsLeft <= totalBullets / 4)
        {
            Shot.pitch = 0.9f;
        }
        else
        {
            Shot.pitch = 1;
        }

        // ����������� ��������� ���� AudioSource
        Shot.clip = shots[randomIndex];

        // ����������� ����
        Shot.PlayOneShot(shots[randomIndex]);
        // ��������� �������� ��� ��������������� ����� ������ � ���������
        CancelInvoke();
        Invoke("PlayCasingSound", 0.225f);
    }

    public void PlayRandomSoundGlobal()
    {
        int randomIndex = 0;
        randomIndex = Random.Range(0, 6);
        if (bulletsLeft <= totalBullets / 4)
        {
            Shot.pitch = 0.9f;
        }
        else
        {
            Shot.pitch = 1;
        }

        Shot.clip = shots[randomIndex];
        Shot.spatialBlend = 1;
        Shot.volume = 0.55f;
        // ����������� ����
        Shot.PlayOneShot(shots[randomIndex]);
        // ��������� �������� ��� ��������������� ����� ������ � ���������
        CancelInvoke();
        Invoke("PlayCasingSound", 0.225f);
    }

    // �������� ��� ��������������� ����� ������ � ���������
    private void PlayCasingSound()
    {
        Shot.PlayOneShot(shots[Random.Range(6, 8)]);
    }

    public void AmmoFull()
    {
        totalBullets = magazineSize * 3;
    }

    public Vector3 GetDirectionWithSpread()
    {
        Ray ray = fpsCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;

        Vector3 targetPoint;
        if (Physics.Raycast(ray, out hit, 2500f, ~LayerMask.GetMask("Invisible", "localPlayerLayer", "FakeBullet", "Bullet", "Player")))
        {
            targetPoint = hit.point;
        }
        else
        {
            targetPoint = ray.GetPoint(750f);
        }

        Vector3 directionWithoutSpread = targetPoint - BoomTarget.transform.position;
        float distance = directionWithoutSpread.magnitude;

        // ����������� ������� � ����������� �� ���������
        float distanceFactor = Mathf.Max(distance, 1f);
        float x = Random.Range(-spread * distanceFactor, spread * distanceFactor);
        float y = Random.Range(-spread * distanceFactor, spread * distanceFactor);

        // ������� ��� ���������������� ������� �� ���������
        Vector3 right = fpsCam.transform.right; // ������ "������" ������
        Vector3 up = fpsCam.transform.up;       // ������ "�����" ������

        Vector3 directionWithSpread = directionWithoutSpread + right * x + up * y;
        Debug.DrawRay(BoomTarget.transform.position, directionWithSpread, Color.red, 3f);
        return directionWithSpread;
    }

    public void BulletAdded()
    {
        // ���������, ������� �������� ����� ��� ������ �����������
        // int bulletsToLoad = Mathf.Min(currentWeapon.magazineSize - currentWeapon.bulletsLeft, currentWeapon.totalBullets);

        // ��������� ������� � �������
        bulletsLeft += 1;
        // �������� ����������� ������� �� ������ ����������
        //totalBullets -= 1;
        Player.bulletsLeft = bulletsLeft;
        Player.totalBullets = totalBullets;
        if (Player.bulletsLeft == totalBullets)
        {
            reloading = false;
            animatorHands.SetBool("Reload", false);
            animatorGun.SetBool("Reload", false);
        }
    }

    public int totalBulletsCount()
    {
        return totalBullets;
    }

    public void StartPlay()
    {
        StartSound.Play();
    }
    public void PartialReloadPlay()
    {
        PartialReload.spatialBlend = 1;
        PartialReload.maxDistance = 7;
        PartialReload.rolloffMode = AudioRolloffMode.Linear;
        PartialReload.Play();
    }
    public void FullReloadPlay()
    {
        FullReload.spatialBlend = 1;
        FullReload.maxDistance = 7;
        FullReload.rolloffMode = AudioRolloffMode.Linear;
        FullReload.Play();
    }
    public void PreReloadPlay()
    {
        PreReload.Play();
    }
    public void ExistngReloadPlay()
    {
        ExistReload.Play();
    }
}
