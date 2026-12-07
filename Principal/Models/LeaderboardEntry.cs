namespace OxygenInDecrease.Models
{
    /// <summary>Resultado de una partida guardado para la clasificación local.</summary>
    public sealed class LeaderboardEntry
    {
        /// <summary>Nombre introducido por el jugador al terminar la partida.</summary>
        public string PlayerName { get; init; } = "";
        /// <summary>Puntuación final de la partida.</summary>
        public long Score { get; init; }
        /// <summary>Horas completas transcurridas desde el inicio de la partida.</summary>
        public int SurvivedHours { get; init; }
    }
}
