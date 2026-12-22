using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class VFXPool : NetworkBehaviour
{
    public static VFXPool Instance { get; private set; }

    [Header("Prefabs (без NetworkIdentity!)")]
    [SerializeField] private GameObject defaultHitEffectPrefab;
    [SerializeField] private GameObject wallHoleDecalPrefab;
    [SerializeField] private GameObject[] specialDecalPrefabs; // Опционально под типы поверхностей

    [Header("Pool Limits")]
    [SerializeField] private int maxParticles = 30;
    [SerializeField] private int maxDecals = 60;

    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();
    private readonly Dictionary<GameObject, int> createdCounts = new Dictionary<GameObject, int>();
    private Transform poolRoot;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        poolRoot = new GameObject("VFXPool_Container").transform;
        poolRoot.SetParent(transform);
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        // Прогрев самых частых эффектов при подключении (убирает фриз на первом выстреле)
        Prewarm(defaultHitEffectPrefab, 15);
        Prewarm(wallHoleDecalPrefab, 30);
    }

    private void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null) return;
        if (!pools.TryGetValue(prefab, out var queue))
        {
            queue = new Queue<GameObject>(count);
            pools[prefab] = queue;
            createdCounts[prefab] = 0;
        }

        for (int i = 0; i < count; i++)
        {
            GameObject obj = Instantiate(prefab, poolRoot);
            obj.SetActive(false);
            queue.Enqueue(obj);
            createdCounts[prefab]++;
        }
    }

    // Вызывается сервером (передаём всего 1 байт типа эффекта вместо спавна NetworkIdentity!)
    [ClientRpc(channel = Channels.Unreliable)]
    public void RpcSpawnVFX(Vector3 point, Quaternion rotation, byte effectType, int specialIndex)
    {
        GameObject prefab = null;
        int limit = maxDecals;

        if (effectType == 0)
        {
            prefab = defaultHitEffectPrefab;
            limit = maxParticles;
        }
        else if (effectType == 1)
        {
            prefab = wallHoleDecalPrefab;
            limit = maxDecals;
        }
        else if (effectType == 2 && specialDecalPrefabs != null && specialIndex >= 0 && specialIndex < specialDecalPrefabs.Length)
        {
            prefab = specialDecalPrefabs[specialIndex];
            limit = maxDecals;
        }

        SpawnLocal(prefab, point, rotation, limit);
    }

    public GameObject SpawnLocal(GameObject prefab, Vector3 position, Quaternion rotation, int maxLimit)
    {
        if (prefab == null) return null;

        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>(maxLimit);
            pools[prefab] = queue;
            createdCounts[prefab] = 0;
        }

        GameObject instance;

        // Если в начале очереди выключенный объект ИЛИ достигнут лимит (кольцевое вытеснение старой декали)
        if (queue.Count > 0 && (!queue.Peek().activeSelf || createdCounts[prefab] >= maxLimit))
        {
            instance = queue.Dequeue();
            instance.SetActive(false); // Сбрасываем ParticleSystem перед повторным запуском
        }
        else
        {
            instance = Instantiate(prefab, poolRoot);
            createdCounts[prefab]++;
        }

        instance.transform.SetPositionAndRotation(position, rotation);
        instance.SetActive(true);
        queue.Enqueue(instance);

        return instance;
    }
}