using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class RaceFinishManager : MonoBehaviour
{
    [Header("Managers")]
    public LapTimeManager lapTimeManager;
    public DriftManager driftManager;
    public LeaderboardManager leaderboardManager;

    [Header("Results Panel")]
    public GameObject resultsPanel;
    public TMP_Text resultDriftScoreText;
    public TMP_Text resultLapTimeText;

    [Header("Currency — solo visible en ResultsPanel")]
    [Tooltip("TMP_Text que muestra las monedas ganadas esta carrera. Hijo de ResultsPanel.")]
    public TMP_Text resultCoinsEarnedText;
    [Tooltip("TMP_Text que muestra el saldo total. Hijo de ResultsPanel.")]
    public TMP_Text resultTotalBalanceText;

    [Header("Name Input Section")]
    public GameObject nameInputSection;
    public NameInputUI nameInputUI;

    [Header("Leaderboard Panel")]
    public GameObject leaderboardPanel;

    [Header("Botón volver")]
    public GameObject backButtonResults;
    public GameObject nameChooseLabel;

    private float finalDriftScore;
    private float finalLapTime;

    // ?????????????????????????????????????????????????????????????????
    private void Start()
    {
        if (resultCoinsEarnedText != null) resultCoinsEarnedText.text = "";
        if (resultTotalBalanceText != null) resultTotalBalanceText.text = "";
    }

    // ?????????????????????????????????????????????????????????????????
    public void OnRaceFinished()
    {
        // Evitar doble llamada (ej: si OnTimeUp ya activó el panel)
        if (resultsPanel.activeSelf) return;

        lapTimeManager.StopTimer();

        // Desactivar control del carro
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null && gm.controller != null)
            gm.controller.enabled = false;

        finalDriftScore = driftManager.GetTotalScore();
        finalLapTime = lapTimeManager.GetTotalTimeInSeconds();

        // Calcular monedas ganadas
        float balanceAntes = CurrencyManager.Instance != null
            ? CurrencyManager.Instance.GetBalance() : 0f;

        driftManager.SubmitScoreAsCurrency();

        float balanceDespues = CurrencyManager.Instance != null
            ? CurrencyManager.Instance.GetBalance() : 0f;

        float monedasGanadas = balanceDespues - balanceAntes;

        // Llenar textos del ResultsPanel
        resultDriftScoreText.text = finalDriftScore.ToString("###,###,000");
        resultLapTimeText.text = FormatTime(finalLapTime);

        if (resultCoinsEarnedText != null)
            resultCoinsEarnedText.text = "+" + monedasGanadas.ToString("###,###,##0") + " monedas";
        if (resultTotalBalanceText != null)
            resultTotalBalanceText.text = "Saldo: $" + balanceDespues.ToString("###,###,##0");

        resultsPanel.SetActive(true);

        // Leaderboard
        bool eligible = leaderboardManager.IsEligible(finalDriftScore, finalLapTime);
        if (eligible)
        {
            nameInputSection.SetActive(true);
            nameInputUI.Setup(finalDriftScore, finalLapTime);
            backButtonResults.SetActive(false);
            nameChooseLabel.SetActive(true);
        }
        else
        {
            nameInputSection.SetActive(false);
            backButtonResults.SetActive(true);
            nameChooseLabel.SetActive(false);
        }
    }

    // ?????????????????????????????????????????????????????????????????
    /// <summary>
    /// Llamado por LapTimeManager cuando la cuenta regresiva llega a 0
    /// sin que el jugador haya cruzado la meta.
    /// </summary>
    public void OnTimeUp()
    {
        // Evitar doble llamada si el jugador cruzó la meta al mismo tiempo
        if (resultsPanel.activeSelf) return;

        lapTimeManager.StopTimer();

        // Detener el auto
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null && gm.controller != null)
            gm.controller.enabled = false;

        finalDriftScore = driftManager.GetTotalScore();
        finalLapTime = lapTimeManager.GetTotalTimeInSeconds();

        // Llenar panel — sin monedas porque no llegó a la meta
        resultDriftScoreText.text = finalDriftScore.ToString("###,###,000");
        resultLapTimeText.text = "TIEMPO AGOTADO";

        if (resultCoinsEarnedText != null) resultCoinsEarnedText.text = "";
        if (resultTotalBalanceText != null) resultTotalBalanceText.text = "";

        resultsPanel.SetActive(true);

        // Sin elegibilidad para leaderboard — botón de volver directo
        if (nameInputSection != null) nameInputSection.SetActive(false);
        if (backButtonResults != null) backButtonResults.SetActive(true);
        if (nameChooseLabel != null) nameChooseLabel.SetActive(false);
    }

    // ?????????????????????????????????????????????????????????????????
    public void ShowLeaderboard()
    {
        resultsPanel.SetActive(false);
        leaderboardPanel.SetActive(true);
        leaderboardManager.RefreshUI();
    }

    public void GoToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    // ?????????????????????????????????????????????????????????????????
    string FormatTime(float totalSeconds)
    {
        int min = Mathf.FloorToInt(totalSeconds / 60f);
        int sec = Mathf.FloorToInt(totalSeconds % 60f);
        int milli = Mathf.FloorToInt((totalSeconds * 10f) % 10f);
        return $"{min:00}:{sec:00}.{milli}";
    }
}