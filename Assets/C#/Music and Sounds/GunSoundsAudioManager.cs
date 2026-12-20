using Mirror;
using UnityEngine;

public class GunSoundsAudioManager : NetworkBehaviour
{
    public PlayerScript player;
    public AudioSource Shot_local;
    public AudioSource Shot_global;
    public void PlayRandomSound()
    {
        int randomIndex = 0;
        randomIndex = Random.Range(0, 6);
        if (player.currentWeapon.bulletsLeft <= player.currentWeapon.totalBullets / 4)
        {
            Shot_local.pitch = 0.9f;
        }
        else
        {
            Shot_local.pitch = 1;
        }

        // Присваиваем случайный звук AudioSource
        Shot_local.clip = player.currentWeapon.shots[randomIndex];

        // Проигрываем звук
        Shot_local.PlayOneShot(player.currentWeapon.shots[randomIndex]);
        // Запускаем корутину для воспроизведения звука гильзы с задержкой
        CancelInvoke();

        Invoke("PlayCasingSound", 0.325f);
    }

    public void PlayRandomSoundGlobal()
    {
        NetworkIdentity localPlayerIdentity = NetworkClient.connection.identity;

        // Проверяем, что локальный игрок существует
        if (localPlayerIdentity != null)
        {
            // Получаем позицию локального игрока
            Vector3 localPlayerPosition = localPlayerIdentity.transform.position;

            // Получаем позицию объекта, на котором висит этот скрипт
            Vector3 objectPosition = transform.position;

            // Вычисляем расстояние между локальным игроком и этим объектом
            float distance = Vector3.Distance(localPlayerPosition, objectPosition);

            if (distance <= 15)
            {
                int randomIndex = 0;
                randomIndex = Random.Range(0, 6);

                // Присваиваем случайный звук AudioSource
                Shot_global.clip = player.currentWeapon.shots[randomIndex];

                // Проигрываем звук
                Shot_global.PlayOneShot(player.currentWeapon.shots[randomIndex]);
            }
            else if (distance >= 15 && distance <= 30)
            {
                Shot_global.clip = player.currentWeapon.shots[6];

                // Проигрываем звук
                Shot_global.PlayOneShot(player.currentWeapon.shots[8]);
            }
            else if (distance >= 30 && distance <= 45)
            {
                Shot_global.clip = player.currentWeapon.shots[7];

                // Проигрываем звук
                Shot_global.PlayOneShot(player.currentWeapon.shots[9]);
            }
            else if (distance > 45)
            {
                Shot_global.clip = player.currentWeapon.shots[8];

                // Проигрываем звук
                Shot_global.PlayOneShot(player.currentWeapon.shots[10]);
            }
        }
        else
        {
            Debug.LogWarning("Не удалось найти локального игрока.");
        }

    }

    private void PlayCasingSound()
    {
        Shot_local.PlayOneShot(player.currentWeapon.shots[Random.Range(6, 8)]);
    }

}
