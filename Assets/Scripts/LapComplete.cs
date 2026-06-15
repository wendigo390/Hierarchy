using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class LapComplete : MonoBehaviour
{
    public GameObject LapCompleteTrig;
    public GameObject HalfLapTrig;
    public GameObject MinuteDisplay;
    public GameObject SecondDisplay;
    public GameObject MilliDisplay;
    public GameObject LapTimeBox;
    public RaceFinishManager raceFinishManager; // Nuevo

    private TextMeshProUGUI _minuteText;
    private TextMeshProUGUI _secondText;
    private TextMeshProUGUI _milliText;

    void Start()
    {
        _minuteText = MinuteDisplay.GetComponent<TextMeshProUGUI>();
        _secondText = SecondDisplay.GetComponent<TextMeshProUGUI>();
        _milliText = MilliDisplay.GetComponent<TextMeshProUGUI>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.transform.root.CompareTag("Player")) return;

        _secondText.text = LapTimeManager.SecondCount <= 9
            ? "0" + LapTimeManager.SecondCount + "."
            : "" + LapTimeManager.SecondCount + ".";
        _minuteText.text = LapTimeManager.MinuteCount <= 9
            ? "0" + LapTimeManager.MinuteCount + "."
            : "" + LapTimeManager.MinuteCount + ".";
        _milliText.text = "" + LapTimeManager.MilliDisplay;

        HalfLapTrig.GetComponent<Collider>().enabled = true;
        LapCompleteTrig.GetComponent<Collider>().enabled = false;

        raceFinishManager.OnRaceFinished(); // Nuevo
    }
}