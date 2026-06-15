using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

[System.Serializable]
public class VehicleSpawnConfig
{
    public string vehicleName;
    public Vector3 spawnPosition = new Vector3(0.05f, 0.6f, 0.11f);
    public Vector3 spawnRotation = new Vector3(-0.227f, 89.819f, 0.141f);
}

// Datos de cada mapa disponible
[System.Serializable]
public class MapConfig
{
    public string mapName;        // Nombre visible en UI
    public string sceneName;      // Nombre exacto de la escena en Unity
    public Sprite thumbnail;      // Imagen opcional del mapa
}

public class awakeManager : MonoBehaviour
{
    [Header("Configuración de Objetos")]
    public GameObject toRotate;
    public GameObject toRotate2;
    public GameObject player;
    public vehicleList listofVehicles;

    [Header("Ajustes")]
    public float rotateSpeed;
    public int vehiclePointer = 0;

    [Header("Spawn por Vehículo")]
    public List<VehicleSpawnConfig> vehicleSpawnConfigs = new List<VehicleSpawnConfig>();

    [Header("Shop (opcional)")]
    public VehicleShopManager shopManager;

    [Header("Panel Selección de Modo")]
    public GameObject gameModePanel;

    [Header("Panel Selección de Mapa")]
    public GameObject mapSelectionPanel;

    [Header("Mapas disponibles")]
    public List<MapConfig> maps = new List<MapConfig>();

    // UI dinámica del panel de mapas — arrastra los botones en el Inspector
    // Necesitas un botón por mapa en la UI, en orden

    // ── Privados ──────────────────────────────────────────────────────
    private Vector3 defaultSpawnPos = new Vector3(0.05f, 0.6f, 0.11f);
    private Vector3 defaultSpawnRot = new Vector3(-0.227f, 89.819f, 0.141f);
    private int selectedMapIndex = 0;

    [Header("UI Navegación de Mapas")]
    [Tooltip("Imagen que muestra el thumbnail del mapa actual")]
    public UnityEngine.UI.Image mapThumbnailDisplay;
    [Tooltip("Texto que muestra el nombre del mapa actual")]
    public TMP_Text mapNameDisplay;

    // ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        vehiclePointer = PlayerPrefs.GetInt("pointer", 0);
        SpawnVehicle();
    }

    private void Start()
    {
        if (CurrencyManager.Instance != null)
            CurrencyManager.Instance.RefreshUI();
        if (shopManager != null)
            shopManager.RefreshBuyButton();

        if (gameModePanel != null) gameModePanel.SetActive(false);

        // Activar panel brevemente para que el Image inicialice el sprite
        selectedMapIndex = 0;
        if (mapSelectionPanel != null) mapSelectionPanel.SetActive(true);
        RefreshMapDisplay();
        if (mapSelectionPanel != null) mapSelectionPanel.SetActive(false);
    }

    private void FixedUpdate()
    {
        float rotationAmount = rotateSpeed * Time.deltaTime;
        if (toRotate != null) toRotate.transform.Rotate(Vector3.up * rotationAmount);
        if (toRotate2 != null) toRotate2.transform.Rotate(Vector3.up * rotationAmount);
        if (player != null) player.transform.Rotate(Vector3.up * rotationAmount);
    }

    // ── Spawn de vehículo ─────────────────────────────────────────────
    private void SpawnVehicle()
    {
        GameObject[] existing = GameObject.FindGameObjectsWithTag("Player");
        foreach (GameObject obj in existing) DestroyImmediate(obj);

        GameObject prefab = listofVehicles.vehicles[vehiclePointer];
        Vector3 spawnPos = defaultSpawnPos;
        Vector3 spawnRot = defaultSpawnRot;

        if (vehiclePointer < vehicleSpawnConfigs.Count)
        {
            spawnPos = vehicleSpawnConfigs[vehiclePointer].spawnPosition;
            spawnRot = vehicleSpawnConfigs[vehiclePointer].spawnRotation;
        }

        player = Instantiate(prefab, spawnPos, Quaternion.Euler(spawnRot));
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
    }

    // ── Navegación de carros ──────────────────────────────────────────
    public void rightButton()
    {
        if (vehiclePointer < listofVehicles.vehicles.Length - 1)
        { vehiclePointer++; SaveAndSpawn(); }
    }

    public void leftButton()
    {
        if (vehiclePointer > 0)
        { vehiclePointer--; SaveAndSpawn(); }
    }

    private void SaveAndSpawn()
    {
        PlayerPrefs.SetInt("pointer", vehiclePointer);
        SpawnVehicle();
        if (shopManager != null) shopManager.RefreshBuyButton();
    }

    // ── Flujo principal ───────────────────────────────────────────────

    /// <summary>Botón "Jugar" → muestra panel de modo.</summary>
    public void StartGameButton()
    {
        if (shopManager != null && !shopManager.IsUnlocked(vehiclePointer))
        {
            Debug.LogWarning("[awakeManager] Vehículo bloqueado.");
            return;
        }
        PlayerPrefs.SetInt("pointer", vehiclePointer);
        PlayerPrefs.Save();

        if (gameModePanel != null) gameModePanel.SetActive(true);
    }

    /// <summary>Botón "Drift" → guarda modo y muestra panel de mapa.</summary>
    public void SelectDriftMode()
    {
        PlayerPrefs.SetInt("gameMode", (int)GameMode.Drift);
        PlayerPrefs.Save();
        ShowMapPanel();
    }

    /// <summary>Botón "Race" → guarda modo y muestra panel de mapa.</summary>
    public void SelectRaceMode()
    {
        PlayerPrefs.SetInt("gameMode", (int)GameMode.Race);
        PlayerPrefs.Save();
        ShowMapPanel();
    }

    /// <summary>Botón "Cancelar" del panel de modo.</summary>
    public void CancelModeSelection()
    {
        if (gameModePanel != null) gameModePanel.SetActive(false);
    }

    // ── Panel de mapas ────────────────────────────────────────────────

    void ShowMapPanel()
    {
        if (gameModePanel != null) gameModePanel.SetActive(false);
        if (mapSelectionPanel != null) mapSelectionPanel.SetActive(true);
        selectedMapIndex = 0;
        RefreshMapDisplay();
    }

    /// <summary>
    /// Llamado por cada botón de mapa en la UI.
    /// Conecta cada botón con su índice: botón 0 → SelectMap(0), botón 1 → SelectMap(1), etc.
    /// </summary>
    public void SelectMap(int mapIndex)
    {
        if (mapIndex < 0 || mapIndex >= maps.Count)
        {
            Debug.LogWarning($"[awakeManager] Índice de mapa inválido: {mapIndex}");
            return;
        }

        selectedMapIndex = mapIndex;
        PlayerPrefs.SetInt("mapIndex", mapIndex);
        PlayerPrefs.Save();

        string sceneName = maps[mapIndex].sceneName;
        Debug.Log($"[awakeManager] Cargando mapa: {sceneName}");
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>Botón "Volver" del panel de mapa.</summary>
    public void CancelMapSelection()
    {
        if (mapSelectionPanel != null) mapSelectionPanel.SetActive(false);
        if (gameModePanel != null) gameModePanel.SetActive(true);
    }

    // ── Navegación de mapas ───────────────────────────────────────────

    /// <summary>Flecha derecha del panel de mapa — siguiente mapa.</summary>
    public void MapRightButton()
    {
        if (maps.Count == 0) return;
        selectedMapIndex++;
        if (selectedMapIndex >= maps.Count)
            selectedMapIndex = 0; // vuelve al primero al llegar al final
        RefreshMapDisplay();
    }

    /// <summary>Flecha izquierda del panel de mapa — mapa anterior.</summary>
    public void MapLeftButton()
    {
        if (maps.Count == 0) return;
        selectedMapIndex--;
        if (selectedMapIndex < 0)
            selectedMapIndex = maps.Count - 1; // va al último al retroceder desde el primero
        RefreshMapDisplay();
    }

    /// <summary>Botón "Confirmar" — carga el mapa actualmente seleccionado.</summary>
    public void ConfirmMapSelection()
    {
        SelectMap(selectedMapIndex);
    }

    /// <summary>Actualiza thumbnail y nombre del mapa visible.</summary>
    void RefreshMapDisplay()
    {
        if (maps.Count == 0) return;
        MapConfig current = maps[selectedMapIndex];

        if (mapNameDisplay != null) mapNameDisplay.text = current.mapName;
        if (mapThumbnailDisplay != null && current.thumbnail != null)
            mapThumbnailDisplay.sprite = current.thumbnail;
    }

    // ── Helpers ───────────────────────────────────────────────────────


    // ─────────────────────────────────────────────────────────────────
#if UNITY_EDITOR
    [ContextMenu("Auto-rellenar configs desde vehicleList")]
    private void AutoFillConfigs()
    {
        if (listofVehicles == null) { Debug.LogError("Asigna vehicleList primero."); return; }
        vehicleSpawnConfigs.Clear();
        foreach (GameObject v in listofVehicles.vehicles)
        {
            vehicleSpawnConfigs.Add(new VehicleSpawnConfig
            {
                vehicleName = v != null ? v.name : "Sin nombre",
                spawnPosition = defaultSpawnPos,
                spawnRotation = defaultSpawnRot
            });
        }
        Debug.Log($"[awakeManager] {vehicleSpawnConfigs.Count} configs creadas.");
    }
#endif
}