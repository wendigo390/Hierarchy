using UnityEngine;

[System.Serializable] // Esto permite que aparezca en el Inspector
public class VehicleData
{
    public string name; // Solo para identificarlo visualmente
    public GameObject prefab;
    public Vector3 spawnPosition;
    public Vector3 spawnRotation;
}
