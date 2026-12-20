using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Структура данных для элемента ленты
[System.Serializable]
public class FeedEntryData
{
    public string Title; // Название события (например, "Урон", "Захват")
    public string Description; // Описание события (например, "Нанесено 25 урона", "Захват флага А")
    public int Amount; // Количество (например, количество нанесенного урона, количество полученного опыта)
}

// Основной класс для управления лентой UI
public class LocalFeedUI : MonoBehaviour
{
    public GameObject FeedEntryPrefab; // Префаб с компонентом FeedEntryUI
    public Transform FeedContainer;

    private Dictionary<string, GameObject> _activeEntries = new Dictionary<string, GameObject>();
    private List<GameObject> _entryOrder = new List<GameObject>();

    // Общий метод для создания или обновления записи
    /*private void UpdateOrCreateEntry(string entryId, FeedEntryData data)
    {
        if (_activeEntries.ContainsKey(entryId))
        {
            // Обновляем существующую запись
            FeedEntryUI entryUI = _activeEntries[entryId].GetComponent<FeedEntryUI>();
            if (entryUI != null)
            {
                entryUI.SetData(data);
            }
            else
            {
                Debug.LogError("Объект записи ленты не имеет компонента FeedEntryUI!");
            }
        }
        else
        {
            // Создаем новую запись
            GameObject newEntryObject = Instantiate(FeedEntryPrefab, FeedContainer);
            FeedEntryUI newEntryUI = newEntryObject.GetComponent<FeedEntryUI>();

            if (newEntryUI != null)
            {
                newEntryUI.SetData(data);
            }
            else
            {
                Debug.LogError("FeedEntryPrefab должен иметь компонент FeedEntryUI!");
                Destroy(newEntryObject);
                return;
            }

            // Запоминаем новую запись
            _activeEntries.Add(entryId, newEntryObject);
            _entryOrder.Add(newEntryObject);
        }
    }

    // Добавляем запись об уроне
    public void AddDamageEntry(string targetName, int damageAmount)
    {
        string entryId = $"Damage_{targetName}";
        FeedEntryData data = new FeedEntryData
        {
            Title = "Урон",
            Description = $"Нанесено {damageAmount} урона",
            Amount = damageAmount
        };
        UpdateOrCreateEntry(entryId, data);
    }

    // Добавляем запись о захвате
    public void AddCaptureEntry(string flagName, int experienceGained)
    {
        string entryId = $"Capture_{flagName}";
        FeedEntryData data = new FeedEntryData
        {
            Title = "Захват",
            Description = $"Захват {flagName}",
            Amount = experienceGained
        };
        UpdateOrCreateEntry(entryId, data);
    }


    // Метод для удаления записи (если она больше не актуальна)
    public void RemoveEntry(string entryId)
    {
        if (_activeEntries.ContainsKey(entryId))
        {
            GameObject entryToRemove = _activeEntries[entryId];
            _activeEntries.Remove(entryId);
            _entryOrder.Remove(entryToRemove);
            Destroy(entryToRemove);
        }
    }

    // Очистка всех записей
    public void ClearAllEntries()
    {
        foreach (var entry in _activeEntries)
        {
            Destroy(entry.Value);
        }

        _activeEntries.Clear();
        _entryOrder.Clear();
    }*/
}