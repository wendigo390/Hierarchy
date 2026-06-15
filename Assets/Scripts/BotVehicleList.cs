// ============================================================
//  BotVehicleList.cs
//  Lista centralizada de todos los prefabs de bots disponibles.
//
//  SETUP:
//  1. Crea un GameObject vacío en tu escena de carrera y llámalo
//     "BotVehicleList".
//  2. Añade este componente.
//  3. Rellena la lista con tus 10 entradas de bot.
//  4. En linkedPlayerVehicleIndex pon el índice del prefab
//     equivalente en vehicleList.vehicles (o -1 si no hay match).
// ============================================================

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Datos de un bot individual dentro de la lista maestra.
/// </summary>
[System.Serializable]
public class BotEntry
{
    [Tooltip("Nombre visible del bot (aparece en la Hierarchy al spawnear)")]
    public string botName = "Bot";

    [Tooltip("Prefab del bot — debe tener su IA (RaceCarController/AIController) ya configurada")]
    public GameObject botPrefab;

    /// <summary>
    /// Índice en vehicleList.vehicles que corresponde al MISMO modelo visual.
    /// Úsalo para que el jugador no compita contra una copia exacta de su carro.
    /// Pon -1 si este bot no tiene ningún equivalente en la lista del jugador.
    ///
    /// Ejemplo con tu lista actual:
    ///   vehicleList.vehicles[0] = NSr32-separadov5  → linkedPlayerVehicleIndex = 0
    ///   vehicleList.vehicles[1] = Suprav9            → linkedPlayerVehicleIndex = 1
    ///   vehicleList.vehicles[2] = subaruv5           → linkedPlayerVehicleIndex = 2
    ///   vehicleList.vehicles[3] = MWv3               → linkedPlayerVehicleIndex = 3
    ///   vehicleList.vehicles[4] = Ae86               → linkedPlayerVehicleIndex = 4
    ///   Bot sin equivalente para el jugador           → linkedPlayerVehicleIndex = -1
    /// </summary>
    [Tooltip("Índice en vehicleList.vehicles del mismo modelo. -1 = sin equivalente.")]
    public int linkedPlayerVehicleIndex = -1;
}

/// <summary>
/// Contenedor MonoBehaviour de todos los bots disponibles.
/// Colócalo en la escena de carrera como componente de un GO vacío.
/// </summary>
public class BotVehicleList : MonoBehaviour
{
    [Header("Todos los bots disponibles (máx. recomendado: 10)")]
    public List<BotEntry> bots = new List<BotEntry>();
}