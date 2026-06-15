using UnityEngine;

// Este script ya no hace nada — el GameManager maneja toda la configuración.
// Se mantiene en el prefab solo para no romper referencias existentes.
// NO tiene Awake, Start, ni OnEnable — cero interferencia.
public class VehicleConfigurator : MonoBehaviour
{
    [Header("Solo referencia visual — no modifica nada")]
    public CarController driftController;
    public RaceCarController raceController;
}