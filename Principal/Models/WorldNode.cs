namespace OxygenInDecrease.Models
{
    /// <summary>Zona seleccionable en el mapa de expedición.</summary>
    public class WorldNode
    {
        /// <summary>Identificador usado para vincular progreso y desbloqueos.</summary>
        public string Id { get; init; } = "";
        /// <summary>Nombre mostrado al jugador.</summary>
        public string Name { get; init; } = "";
        /// <summary>Descripción del entorno y sus posibles suministros.</summary>
        public string Description { get; init; } = "";
        /// <summary>Nivel de peligro del 1 al 4; determina los enemigos y el tamaño de las hordas.</summary>
        public int DangerLevel { get; init; } = 1;
        /// <summary>Explica al jugador qué cambia al explorar esta zona.</summary>
        public string DangerDescription => DangerLevel switch
        {
            1 => "Amenazas básicas; 30 % de posibilidad de una horda de 2–3.",
            2 => "Enemigos +18 % salud/+12 % daño; 40 % de hordas de 2–3.",
            3 => "Enemigos +36 % salud/+24 % daño; acechadores y hordas de 2–4 (50 %).",
            _ => "Enemigos +54 % salud/+36 % daño; élites y hordas de 3–4 (60 %)."
        };
        /// <summary>Encuentros que deben completarse para desbloquear la siguiente zona.</summary>
        public int EncountersToComplete { get; init; } = 3;
        /// <summary>Identificador de la zona que se desbloquea al completar el objetivo, si existe.</summary>
        public string? UnlocksNodeId { get; init; }
    }

    /// <summary>Progreso persistente de investigación y acceso a una zona del mapa.</summary>
    public class NodeProgress
    {
        /// <summary>Encuentros completados hacia el objetivo de desbloqueo.</summary>
        public int CompletedEncounters { get; set; }
        /// <summary>Indica si el jugador puede seleccionar esta zona en el mapa.</summary>
        public bool IsUnlocked { get; set; }
    }
}
