using System.Collections;
using UnityEngine;
using TMPro;

public class DriftManager : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text totalScoreText;
    public TMP_Text currentScoreText;
    public TMP_Text factorText;
    public TMP_Text driftAngleText;
    public GameObject driftingObject;

    [Header("Drift Settings")]
    public float minimumSpeed = 5f;
    public float minimumAngle = 10f;
    public float driftingDelay = 0.2f;

    [Header("Colors")]
    public Color normalDriftColor = Color.green;
    public Color nearStopColor = Color.yellow;
    public Color driftEndedColor = Color.red;

    // Runtime
    private Rigidbody playerRB;
    private float driftAngle;
    private float driftFactor = 1f;
    private float currentScore;
    private float totalScore;
    private bool isDrifting;
    private bool startDriftPending;
    private IEnumerator stopDriftingCoroutine;
    private bool scoreSubmitted = false;   // Evita enviar el score dos veces

    void Start()
    {
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null && gm.controller != null)
            playerRB = gm.controller.GetComponent<Rigidbody>();

        if (playerRB == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerRB = player.GetComponent<Rigidbody>();
        }

        if (playerRB == null)
            Debug.LogError("DriftManager: No se encontró Rigidbody del vehículo.");

        totalScoreText ??= GameObject.Find("totalScore")?.GetComponent<TMP_Text>();
        currentScoreText ??= GameObject.Find("currentscore")?.GetComponent<TMP_Text>();
        factorText ??= GameObject.Find("Factor")?.GetComponent<TMP_Text>();
        driftAngleText ??= GameObject.Find("angle")?.GetComponent<TMP_Text>();
        driftingObject ??= GameObject.Find("Drifting");

        if (currentScoreText != null) currentScoreText.color = Color.white;
        driftingObject?.SetActive(false);
    }

    public void SetVehicle(GameObject vehicle)
    {
        playerRB = vehicle.GetComponent<Rigidbody>();
        ResetState();
    }

    void ResetState()
    {
        if (stopDriftingCoroutine != null)
        {
            StopCoroutine(stopDriftingCoroutine);
            stopDriftingCoroutine = null;
        }
        isDrifting = false;
        startDriftPending = false;
        currentScore = 0f;
        totalScore = 0f;
        driftFactor = 1f;
        driftAngle = 0f;
        scoreSubmitted = false;
        driftingObject?.SetActive(false);
        if (currentScoreText != null) currentScoreText.color = Color.white;
    }

    void Update()
    {
        if (playerRB == null) return;
        ManageDrift();
        ManageUI();
    }

    void ManageDrift()
    {
        float speed = playerRB.velocity.magnitude;

        driftAngle = speed > 0.5f
            ? Vector3.Angle(playerRB.transform.forward, playerRB.velocity.normalized)
            : 0f;

        if (driftAngle > 120f) driftAngle = 0f;

        bool shouldDrift = driftAngle >= minimumAngle && speed > minimumSpeed;

        if (shouldDrift)
        {
            if (stopDriftingCoroutine != null)
            {
                StopCoroutine(stopDriftingCoroutine);
                stopDriftingCoroutine = null;
            }

            if (!isDrifting && !startDriftPending)
            {
                startDriftPending = true;
                StartCoroutine(StartDriftCoroutine());
            }

            if (isDrifting)
            {
                currentScore += Time.deltaTime * driftAngle * driftFactor;
                driftFactor += Time.deltaTime;
                driftingObject?.SetActive(true);
                if (currentScoreText != null) currentScoreText.color = normalDriftColor;
            }
        }
        else
        {
            if (isDrifting && stopDriftingCoroutine == null)
                StopDrift();

            if (!isDrifting && !startDriftPending)
                driftingObject?.SetActive(false);
        }
    }

    IEnumerator StartDriftCoroutine()
    {
        yield return new WaitForSeconds(driftingDelay);
        driftFactor = 1f;
        isDrifting = true;
        startDriftPending = false;
        if (currentScoreText != null) currentScoreText.color = normalDriftColor;
    }

    void StopDrift()
    {
        stopDriftingCoroutine = StoppingDrift();
        StartCoroutine(stopDriftingCoroutine);
    }

    IEnumerator StoppingDrift()
    {
        if (currentScoreText != null) currentScoreText.color = nearStopColor;
        yield return new WaitForSeconds(driftingDelay * 4f);

        totalScore += currentScore;
        isDrifting = false;
        startDriftPending = false;

        if (currentScoreText != null) currentScoreText.color = driftEndedColor;
        yield return new WaitForSeconds(0.5f);

        currentScore = 0f;
        driftFactor = 1f;
        driftingObject?.SetActive(false);
        stopDriftingCoroutine = null;
        if (currentScoreText != null) currentScoreText.color = Color.white;
    }

    void ManageUI()
    {
        if (totalScoreText) totalScoreText.text = "Total: " + totalScore.ToString("###,###,000");
        if (factorText) factorText.text = driftFactor.ToString("###,###,##0.0") + "X";
        if (currentScoreText) currentScoreText.text = currentScore.ToString("###,###,000");
        if (driftAngleText) driftAngleText.text = driftAngle.ToString("###,##0") + "°";
    }

    public float GetTotalScore() => totalScore + currentScore;

    /// <summary>
    /// Llama este método cuando la carrera termina (desde tu GameManager o botón de fin).
    /// Convierte el score acumulado en monedas y lo guarda. Solo se ejecuta una vez por carrera.
    /// </summary>
    public void SubmitScoreAsCurrency()
    {
        if (scoreSubmitted) return;
        scoreSubmitted = true;

        float finalScore = GetTotalScore();
        Debug.Log($"[DriftManager] Carrera terminada. Score final: {finalScore}");

        if (CurrencyManager.Instance != null)
            CurrencyManager.Instance.AddFromDriftScore(finalScore);
        else
            Debug.LogWarning("[DriftManager] CurrencyManager no encontrado en escena.");
    }
}