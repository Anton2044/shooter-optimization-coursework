using UnityEngine;
using System.Collections.Generic;

public class DestructibleObject : MonoBehaviour
{
    [SerializeField] private float Health = 100f; // Максимальное здоровье объекта
    [SerializeField] private bool isDestroyable = true; // Максимальное здоровье объекта
    [SerializeField] public ParticleSystem DestroyParticle; // Частицы для обломков
    [SerializeField] public ParticleSystem hitParticle; // Частицы для обломков

    void Start()
    {

    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Bullet"))
        {
            Health -= 40;
            if (Health < 0 && isDestroyable)
            {
                DestroyObject();
            }
        }
    }
    void DestroyObject()
    {
        Instantiate(DestroyParticle, transform.position, Quaternion.identity);
        Debug.Log("Объект разрушен!");
        gameObject.SetActive(false);
    }
}