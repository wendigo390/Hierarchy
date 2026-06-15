using System.Collections;
using TMPro;
using UnityEngine;

public class Countdown : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text CountDown;

    [Header("Audio")]
    public AudioSource GetReady;
    public AudioSource GoAudio;

    [Header("Referencias")]
    public GameObject LapTimer;

    private void Start()
    {
        if (LapTimer != null) LapTimer.SetActive(false);
        if (CountDown != null) CountDown.gameObject.SetActive(false);
        StartCoroutine(DoCountdown());
    }

    private IEnumerator DoCountdown()
    {
        yield return new WaitForSeconds(0.5f);

        for (int i = 3; i >= 1; i--)
        {
            if (CountDown != null)
            {
                CountDown.text = i.ToString();
                CountDown.gameObject.SetActive(true);
            }

            if (GetReady != null) GetReady.Play();
            yield return new WaitForSeconds(1f);
        }

        if (CountDown != null) CountDown.gameObject.SetActive(false);
        if (GoAudio != null) GoAudio.Play();
        if (LapTimer != null) LapTimer.SetActive(true);

        EnablePlayer();
        EnableBots();
        Debug.Log("[Countdown] GO: jugador y bots liberados.");
    }

    private void EnablePlayer()
    {
        GameObject player = GameManager.PlayerVehicle;
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            Debug.LogError(
                "[Countdown] No se encontro el vehiculo del jugador.");
            return;
        }

        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body == null)
            body = player.GetComponentInChildren<Rigidbody>(true);

        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = false;
            body.useGravity = true;
            body.WakeUp();
        }

        RaceCarController race =
            player.GetComponentInChildren<RaceCarController>(true);
        CarController drift =
            player.GetComponentInChildren<CarController>(true);
        RaceCarControllerIA botDrive =
            player.GetComponentInChildren<RaceCarControllerIA>(true);
        AICarController botAI =
            player.GetComponentInChildren<AICarController>(true);

        if (botDrive != null) botDrive.enabled = false;
        if (botAI != null) botAI.enabled = false;

        if (GameManager.CurrentMode == GameMode.Race)
        {
            if (drift != null) drift.enabled = false;

            if (race == null)
            {
                Debug.LogError(
                    "[Countdown] RaceCarController no existe en el jugador.");
                return;
            }

            race.isEngineRunning = 2;
            race.enabled = true;
            Debug.Log(
                $"[Countdown] RaceCarController activo en '{player.name}'.");
            return;
        }

        if (race != null) race.enabled = false;

        if (drift == null)
        {
            Debug.LogError(
                "[Countdown] CarController no existe para modo Drift.");
            return;
        }

        drift.isEngineRunning = 2;
        drift.enabled = true;

        DriftManager driftManager = FindObjectOfType<DriftManager>();
        if (driftManager != null)
            driftManager.SetVehicle(player);
    }

    private void EnableBots()
    {
        if (GameManager.CurrentMode != GameMode.Race) return;

        BotSpawnManager manager = FindObjectOfType<BotSpawnManager>();
        if (manager == null)
        {
            Debug.LogError(
                "[Countdown] No se encontro BotSpawnManager en modo Race.");
            return;
        }

        manager.EnableAllBotAI();
    }
}
