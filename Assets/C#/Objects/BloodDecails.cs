using UnityEngine;
using Mirror;
using System.Collections.Generic;
using UnityEngine.ProBuilder;
using UnityEngine.UIElements;

public class BloodDecails : NetworkBehaviour
{
    public List<GameObject> decalPrefabs; // Префаб декали

    private void OnParticleCollision(GameObject other)
    {
        if (other.layer != 26 && other.layer != 25 && other.layer != 13 && other.layer != 11 && other.layer != 28)
        {
            // Получаем информацию о столкновении
            ParticleCollisionEvent[] collisionEvents = new ParticleCollisionEvent[ParticlePhysicsExtensions.GetSafeCollisionEventSize(GetComponent<ParticleSystem>())];
            int collisionCount = GetComponent<ParticleSystem>().GetCollisionEvents(other, collisionEvents);

            // Обрабатываем каждое столкновение
            for (int i = 0; i < collisionCount; i++)
            {
                ParticleCollisionEvent collisionEvent = collisionEvents[i];
                Vector3 collisionPoint = collisionEvent.intersection;
                Vector3 normal = collisionEvent.normal;

                // Создаем декаль
                if (i % 10 == 0)
                {
                    SpawnDecal(collisionPoint, normal);
                }
            }
        }
    }

    [ServerCallback]
    private void CmdSpawnDecal(Vector3 position, Vector3 normal, Transform parent)
    {
        // Получаем вектор "вправо" от декали
        Vector3 projectedRight = Vector3.ProjectOnPlane(transform.right, normal).normalized;

        // Рассчитываем ориентацию декали
        Quaternion decalRotation = Quaternion.LookRotation(-normal, projectedRight);

        decalRotation *= Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        GameObject spawnedObject = Instantiate(decalPrefabs[Random.Range(0, 3)], position, decalRotation, parent);
        spawnedObject.transform.SetParent(parent);
    }

    [ServerCallback]
    private void SpawnDecal(Vector3 position, Vector3 normal)
    {
        // Получаем вектор "вправо" от декали
        Vector3 projectedRight = Vector3.ProjectOnPlane(transform.right, normal).normalized;

        // Рассчитываем ориентацию декали
        Quaternion decalRotation = Quaternion.LookRotation(-normal, projectedRight);

        decalRotation *= Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        GameObject spawnedObject = Instantiate(decalPrefabs[Random.Range(0, 3)], position, decalRotation);
        NetworkServer.Spawn(spawnedObject);
    }
}
