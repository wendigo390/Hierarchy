// ============================================================
//  EngineAudio.cs  — maneja RaceCarController Y RaceCarControllerIA
// ============================================================

using System.Collections;
using UnityEngine;

public class EngineAudio : MonoBehaviour
{
    public AudioSource runningSound;
    public float runningMaxVolume;
    public float runningMaxPitch;
    public AudioSource reverseSound;
    public float reverseMaxVolume;
    public float reverseMaxPitch;
    public AudioSource idleSound;
    public float idleMaxVolume;
    public float speedRatio;
    private float revLimiter;
    public float LimiterSound = 1f;
    public float LimiterFrequency = 3f;
    public float LimiterEngage = 0.8f;
    public bool isEngineRunning = false;
    public AudioSource startingSound;

    // Un solo GameObject nunca tendrá ambos a la vez
    private CarController carController;        // Drift
    private RaceCarController raceCarController;    // Jugador Race
    private RaceCarControllerIA raceCarControllerIA; // Bot Race

    void Start()
    {
        carController = GetComponent<CarController>();
        raceCarController = GetComponent<RaceCarController>();
        raceCarControllerIA = GetComponent<RaceCarControllerIA>();

        if (idleSound != null) idleSound.volume = 0;
        if (runningSound != null) runningSound.volume = 0;
        if (reverseSound != null) reverseSound.volume = 0;
    }

    void Update()
    {
        float speedSign = 0f;

        if (carController != null && carController.enabled)
        {
            speedSign = Mathf.Sign(carController.GetSpeedRatio());
            speedRatio = Mathf.Abs(carController.GetSpeedRatio());
        }
        else if (raceCarController != null && raceCarController.enabled)
        {
            speedSign = Mathf.Sign(raceCarController.GetSpeedRatio());
            speedRatio = Mathf.Abs(raceCarController.GetSpeedRatio());
        }
        else if (raceCarControllerIA != null && raceCarControllerIA.enabled)
        {
            speedSign = Mathf.Sign(raceCarControllerIA.GetSpeedRatio());
            speedRatio = Mathf.Abs(raceCarControllerIA.GetSpeedRatio());
        }
        else
        {
            speedRatio = 0f;
        }

        revLimiter = speedRatio > LimiterEngage
            ? (Mathf.Sin(Time.time * LimiterFrequency) + 1f) * LimiterSound * (speedRatio - LimiterEngage)
            : 0f;

        if (isEngineRunning)
        {
            if (idleSound != null)
                idleSound.volume = Mathf.Lerp(0.1f, idleMaxVolume, speedRatio);

            if (speedSign > 0)
            {
                if (reverseSound != null) reverseSound.volume = 0;
                if (runningSound != null)
                {
                    runningSound.volume = Mathf.Lerp(0.3f, runningMaxVolume, speedRatio);
                    runningSound.pitch = Mathf.Lerp(0.3f, runningMaxPitch, speedRatio);
                }
            }
            else
            {
                if (runningSound != null) runningSound.volume = 0;
                if (reverseSound != null)
                {
                    reverseSound.volume = Mathf.Lerp(0f, reverseMaxVolume, speedRatio);
                    reverseSound.pitch = Mathf.Lerp(0.2f, reverseMaxPitch, speedRatio);
                }
            }
        }
        else
        {
            if (idleSound != null) idleSound.volume = 0;
            if (runningSound != null) runningSound.volume = 0;
        }
    }

    public IEnumerator StartEngine()
    {
        if (startingSound != null) startingSound.Play();

        if (carController != null) carController.isEngineRunning = 1;
        if (raceCarController != null) raceCarController.isEngineRunning = 1;
        if (raceCarControllerIA != null) raceCarControllerIA.isEngineRunning = 1;

        yield return new WaitForSeconds(0.6f);
        isEngineRunning = true;

        yield return new WaitForSeconds(0.4f);

        if (carController != null) carController.isEngineRunning = 2;
        if (raceCarController != null) raceCarController.isEngineRunning = 2;
        if (raceCarControllerIA != null) raceCarControllerIA.isEngineRunning = 2;
    }
}