using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("Lista de vehiculos del jugador")]
    public vehicleList list;

    public static GameMode CurrentMode;
    public static GameObject PlayerVehicle;

    [HideInInspector] public RaceCarController raceController;
    [HideInInspector] public CarController controller;

    private void Awake()
    {
        CurrentMode = (GameMode)PlayerPrefs.GetInt("gameMode", (int)GameMode.Drift);

        if (list == null || list.vehicles == null || list.vehicles.Length == 0)
        {
            Debug.LogError("[GameManager] vehicleList no esta asignado o esta vacio.");
            enabled = false;
            return;
        }

        int pointer = Mathf.Clamp(
            PlayerPrefs.GetInt("pointer", 0),
            0,
            list.vehicles.Length - 1);
        int mapIndex = PlayerPrefs.GetInt("mapIndex", 0);

        if (list.vehicles[pointer] == null)
        {
            Debug.LogError($"[GameManager] El prefab del indice {pointer} es null.");
            enabled = false;
            return;
        }

        bool isMountainMap = SceneManager.GetActiveScene().name == "MountainMap";
        Vector3 spawnPosition = isMountainMap
            ? new Vector3(347f, 199.89f, 159.87f)
            : new Vector3(1661.45f, 15f, 1145.267f);
        Quaternion spawnRotation = isMountainMap
            ? Quaternion.Euler(0f, -14.52f, 0f)
            : Quaternion.Euler(0f, 88.605f, 0f);

        Debug.Log(
            $"[GameManager] modo={CurrentMode} pointer={pointer} " +
            $"mapaGuardado={mapIndex} escena={SceneManager.GetActiveScene().name}");

        PlayerVehicle = Instantiate(
            list.vehicles[pointer],
            spawnPosition,
            spawnRotation);
        PlayerVehicle.name = "PlayerVehicle";
        PlayerVehicle.tag = "Player";

        controller = PlayerVehicle.GetComponentInChildren<CarController>(true);
        raceController = PlayerVehicle.GetComponentInChildren<RaceCarController>(true);

        if (CurrentMode == GameMode.Race &&
            raceController == null &&
            controller != null)
        {
            raceController = controller.gameObject.AddComponent<RaceCarController>();
            raceController.ConfigureFrom(controller);
            Debug.LogWarning(
                $"[GameManager] RaceCarController agregado en runtime a '{PlayerVehicle.name}'.");
        }

        if (raceController != null) raceController.enabled = false;
        if (controller != null) controller.enabled = false;

        Rigidbody body = PlayerVehicle.GetComponent<Rigidbody>();
        if (body == null)
            body = PlayerVehicle.GetComponentInChildren<Rigidbody>(true);

        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
        }
        else
        {
            Debug.LogError(
                "[GameManager] El prefab del jugador no tiene Rigidbody.");
        }

        Debug.Log(
            $"[GameManager] RaceCarController=" +
            $"{(raceController != null ? "encontrado" : "NO encontrado")}");
        Debug.Log(
            $"[GameManager] CarController=" +
            $"{(controller != null ? "encontrado" : "NO encontrado")}");

        CameraV2 cameraController = FindObjectOfType<CameraV2>();
        if (cameraController != null)
            cameraController.player = PlayerVehicle.transform;
    }
}
