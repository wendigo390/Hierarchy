using System.Collections.Generic;
using System.IO;
using UnityEngine;
using TMPro;

[System.Serializable]
public class LeaderboardData
{
    public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
}

public class LeaderboardManager : MonoBehaviour
{
    private static readonly string SavePath =
        Path.Combine(Application.dataPath, "leaderboard.json");

    private LeaderboardData data = new LeaderboardData();

    [Header("UI - Entries (arrastrar en orden del 1 al 5)")]
    public TMP_Text[] positionTexts;  // 5 elementos
    public TMP_Text[] nameTexts;      // 5 elementos
    public TMP_Text[] scoreTexts;     // 5 elementos
    public TMP_Text[] timeTexts;      // 5 elementos

    void Awake()
    {
        LoadFromDisk();
    }

    public void LoadFromDisk()
    {
        if (File.Exists(SavePath))
        {
            string json = File.ReadAllText(SavePath);
            data = JsonUtility.FromJson<LeaderboardData>(json);
        }
        else
        {
            data = new LeaderboardData();
        }
    }

    public bool IsEligible(float driftScore, float lapTime)
    {
        if (data.entries.Count < 5) return true;

        float newRatio = driftScore / lapTime;

        // Obtener el peor ratio del Top 5
        float worstRatio = float.MaxValue;
        foreach (var entry in data.entries)
        {
            float ratio = entry.driftScore / entry.lapTime;
            if (ratio < worstRatio)
                worstRatio = ratio;
        }

        return newRatio > worstRatio;
    }

    public void SubmitEntry(string playerName, float driftScore, float lapTime)
    {
        LeaderboardEntry newEntry = new LeaderboardEntry
        {
            playerName = playerName,
            driftScore = driftScore,
            lapTime = lapTime
        };

        data.entries.Add(newEntry);

        data.entries.Sort((a, b) =>
        {
            float ratioA = a.driftScore / a.lapTime;
            float ratioB = b.driftScore / b.lapTime;
            return ratioB.CompareTo(ratioA);
        });

        // Mantener solo Top 5
        if (data.entries.Count > 5)
            data.entries.RemoveAt(5);

        SaveToDisk();
        RefreshUI();
    }

    void SaveToDisk()
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);
    }

    public void RefreshUI()
    {
        for (int i = 0; i < 5; i++)
        {
            if (i < data.entries.Count)
            {
                var e = data.entries[i];
                if (positionTexts.Length > i) positionTexts[i].text = "#" + (i + 1);
                if (nameTexts.Length > i) nameTexts[i].text = e.playerName;
                if (scoreTexts.Length > i) scoreTexts[i].text = e.driftScore.ToString("###,###,000");
                if (timeTexts.Length > i) timeTexts[i].text = FormatTime(e.lapTime);
            }
            else
            {
                if (positionTexts.Length > i) positionTexts[i].text = "#" + (i + 1);
                if (nameTexts.Length > i) nameTexts[i].text = "-----";
                if (scoreTexts.Length > i) scoreTexts[i].text = "---";
                if (timeTexts.Length > i) timeTexts[i].text = "--:--.--";
            }
        }
    }

    string FormatTime(float totalSeconds)
    {
        int min = Mathf.FloorToInt(totalSeconds / 60f);
        int sec = Mathf.FloorToInt(totalSeconds % 60f);
        int milli = Mathf.FloorToInt((totalSeconds * 10f) % 10f);
        return $"{min:00}:{sec:00}.{milli}";
    }
}