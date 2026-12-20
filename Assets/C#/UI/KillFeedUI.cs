using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class KillFeedUI : MonoBehaviour
{
    public KillFeed killFeed;
    public GameObject KillFeedEntryPrefab; // Теперь это Text, а не GameObject
    public Transform KillFeedContainer;

    private List<GameObject> currentEntries = new List<GameObject>();

    void Start()
    {
        //Подписываемся на событие обновления killfeed
        killFeed.OnKillFeedUpdated += UpdateKillFeedUI;

        // Инициализируем UI
        UpdateKillFeedUI();
    }

    void OnDestroy()
    {
        // Отписываемся от события
        killFeed.OnKillFeedUpdated -= UpdateKillFeedUI;
    }

    void UpdateKillFeedUI()
    {
        foreach (var entry in currentEntries)
        {
            Destroy(entry);
        }
        currentEntries.Clear();

        foreach (var kill in killFeed.KillFeedEntries)
        {
            GameObject newEntryObject = Instantiate(KillFeedEntryPrefab, KillFeedContainer);
            KillFeedEntryUI newEntry = newEntryObject.GetComponent<KillFeedEntryUI>();

            if (newEntry != null)
            {
                newEntry.SetData(kill);
            }
            else
            {
                Debug.LogError("KillFeedEntryPrefab должен иметь компонент KillFeedEntryUI!");
            }

            currentEntries.Add(newEntryObject);
        }
    }
}