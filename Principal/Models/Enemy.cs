// Models/Enemy.cs
namespace OxygenInDecrease.Models
{
    /// <summary>Clasificación biológica o mecánica de una amenaza.</summary>
    public enum ThreatType
    {
        /// <summary>Organismo alienígena que puede transmitir infección.</summary>
        AlienOrganism,
        /// <summary>Amenaza asociada a un brote viral.</summary>
        ViralOutbreak,
        CorruptedDrone
        // [CÓMO EXPANDIR]: Agrega nuevas categorías aquí (ej. Parasite, VoidEntity).
    }

    /// <summary>Estado de combate de un enemigo individual.</summary>
    public class Enemy
    {
        /// <summary>Identificador interno del tipo de enemigo.</summary>
        public string Id { get; init; } = "";
        /// <summary>Nombre mostrado en el encuentro y la bitácora.</summary>
        public string Name { get; init; } = "";
        /// <summary>Categoría general de la amenaza.</summary>
        public ThreatType Type { get; init; }
        /// <summary>Salud máxima al crear un enemigo.</summary>
        public float MaxHealth { get; init; }
        /// <summary>Salud restante durante el combate.</summary>
        public float CurrentHealth { get; set; }
        /// <summary>Nivel de zona mínimo en el que puede aparecer este arquetipo.</summary>
        public int MinimumZone { get; init; } = 1;
        /// <summary>Daño causado en cada contraataque.</summary>
        public float BaseDamage { get; init; }
        /// <summary>Probabilidad entre 0 y 1 de infectar al jugador si el golpe causa daño.</summary>
        public float InfectionChance { get; init; } // Probabilidad (0.0 a 1.0) de contagiar virus al golpear

        /// <summary>Crea una instancia viva y aplica el escalado de salud y daño de la zona.</summary>
        public Enemy Clone(float healthMultiplier = 1f, float damageMultiplier = 1f) => new Enemy
        {
            Id = Id,
            Name = Name,
            Type = Type,
            MaxHealth = MathF.Ceiling(MaxHealth * healthMultiplier),
            CurrentHealth = MathF.Ceiling(MaxHealth * healthMultiplier),
            MinimumZone = MinimumZone,
            BaseDamage = MathF.Ceiling(BaseDamage * damageMultiplier),
            InfectionChance = InfectionChance
        };
    }
}