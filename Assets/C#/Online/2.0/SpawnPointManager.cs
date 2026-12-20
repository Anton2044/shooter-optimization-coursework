using System.Collections.Generic;
using UnityEngine;

public class SpawnPointManager : MonoBehaviour
{
    public static SpawnPointManager Instance;

    [Header("Settings")]
    // Список всех точек на карте (пустышки)
    [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

    // Если игроков нет (первый вход), используем рандом
    [SerializeField] private bool useRandomIfEmpty = true;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Автоматически собираем точки, если они дети этого объекта
        if (spawnPoints.Count == 0)
        {
            foreach (Transform child in transform)
            {
                spawnPoints.Add(child);
            }
        }
    }

    public Transform GetSafeSpawnPoint()
    {
        if (spawnPoints.Count == 0)
        {
            Debug.LogError("SpawnPointManager: Нет точек спавна!");
            return transform;
        }

        PlayerScript[] activePlayers = FindObjectsOfType<PlayerScript>();

        // Если игроков нет (мы первые) - возвращаем случайную
        if (activePlayers.Length == 0)
        {
            return GetRandomSpawnPoint();
        }

        Transform bestPoint = null;
        float maxDistanceToNearestEnemy = -1f;

        // 2. Проходимся по каждой точке спавна
        foreach (Transform point in spawnPoints)
        {
            float minDistanceToEnemy = float.MaxValue;

            // 3. Для текущей точки ищем САМОГО БЛИЗКОГО к ней игрока
            foreach (PlayerScript player in activePlayers)
            {
                // Игнорируем мертвых (они не опасны)
                if (player.death) continue;

                float dist = Vector3.Distance(point.position, player.transform.position);

                if (dist < minDistanceToEnemy)
                {
                    minDistanceToEnemy = dist;
                }
            }

            // 4. Сравниваем: эта точка безопаснее, чем предыдущая лучшая?
            // "Безопаснее" значит, что ближайший враг находится дальше
            if (minDistanceToEnemy > maxDistanceToNearestEnemy)
            {
                maxDistanceToNearestEnemy = minDistanceToEnemy;
                bestPoint = point;
            }
        }

        // Возвращаем лучшую, или рандомную, если что-то пошло не так
        return bestPoint != null ? bestPoint : GetRandomSpawnPoint();
    }

    public Transform GetRandomSpawnPoint()
    {
        if (spawnPoints.Count == 0) return transform;
        return spawnPoints[Random.Range(0, spawnPoints.Count)];
    }

    // --- ВИЗУАЛИЗАЦИЯ В РЕДАКТОРЕ ---
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        foreach (Transform point in spawnPoints)
        {
            if (point != null)
            {
                Gizmos.DrawWireSphere(point.position, 0.5f);
                Gizmos.DrawLine(point.position, point.position + Vector3.up * 2);
            }
        }

        // Рисуем линии, если точки дети объекта
        if (transform.childCount > 0)
        {
            foreach (Transform child in transform)
            {
                Gizmos.DrawLine(transform.position, child.position);
            }
        }
    }
}