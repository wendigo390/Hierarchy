// ============================================================
//  RaceFinishManager_Race.cs
//  Maneja el fin de carrera en Modo Race.
//  - El jugador DEBE llegar antes que el bot para entrar al leaderboard
//  - Si pierde ? ResultsPanel con mensaje de derrota, sin leaderboard
//  - Si gana  ? ResultsPanel con tiempo, luego leaderboard por tiempo
//
//  NOTA: Cuando integres el BotController, llama a NotifyBotFinished()
//        desde el script del bot al cruzar la meta.
// ============================================================

using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class RaceFinishManager_Race : MonoBehaviour
{
    [Header("Managers")]
    public LapTimeManager lapTimeManager;
    public LeaderboardManager_Race leaderboardManager;

    [Header("Results Panel")]
    public GameObject resultsPanel;
    public TMP_Text resultLapTimeText;      // Tiempo del jugador
    public TMP_Text resultPositionText;     // "1° ¡Ganaste!" o "2° Perdiste"
    public TMP_Text resultCoinsEarnedText;  // Monedas (opcional)
    public TMP_Text resultTotalBalanceText; // Saldo total (opcional)

    [Header("Name Input (solo si ganó)")]
    public GameObject nameInputSection;
    public NameInputUI_Race nameInputUI;      // Versión Race del NameInputUI

    [Header("Leaderboard Panel")]
    public GameObject leaderboardPanel;

    [Header("Botones")]
    public GameObject backButtonResults;
    public GameObject nameChooseLabel;

    [Header("Monedas por ganar la carrera")]
    public float coinsForWinning = 500f;

    // ?? Runtime ???????????????????????????????????????????????????????
    private float finalLapTime;
    private bool playerFinished = false;
    private bool botFinished = false;
    private bool playerWon = false;

    // ?????????????????????????????????????????????????????????????????
    private void Start()
    {
        if (resultCoinsEarnedText != null) resultCoinsEarnedText.text = "";
        if (resultTotalBalanceText != null) resultTotalBalanceText.text = "";
    }

    // ?????????????????????????????????????????????????????????????????
    /// <summary>
    /// Llamado por LapComplete cuando el jugador cruza la meta.
    /// </summary>
    public void OnPlayerFinished()
    {
        if (playerFinished) return;
        playerFinished = true;

        lapTimeManager.StopTimer();
        finalLapTime = lapTimeManager.GetTotalTimeInSeconds();

        // El jugador ganó si el bot aún no terminó (o nunca termina)
        playerWon = !botFinished;

        // Deshabilitar control del auto
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null && gm.raceController != null)
            gm.raceController.enabled = false;

        ShowResults();
    }

    // ?????????????????????????????????????????????????????????????????
    /// <summary>
    /// Llamado por el BotController cuando el bot cruza la meta.
    /// Si el jugador aún no terminó ? el jugador perdió.
    /// </summary>
    public void NotifyBotFinished()
    {
        if (botFinished) return;
        botFinished = true;

        if (!playerFinished)
        {
            // El bot llegó primero ? cuando el jugador llegue ya sabe que perdió
            Debug.Log("[RaceFinishManager_Race] El bot llegó primero.");
        }
    }

    // ?????????????????????????????????????????????????????????????????
    void ShowResults()
    {
        // ?? Posición ??????????????????????????????????????????????????
        if (resultPositionText != null)
            resultPositionText.text = playerWon ? "1° ¡Ganaste!" : "2° Perdiste";

        // ?? Tiempo ????????????????????????????????????????????????????
        if (resultLapTimeText != null)
            resultLapTimeText.text = FormatTime(finalLapTime);

        // ?? Monedas (solo si ganó) ????????????????????????????????????
        if (playerWon && CurrencyManager.Instance != null)
        {
            float balanceAntes = CurrencyManager.Instance.GetBalance();
            // Convertimos monedas directas usando pointsPerCoin como multiplicador
            // coinsForWinning = monedas que queremos dar, así que multiplicamos para
            // que AddFromDriftScore las convierta de vuelta al valor correcto.
            CurrencyManager.Instance.AddFromDriftScore(coinsForWinning * CurrencyManager.Instance.pointsPerCoin);
            float balanceDespues = CurrencyManager.Instance.GetBalance();

            if (resultCoinsEarnedText != null)
                resultCoinsEarnedText.text = "+" + coinsForWinning.ToString("###,###,##0") + " monedas";
            if (resultTotalBalanceText != null)
                resultTotalBalanceText.text = "Saldo: $" + balanceDespues.ToString("###,###,##0");
        }
        else
        {
            if (resultCoinsEarnedText != null) resultCoinsEarnedText.text = "";
            if (resultTotalBalanceText != null) resultTotalBalanceText.text = "";
        }

        resultsPanel.SetActive(true);

        // ?? Leaderboard solo si ganó ??????????????????????????????????
        if (playerWon)
        {
            bool eligible = leaderboardManager.IsEligible(finalLapTime);
            if (eligible)
            {
                nameInputSection.SetActive(true);
                nameInputUI.Setup(finalLapTime);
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
        else
        {
            // Perdió ? solo botón de volver, sin leaderboard
            nameInputSection.SetActive(false);
            backButtonResults.SetActive(true);
            nameChooseLabel.SetActive(false);
        }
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