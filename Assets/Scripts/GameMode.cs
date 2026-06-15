// ============================================================
//  GameMode.cs
//  Define los modos de juego y las estructuras de datos
//  compartidas entre managers.
// ============================================================

/// <summary>
/// Modos de juego disponibles. Se guarda en PlayerPrefs("gameMode").
/// 0 = Drift | 1 = Race
/// </summary>
public enum GameMode
{
    Drift = 0,
    Race = 1
}

/// <summary>
/// Entrada del leaderboard de Race.
/// Ordena solo por tiempo (menor = mejor).
/// Solo se agrega si el jugador venció al bot.
/// </summary>
[System.Serializable]
public class RaceLeaderboardEntry
{
    public string playerName;
    public float lapTime;      // Tiempo total de la carrera
}