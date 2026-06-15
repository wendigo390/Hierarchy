using System.Collections.Generic;
using UnityEngine;

public class BotSpawnManager : MonoBehaviour
{
    [Header("Lista de bots disponibles")]
    public BotVehicleList botVehicleList;

    [Header("Waypoints de la IA")]
    public WaypointContainer waypointContainer;

    [Header("Puntos de spawn")]
    public Transform[] spawnPoints;

    [Header("Configuracion")]
    [Range(1, 10)] public int botsToSpawn = 5;
    public bool excludePlayerModel = true;

    private readonly List<GameObject> spawnedBots = new List<GameObject>();
    public IReadOnlyList<GameObject> SpawnedBots => spawnedBots;

    private void Start()
    {
        GameMode mode = (GameMode)PlayerPrefs.GetInt(
            "gameMode",
            (int)GameMode.Drift);

        if (mode != GameMode.Race) return;

        if (waypointContainer == null)
            waypointContainer = FindObjectOfType<WaypointContainer>();

        if (waypointContainer == null ||
            waypointContainer.waypoints == null ||
            waypointContainer.waypoints.Count == 0)
        {
            Debug.LogError(
                "[BotSpawnManager] No hay WaypointContainer valido en la escena.");
            return;
        }

        SpawnBots();
    }

    public void SpawnBots()
    {
        DespawnBots();

        if (botVehicleList == null ||
            botVehicleList.bots == null ||
            botVehicleList.bots.Count == 0)
        {
            Debug.LogError("[BotSpawnManager] La lista de bots esta vacia.");
            return;
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("[BotSpawnManager] No hay puntos de spawn.");
            return;
        }

        int playerIndex = PlayerPrefs.GetInt("pointer", 0);
        List<BotEntry> candidates = new List<BotEntry>();

        foreach (BotEntry entry in botVehicleList.bots)
        {
            if (entry == null || entry.botPrefab == null) continue;
            if (excludePlayerModel &&
                entry.linkedPlayerVehicleIndex == playerIndex)
            {
                continue;
            }

            candidates.Add(entry);
        }

        if (candidates.Count == 0)
        {
            Debug.LogError(
                "[BotSpawnManager] No quedan bots despues de excluir al jugador.");
            return;
        }

        ShuffleList(candidates);
        int desiredCount = Mathf.Min(botsToSpawn, spawnPoints.Length);
        List<BotEntry> selection = BuildSelection(candidates, desiredCount);

        for (int i = 0; i < selection.Count; i++)
        {
            BotEntry entry = selection[i];
            Transform spawn = spawnPoints[i];

            GameObject bot = Instantiate(
                entry.botPrefab,
                spawn.position,
                spawn.rotation);
            bot.name = $"{entry.botName}_Bot_{i + 1}";
            if (bot.CompareTag("Player")) bot.tag = "Untagged";

            OrientBotAlongTrack(bot, spawn.position);
            InjectWaypoints(bot);
            SetBotControllersEnabled(bot, false);
            FreezeVehicle(bot, true);

            spawnedBots.Add(bot);
            Debug.Log(
                $"[BotSpawnManager] '{bot.name}' preparado con " +
                $"{waypointContainer.waypoints.Count} waypoints.");
        }

        Debug.Log(
            $"[BotSpawnManager] Bots preparados: {spawnedBots.Count}/{desiredCount}.");
    }

    public void EnableAllBotAI()
    {
        foreach (GameObject bot in spawnedBots)
        {
            if (bot == null) continue;

            FreezeVehicle(bot, false);

            RaceCarControllerIA raceController =
                bot.GetComponentInChildren<RaceCarControllerIA>(true);
            AICarController aiController =
                bot.GetComponentInChildren<AICarController>(true);

            if (raceController == null)
            {
                Debug.LogError(
                    $"[BotSpawnManager] '{bot.name}' no tiene RaceCarControllerIA.");
                continue;
            }

            if (aiController == null)
            {
                Debug.LogError(
                    $"[BotSpawnManager] '{bot.name}' no tiene AICarController.");
                continue;
            }

            raceController.isEngineRunning = 2;
            raceController.aiGasInput = 1f;
            raceController.aiSteeringInput = 0f;
            raceController.aiBrakeInput = 0f;
            raceController.enabled = true;
            aiController.enabled = true;

            EngineAudio engineAudio =
                bot.GetComponentInChildren<EngineAudio>(true);
            if (engineAudio != null)
            {
                engineAudio.enabled = true;
                engineAudio.isEngineRunning = true;
            }

            Debug.Log($"[BotSpawnManager] IA habilitada en '{bot.name}'.");
        }
    }

    private List<BotEntry> BuildSelection(
        List<BotEntry> candidates,
        int desiredCount)
    {
        List<BotEntry> selection = new List<BotEntry>(desiredCount);

        for (int i = 0; i < desiredCount; i++)
        {
            if (i < candidates.Count)
            {
                selection.Add(candidates[i]);
            }
            else
            {
                // Five bots require at least six unique car models after the
                // player's model is excluded. Reuse a valid opponent when the
                // project contains fewer models.
                selection.Add(candidates[Random.Range(0, candidates.Count)]);
            }
        }

        return selection;
    }

    private void InjectWaypoints(GameObject bot)
    {
        AICarController aiController =
            bot.GetComponentInChildren<AICarController>(true);

        if (aiController == null) return;

        aiController.waypointContainer = waypointContainer;
        aiController.waypoints =
            new List<Transform>(waypointContainer.waypoints);
    }

    private static void SetBotControllersEnabled(
        GameObject bot,
        bool enabledState)
    {
        foreach (RaceCarControllerIA controller in
                 bot.GetComponentsInChildren<RaceCarControllerIA>(true))
        {
            controller.enabled = enabledState;
        }

        foreach (AICarController controller in
                 bot.GetComponentsInChildren<AICarController>(true))
        {
            controller.enabled = enabledState;
        }

        foreach (CarController controller in
                 bot.GetComponentsInChildren<CarController>(true))
        {
            controller.enabled = false;
        }

        foreach (RaceCarController controller in
                 bot.GetComponentsInChildren<RaceCarController>(true))
        {
            controller.enabled = false;
        }
    }

    private static void FreezeVehicle(GameObject vehicle, bool frozen)
    {
        Rigidbody body = vehicle.GetComponent<Rigidbody>();
        if (body == null)
            body = vehicle.GetComponentInChildren<Rigidbody>(true);
        if (body == null) return;

        body.velocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = frozen;
        body.useGravity = !frozen;
    }

    private void OrientBotAlongTrack(GameObject bot, Vector3 spawnPosition)
    {
        List<Transform> waypoints = waypointContainer.waypoints;
        if (waypoints.Count < 2) return;

        int nearestIndex = 0;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] == null) continue;
            float distance =
                (waypoints[i].position - spawnPosition).sqrMagnitude;
            if (distance >= nearestDistance) continue;

            nearestDistance = distance;
            nearestIndex = i;
        }

        int nextIndex = (nearestIndex + 1) % waypoints.Count;
        Vector3 direction =
            waypoints[nextIndex].position - waypoints[nearestIndex].position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
            bot.transform.rotation =
                Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    public void DespawnBots()
    {
        foreach (GameObject bot in spawnedBots)
        {
            if (bot != null) Destroy(bot);
        }

        spawnedBots.Clear();
    }

    private static void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }
}
