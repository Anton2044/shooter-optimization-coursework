using UnityEngine;
using Mirror;
using System.Collections.Generic;
using System;

[Serializable]
public struct KillFeedEntry
{
    public string KillerName;
    public Color KillerColor;  // Цвет команды убийцы
    public string WeaponName;
    public string VictimName;
    public Color VictimColor; // Цвет команды жертвы

    public KillFeedEntry(string killer, Color killerColor, string weapon, string victim, Color victimColor)
    {
        KillerName = killer;
        KillerColor = killerColor;
        WeaponName = weapon;
        VictimName = victim;
        VictimColor = victimColor;
    }
}

public class KillFeed : NetworkBehaviour
{
    // Синхронизированный список записей killfeed
    //  Максимальное количество записей в killfeed
    public int MaxKillFeedEntries = 5;

    // Синхронизированный список записей killfeed (только для хранения данных на сервере)
    public SyncList<KillFeedEntry> KillFeedEntries = new SyncList<KillFeedEntry>();

    // Событие для обновления UI
    public event Action OnKillFeedUpdated;

    // Статический экземпляр (Singleton)
    public static KillFeed Instance;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        //Подписываемся на событие изменения SyncList
        KillFeedEntries.Callback += OnKillFeedEntriesChanged;
    }

    void OnDestroy()
    {
        KillFeedEntries.Callback -= OnKillFeedEntriesChanged;
    }


    // Вызывается при изменении SyncList
    void OnKillFeedEntriesChanged(SyncList<KillFeedEntry>.Operation op, int itemIndex, KillFeedEntry oldItem, KillFeedEntry newItem)
    {
        //Вызываем событие обновления UI
        OnKillFeedUpdated?.Invoke();
    }


    // Метод для добавления записи в killfeed (ТОЛЬКО на сервере)
    [Server]
    public void AddKillFeedEntry(string killerName, Color killerColor, string weaponPath, string victimName, Color victimColor)
    {
        KillFeedEntry entry = new KillFeedEntry(killerName, killerColor, weaponPath, victimName, victimColor);
        KillFeedEntries.Add(entry);

        // Если список превышает максимальное количество записей, удаляем первую
        if (KillFeedEntries.Count > MaxKillFeedEntries)
        {
            KillFeedEntries.RemoveAt(0);
        }

        Debug.Log($"[Server] Kill recorded: {killerName} killed {victimName} with {weaponPath}");
    }


}
