using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mirror;
using System.Text;

public class ScoreManager : NetworkBehaviour
{
    public static ScoreManager Instance;

    [Header("UI Settings")]
    public Image scoreFeedPanel;
    public GameObject scoreFeedEntryPrefab;
    public float messageDisplayTime = 5f;
    public float messageFadeTime = 2f;

    [SyncVar]
    public int totalScore = 0;

    private List<ScoreFeedEntry> activeEntries = new List<ScoreFeedEntry>();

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
    }

    [ClientRpc]
    public void RpcAddScore(int score, string reason)
    {
        if (!isLocalPlayer)
            return;
        AddScore(score, reason);
    }

    public void AddScore(int score, string reason)
    {
        totalScore += score;
        GameObject entryGO = Instantiate(scoreFeedEntryPrefab, scoreFeedPanel.transform);
        TextMeshProUGUI entryText = entryGO.GetComponent<TextMeshProUGUI>();
        if (entryText != null)
        {
            string formattedText = FormatScoreMessage(score, reason);
            entryText.text = formattedText;

            ScoreFeedEntry entry = new ScoreFeedEntry(entryGO, Time.time + messageDisplayTime);
            activeEntries.Add(entry);
        }
    }


    private string FormatScoreMessage(int score, string reason)
    {
        // Create a string with proper alignment
        StringBuilder sb = new StringBuilder();

        string reasonPart = $"{reason}";

        sb.Append(reasonPart);
        sb.Append("  ");
        sb.Append($"<align=right>+{score}</align>");

        return sb.ToString();
    }


    void Update()
    {
        for (int i = activeEntries.Count - 1; i >= 0; i--)
        {
            ScoreFeedEntry entry = activeEntries[i];
            float timeElapsed = Time.time - entry.startTime;

            if (timeElapsed >= messageDisplayTime)
            {
                // Fade out
                float fadeProgress = Mathf.Clamp01((Time.time - (entry.startTime + messageDisplayTime)) / messageFadeTime);
                Color color = entry.entryObject.GetComponent<TextMeshProUGUI>().color;
                color.a = 1f - fadeProgress;
                entry.entryObject.GetComponent<TextMeshProUGUI>().color = color;

                if (fadeProgress >= 1f)
                {
                    Destroy(entry.entryObject);
                    activeEntries.RemoveAt(i);
                }
            }
        }
    }

    private struct ScoreFeedEntry
    {
        public GameObject entryObject;
        public float startTime;
        public ScoreFeedEntry(GameObject obj, float time)
        {
            entryObject = obj;
            startTime = time;
        }
    }
}