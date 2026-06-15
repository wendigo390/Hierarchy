// ============================================================
//  LapComplete_Race.cs
//  Trigger de meta para el modo Race.
//  Reemplaza al LapComplete original en la escena de Race.
//  Notifica a RaceFinishManager_Race cuando el jugador cruza.
// ============================================================

using UnityEngine;
using TMPro;

public class LapComplete_Race : MonoBehaviour
{
    [Header("Triggers")]
    public GameObject LapCompleteTrig;
    public GameObject HalfLapTrig;

    [Header("Display de tiempo final (opcional)")]
    public GameObject MinuteDisplay;
    public GameObject SecondDisplay;
    public GameObject MilliDisplay;

    [Header("Manager")]
    public RaceFinishManager_Race raceFinishManager;

    // ?????????????????????????????????????????????????????????????????
    private void OnTriggerEnter(Collider other)
    {
        if (!other.transform.root.CompareTag("Player")) return;

        // Mostrar tiempo en pantalla si hay displays asignados
        if (MinuteDisplay != null && SecondDisplay != null && MilliDisplay != null)
        {
            var minText = MinuteDisplay.GetComponent<TextMeshProUGUI>();
            var secText = SecondDisplay.GetComponent<TextMeshProUGUI>();
            var milliText = MilliDisplay.GetComponent<TextMeshProUGUI>();

            if (minText != null) minText.text = LapTimeManager.MinuteCount <= 9
                ? "0" + LapTimeManager.MinuteCount + ":"
                : LapTimeManager.MinuteCount + ":";

            if (secText != null) secText.text = LapTimeManager.SecondCount <= 9
                ? "0" + LapTimeManager.SecondCount + "."
                : LapTimeManager.SecondCount + ".";

            if (milliText != null) milliText.text = LapTimeManager.MilliDisplay;
        }

        // Reactivar/desactivar triggers como en el original
        if (HalfLapTrig != null) HalfLapTrig.GetComponent<Collider>().enabled = true;
        if (LapCompleteTrig != null) LapCompleteTrig.GetComponent<Collider>().enabled = false;

        // Notificar al manager
        raceFinishManager.OnPlayerFinished();
    }
}