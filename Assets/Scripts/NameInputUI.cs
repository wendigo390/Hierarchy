using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class NameInputUI : MonoBehaviour
{
    public TMP_InputField nameInputField;
    public Button confirmButton;
    public RaceFinishManager raceFinishManager;
    public LeaderboardManager leaderboardManager;

    private float cachedScore;
    private float cachedTime;

    public void Setup(float score, float time)
    {
        cachedScore = score;
        cachedTime = time;

        nameInputField.text = "";
        nameInputField.characterLimit = 5;
        nameInputField.contentType = TMP_InputField.ContentType.Standard;

        confirmButton.interactable = false;

        nameInputField.onValueChanged.RemoveAllListeners();
        nameInputField.onValueChanged.AddListener(OnNameChanged);

        StartCoroutine(FocusInputNextFrame());
    }

    private System.Collections.IEnumerator FocusInputNextFrame()
    {
        yield return null;
        nameInputField.ActivateInputField();
        nameInputField.Select();
    }

    void OnNameChanged(string value)
    {
        string filtered = "";
        foreach (char c in value)
            if (char.IsLetter(c)) filtered += c;

        if (filtered.Length > 5)
            filtered = filtered.Substring(0, 5);

        if (filtered != value)
        {
            nameInputField.onValueChanged.RemoveAllListeners();
            nameInputField.text = filtered;
            nameInputField.onValueChanged.AddListener(OnNameChanged);
        }

        bool canConfirm = filtered.Length == 5;
        confirmButton.interactable = canConfirm;
        Debug.Log($"Letras: {filtered.Length} | Botón activo: {canConfirm}");
    }

    public void OnConfirmPressed()
    {
        string playerName = nameInputField.text.ToUpper();
        if (playerName.Length != 5) return;

        leaderboardManager.SubmitEntry(playerName, cachedScore, cachedTime);
        raceFinishManager.ShowLeaderboard();
    }
}