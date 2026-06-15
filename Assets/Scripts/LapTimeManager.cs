// ============================================================
//  LapTimeManager.cs  (modificado)
//  - Modo Drift  : cuenta REGRESIVA desde countdownDuration  0
//                  Al llegar a 0 llama a RaceFinishManager.OnTimeUp()
//  - Modo Race   : cuenta PROGRESIVA desde 0 hacia arriba (igual que antes)
//  Se detecta el modo leyendo GameManager.CurrentMode en Start().
// ============================================================

using UnityEngine;
using TMPro;

public class LapTimeManager : MonoBehaviour
{
    //  Estáticos accesibles por LapComplete 
    public static int MinuteCount;
    public static int SecondCount;
    public static float MilliCount;
    public static string MilliDisplay;

    [Header("Duración cuenta regresiva (solo Drift, en segundos)")]
    public float countdownDuration = 180f;   // 3 minutos por defecto

    [Header("UI")]
    public GameObject MinuteBox;
    public GameObject SecondBox;
    public GameObject MilliBox;

    [Header("Referencia para aviso de tiempo agotado (solo Drift)")]
    public RaceFinishManager raceFinishManager;   // Arrastra el de la escena Drift

    //  Privados
    private bool timerRunning = true;
    private bool isCountdown = false;
    private float countdownRemaining;
    private bool timeUpFired = false;

    private TextMeshProUGUI _minuteText;
    private TextMeshProUGUI _secondText;
    private TextMeshProUGUI _milliText;


    void Start()
    {
        _minuteText = MinuteBox.GetComponent<TextMeshProUGUI>();
        _secondText = SecondBox.GetComponent<TextMeshProUGUI>();
        _milliText = MilliBox.GetComponent<TextMeshProUGUI>();

        // Resetear estáticos al inicio de cada carrera
        MinuteCount = 0;
        SecondCount = 0;
        MilliCount = 0f;
        MilliDisplay = "0";

        // Detectar modo
        isCountdown = (GameManager.CurrentMode == GameMode.Drift);

        if (isCountdown)
        {
            countdownRemaining = countdownDuration;
            timeUpFired = false;
        }
    }

    //
    void Update()
    {
        if (!timerRunning) return;

        if (isCountdown)
            UpdateCountdown();
        else
            UpdateCountup();
    }

    //  Cuenta regresiva (Drift) 
    void UpdateCountdown()
    {
        countdownRemaining -= Time.deltaTime;

        if (countdownRemaining <= 0f && !timeUpFired)
        {
            countdownRemaining = 0f;
            timeUpFired = true;
            timerRunning = false;
            DisplayFromSeconds(0f);

            // Avisar que el tiempo se agotó (sin llegar a la meta)
            if (raceFinishManager != null)
                raceFinishManager.OnTimeUp();
            else
                Debug.LogWarning("[LapTimeManager] raceFinishManager no asignado para OnTimeUp.");

            return;
        }

        DisplayFromSeconds(countdownRemaining);

        // Actualizar estáticos para que LapComplete los lea
        int totalSec = Mathf.CeilToInt(countdownRemaining);
        MinuteCount = totalSec / 60;
        SecondCount = totalSec % 60;
        MilliCount = (countdownRemaining * 10f) % 10f;
        MilliDisplay = MilliCount.ToString("F0");
    }

    //  Cuenta progresiva (Race)
    void UpdateCountup()
    {
        MilliCount += Time.deltaTime * 10f;
        MilliDisplay = MilliCount.ToString("F0");
        _milliText.text = MilliDisplay;

        if (MilliCount >= 10f)
        {
            MilliCount = 0f;
            SecondCount++;
        }

        _secondText.text = SecondCount <= 9
            ? "0" + SecondCount + "."
            : SecondCount + ".";

        if (SecondCount >= 60)
        {
            SecondCount = 0;
            MinuteCount++;
        }

        _minuteText.text = MinuteCount <= 9
            ? "0" + MinuteCount + ":"
            : MinuteCount + ":";
    }

    // Helpers

    /// <summary>Convierte segundos flotantes y actualiza los tres displays.</summary>
    void DisplayFromSeconds(float totalSeconds)
    {
        int min = Mathf.FloorToInt(totalSeconds / 60f);
        int sec = Mathf.FloorToInt(totalSeconds % 60f);
        int milli = Mathf.FloorToInt((totalSeconds * 10f) % 10f);

        _minuteText.text = min <= 9 ? "0" + min + ":" : min + ":";
        _secondText.text = sec <= 9 ? "0" + sec + "." : sec + ".";
        _milliText.text = milli.ToString();
    }

    //  API pública 

    public void StopTimer() => timerRunning = false;
    public void StartTimer() => timerRunning = true;

    /// <summary>
    /// Devuelve el tiempo total en segundos.
    /// Drift   tiempo transcurrido (duración - restante).
    /// Race    tiempo acumulado desde 0.
    /// </summary>
    public float GetTotalTimeInSeconds()
    {
        if (isCountdown)
            return countdownDuration - countdownRemaining;

        return (MinuteCount * 60f) + SecondCount + (MilliCount / 10f);
    }
}