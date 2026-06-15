// ============================================================
//  CameraV2.cs  (actualizado)
//
//  CAMBIO CLAVE:
//  Ya no busca por tag "Player" en Start(). Ahora espera que
//  GameManager.Awake() asigne  player = spawnedVehicle.transform
//  antes de que Start() corra. Así la cámara siempre sigue
//  al vehículo real del jugador, nunca a un bot.
//
//  El fallback por tag se mantiene solo como último recurso
//  en escenas donde GameManager no existe (menú, test, etc.).
// ============================================================

using UnityEngine;

public class CameraV2 : MonoBehaviour
{
    [Tooltip("Asignado automáticamente por GameManager. No hace falta arrastrar nada en Race.")]
    public Transform player;
    private Rigidbody playerRB;

    public Vector3 Offset;
    public float speed;

    void Start()
    {
        // Si GameManager ya asignó el jugador en Awake(), esta búsqueda no corre.
        if (player == null)
        {
            // Fallback: solo útil en escenas sin GameManager (menús, pruebas aisladas).
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null)
            {
                player = found.transform;
                Debug.LogWarning("[CameraV2] player asignado por tag. " +
                                 "¿GameManager olvidó asignarlo? Revisa GameManager.Awake().");
            }
            else
            {
                Debug.LogError("[CameraV2] No se encontró ningún objeto con tag 'Player'.");
                return;
            }
        }

        playerRB = player.GetComponent<Rigidbody>();
        if (playerRB == null)
            Debug.LogWarning($"[CameraV2] '{player.name}' no tiene Rigidbody.");
    }

    void LateUpdate()
    {
        if (player == null || playerRB == null) return;

        Vector3 playerForward = (playerRB.velocity + player.transform.forward).normalized;
        transform.position = Vector3.Lerp(
            transform.position,
            player.position + player.transform.TransformVector(Offset) + playerForward * (-5f),
            speed * Time.deltaTime
        );
        transform.LookAt(player);
    }

    /// <summary>
    /// Permite cambiar el objetivo de la cámara en tiempo de ejecución
    /// (útil para replays, muerte del jugador, espectador, etc.).
    /// </summary>
    public void SetTarget(Transform newTarget)
    {
        player = newTarget;
        if (player != null)
            playerRB = player.GetComponent<Rigidbody>();
    }
}