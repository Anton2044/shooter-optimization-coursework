using UnityEngine;
using System.Collections;
using Mirror;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine.UI;
using static UnityEngine.Rendering.DebugUI;

public class GranateScript : NetworkBehaviour
{
    [SerializeField] public PlayerScript localPlayer;
    [SyncVar] public bool isCollide = false;
    [SyncVar] public float explodeTimeCount = 1.5f;
    [SyncVar] public float explodeTimeCurrent = 0f;
    [SyncVar] public bool isAlreadyExplode = false;
    [SerializeField] public GameObject BloodRemains;
    public float maxEmission = 7f;  // Максимальное значение emission
    public float minEmission = 5f;  // Минимальное значение emission
    public float speed = 1f;       // Скорость мигания (изменения значений)

    public int maxCountOfGranates = 1;
    public Sprite icon;

    public Material granataMaterial;
    public GameObject explosionEffect;
    public float currentEmission;

    public float radius = 5f; // Радиус взрыва
    public float damage = 50f; // Базовый урон
    public float maxDamageDistance = 2f;
    public float minDamageDistance = 6f;

    public bool isAfterEffect = false;
    public bool isDamageAfterExplosion = true;
    public GameObject afterEffect;
    public bool goingUp = false; // Флаг направления изменения (вверх или вниз)
    public bool isReady = false; // Флаг направления изменения (вверх или вниз)
    public Color originalEmissionColor;
    public List<GameObject> effects;

    void Start()
    {
        // Получаем материал из Renderer компонента.  Убедитесь, что материал находится на первом слоте (index 0)
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null && renderer.materials.Length > 0)
        {
            granataMaterial = renderer.materials[0];
        }
        else
        {
            Debug.LogError("Не найден Renderer компонент или у него нет материалов!");
            enabled = false;
            return;
        }

        // Запоминаем оригинальный цвет Emission из материала
        originalEmissionColor = granataMaterial.GetColor("_EmissionColor");

        currentEmission = minEmission; // Начинаем с минимального значения
        granataMaterial.EnableKeyword("_EMISSION"); // Включаем Emission
        SetEmission(currentEmission);

        Invoke(nameof(ActivateEffects), 0.15f);
        //Invoke(nameof(Explode), 10.75f); // Взрываем гранату через 3 секунды
    }

    private void ActivateEffects()
    {
        foreach (var i in effects)
        {
            i.SetActive(true);
        }
        isReady = true;
    }

    void Update()
    {
        if (isReady)
        {
            // Линейное изменение emission
            if (goingUp)
            {
                currentEmission += speed * Time.deltaTime;
                if (currentEmission >= maxEmission)
                {
                    currentEmission = maxEmission;
                    goingUp = false;
                }
            }
            else
            {
                currentEmission -= speed * Time.deltaTime;
                if (currentEmission <= minEmission)
                {
                    currentEmission = minEmission;
                    goingUp = true;
                }
            }

            SetEmission(currentEmission);
        }

        if (isCollide)
        {
            explodeTimeCurrent += Time.deltaTime;
            if ((explodeTimeCurrent >= explodeTimeCount) && !isAlreadyExplode)
            {
                Explode();
                isAlreadyExplode = true;
            }
        }
        else
        {
            explodeTimeCurrent = 0f;
        }
    }


    void SetEmission(float emissionValue)
    {
        // Изменяем интенсивность Emission, сохраняя цвет
        Color finalEmissionColor = originalEmissionColor * Mathf.LinearToGammaSpace(emissionValue);
        granataMaterial.SetColor("_EmissionColor", finalEmissionColor);
    }


    [ServerCallback]
    void Explode()
    {
        // 1. Спавним эффект взрыва (только на сервере)
        GameObject explosion = Instantiate(explosionEffect, transform.position, Quaternion.identity);
        NetworkServer.Spawn(explosion);
        if (isAfterEffect)
        {
            GameObject afterEffect = Instantiate(this.afterEffect, transform.position, Quaternion.identity);
            NetworkServer.Spawn(afterEffect);
        }
        if (isDamageAfterExplosion)
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, radius);
            foreach (Collider collider in colliders)
            {
                // Попытка нанести урон игроку, если это игрок
                PlayerScript player = collider.gameObject.GetComponent<PlayerScript>();
                if (player != null && player != localPlayer && !player.death)
                {
                    // Рассчитываем урон в зависимости от расстояния
                    float distance = Vector3.Distance(transform.position, collider.transform.position);
                    float damageToApply = CalculateDamage(distance);
                    int adjustedDamage = Mathf.FloorToInt(damageToApply + 0.5f);
                    // Наносим урон игроку (вызываем RPC)
                    Debug.Log(player);
                    player.RpcDamageHP(adjustedDamage, gameObject.transform);
                    localPlayer.GetComponent<PlayerScript>().RpcAddEntry("Player_Damage", "ENEMY HIT", adjustedDamage);  // Отправляем инфу на клиент
                }

                // Теперь обрабатываем отбрасывание для ЛЮБОГО Rigidbody в радиусе
                Rigidbody rb = collider.GetComponent<Rigidbody>();
                Debug.Log(rb);

                // Если у коллайдера есть Rigidbody, толкаем его
                if (rb != null && rb.gameObject != gameObject) // Убеждаемся, что не толкаем сам снаряд
                {
                    // Рассчитываем направление от взрыва к Rigidbody
                    Vector3 explosionDirection = (collider.transform.position - transform.position).normalized;

                    float verticalMultiplayer = 0.4f;

                    Vector3 upwardsForce = Vector3.up * verticalMultiplayer;

                    Vector3 combinedForceDirection = (explosionDirection + upwardsForce).normalized;
                    // Применяем силу к Rigidbody для отбрасывания
                    rb.AddForce(combinedForceDirection * 65f, ForceMode.Impulse); // ForceMode.Impulse для мгновенного эффекта

                    /*if (rb.GetComponent<PlayerHitBox>())
                    {
                        if (rb.GetComponent<PlayerHitBox>().player != localPlayer && rb.GetComponent<PlayerHitBox>().isDis == true && rb.GetComponent<PlayerHitBox>().gameObject.transform.localScale.x != 0.001f)
                        {
                            //rb.GetComponent<PlayerHitBox>().Dismember();
                            Debug.Log("Dis");
                            GameObject spawnedObject = Instantiate(BloodRemains, rb.transform.position, Quaternion.identity);
                            NetworkServer.Spawn(spawnedObject);
                        }
                    }*/
                }
            }
        }
        StartCoroutine(DestroyGranateDelayed(0.01f));
    }

    IEnumerator DestroyGranateDelayed(float delay)
    {
        yield return new WaitForSeconds(delay);
        NetworkServer.Destroy(gameObject);
    }

    float CalculateDamage(float distance)
    {
        if (distance <= maxDamageDistance)
        {
            return damage; // Полный урон
        }
        else if (distance >= minDamageDistance)
        {
            return 0; // Урона нет
        }
        else
        {
            // Линейная интерполяция урона в зависимости от расстояния
            float normalizedDistance = Mathf.InverseLerp(maxDamageDistance, minDamageDistance, distance);
            return Mathf.Lerp(damage, 0, normalizedDistance);
        }
    }
    private void OnCollisionEnter(Collision collision)
    {
        isCollide = true;
    }

    private void OnCollisionExit(Collision collision)
    {
        //isCollide = false;
    }

}