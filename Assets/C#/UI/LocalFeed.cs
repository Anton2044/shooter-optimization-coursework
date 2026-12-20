using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;
using Mirror;

[Serializable]
public struct LocalFeedEntry
{
    public string CodeName;     // Уникальный идентификатор записи
    public string Title;        // Тип события (Урон, Захват)
    public float Amount;          // Числовое значение (урон, опыт)

    public LocalFeedEntry(string codeName, string title, float amount)
    {
        Title = title;
        Amount = amount;
        CodeName = codeName;
    }
}

public class LocalFeed : NetworkBehaviour
{
    public int MaxFeedEntries = 5;          // Максимальное количество записей
    public GameObject FeedEntryPrefab;      // Префаб для отображения записи
    public Transform FeedContainer;         // Объект-контейнер для записей
    public Text totcalCount;         // Объект-контейнер для записей
    public AudioSource coin_sound;

    public List<FeedEntryUI> _currentEntries = new List<FeedEntryUI>();
    public List<LocalFeedEntry> _feedEntries = new List<LocalFeedEntry>();
    private Dictionary<string, float> _lastUpdateTimes = new Dictionary<string, float>();

    public event Action OnFeedUpdated;

    public void AddEntry(string codeName, string title, float amount)
    {
        int entryIndex = -1;
        float currentTotal = 0;
        Debug.Log(currentTotal);
        if (float.TryParse(totcalCount.text, out currentTotal))
        {
            float newCount = currentTotal + amount;
            Debug.Log(newCount);
            totcalCount.text = newCount.ToString();
        }
        if (_feedEntries.Count == 0)
        {
            AddFeedEntry(codeName, title, amount);
            entryIndex = _feedEntries.Count - 1;
            totcalCount.gameObject.SetActive(true);

        }
        else
        {
            bool found = false;
            for (int i = 0; i < _feedEntries.Count; i++)
            {
                if (_feedEntries[i].CodeName == codeName)
                {
                    LocalFeedEntry existingEntry = _feedEntries[i];
                    existingEntry.Amount += amount;
                    _currentEntries[i].countAnimator.SetTrigger("Bump");
                    _feedEntries[i] = existingEntry;
                    found = true;
                    entryIndex = i;
                    _lastUpdateTimes[codeName] = Time.time; // Обновляем время только для измененной записи
                    break;
                }
            }

            if (!found)
            {
                AddFeedEntry(codeName, title, amount);
                entryIndex = _feedEntries.Count - 1;
            }
        }

        UpdateUI();

        if (entryIndex >= 0 && entryIndex < _currentEntries.Count)
        {
            _currentEntries[entryIndex].transform.SetAsFirstSibling();
        }
        if (isLocalPlayer)
        {
            PlayCoinSound();
        }
    }

    public void PlayCoinSound()
    {
        CancelInvoke();
        Invoke("PlayCoinSoundDelay", 0.1f);
    }

    private void PlayCoinSoundDelay()
    {
        coin_sound.Play();
    }

    private void AddFeedEntry(string codeName, string title, float amount)
    {
        LocalFeedEntry entry = new LocalFeedEntry(codeName, title, amount);
        _feedEntries.Add(entry);

        GameObject newEntryObject = Instantiate(FeedEntryPrefab, FeedContainer);
        FeedEntryUI newEntry = newEntryObject.GetComponent<FeedEntryUI>();

        if (newEntry != null)
        {
            newEntry.SetData(entry);
        }
        else
        {
            Debug.LogError("FeedEntryPrefab должен иметь компонент LocalFeedEntryUI!");
        }

        _currentEntries.Add(newEntry);
        _lastUpdateTimes[codeName] = Time.time;

        if (_feedEntries.Count > MaxFeedEntries)
        {
            RemoveOldestEntry();
        }
    }

    private void RemoveOldestEntry()
    {
        if (_feedEntries.Count > 0)
        {
            string codeNameToRemove = _feedEntries[0].CodeName;
            Destroy(_currentEntries[0].gameObject);
            _currentEntries.RemoveAt(0);
            _feedEntries.RemoveAt(0);
            _lastUpdateTimes.Remove(codeNameToRemove);
        }
    }

    private void UpdateUI()
    {
        if (_feedEntries.Count == 0)
        {
            totcalCount.text = "0";
            totcalCount.gameObject.SetActive(false);
        }
        for (int i = 0; i < _feedEntries.Count; i++)
        {
            if (i < _currentEntries.Count)
            {
                FeedEntryUI entryUI = _currentEntries[i];
                if (entryUI != null)
                {
                    entryUI.SetData(_feedEntries[i]);
                }
                else
                {
                    Debug.LogError("Объект записи ленты не имеет компонента FeedEntryUI!");
                }
            }
            else
            {
                GameObject newEntryObject = Instantiate(FeedEntryPrefab, FeedContainer);
                FeedEntryUI newEntry = newEntryObject.GetComponent<FeedEntryUI>();

                if (newEntry != null)
                {
                    newEntry.SetData(_feedEntries[i]);
                }
                else
                {
                    Debug.LogError("FeedEntryPrefab должен иметь компонент LocalFeedEntryUI!");
                }

                _currentEntries.Add(newEntry);
            }
        }
        OnFeedUpdated?.Invoke();
    }

    void Update()
    {
        bool removed = false;
        for (int i = _feedEntries.Count - 1; i >= 0; i--)
        {
            string codeName = _feedEntries[i].CodeName;
            if (_lastUpdateTimes.ContainsKey(codeName) && Time.time - _lastUpdateTimes[codeName] > 2.15f)
            {
                RemoveEntry(codeName);
                removed = true;
                break; // Удаляем только один элемент за кадр
            }
        }

        if (removed)
        {
            UpdateUI();
        }
    }

    private void RemoveEntry(string codeName)
    {
        int index = _feedEntries.FindIndex(e => e.CodeName == codeName);
        if (index >= 0 && index < _currentEntries.Count)
        {
            Destroy(_currentEntries[index].gameObject);
            _currentEntries.RemoveAt(index);
            _feedEntries.RemoveAt(index);
            _lastUpdateTimes.Remove(codeName);
        }
    }
}