// Models/SurvivalStats.cs
using System;

namespace OxygenInDecrease.Models
{
    /// <summary>Estadísticas vitales del jugador y reglas para limitar sus valores.</summary>
    public class SurvivalStats
    {
        /// <summary>Salud actual; llega a 0 y el jugador muere.</summary>
        public float Health { get; private set; } = 100f;
        /// <summary>Oxígeno actual; llegar a 0 es letal.</summary>
        public float Oxygen { get; private set; } = 100f;
        /// <summary>Energía, que representa hambre y fatiga; a 0 causa daño por hora.</summary>
        public float Energy { get; private set; } = 100f;     // Equivale a hambre/fatiga
        /// <summary>Cordura afectada por aislamiento y eventos; a 0 causa daño por hora.</summary>
        public float Sanity { get; private set; } = 100f;     // Aislamiento espacial
        /// <summary>Nivel de infección; alcanzar 100 provoca la muerte.</summary>
        public float Infection { get; private set; } = 0f;    // 0 = sano, 100 = mutación letal

        /// <summary>Indica si salud y oxígeno son positivos y la infección no llegó al límite mortal.</summary>
        public bool IsAlive => Health > 0f && Oxygen > 0f && Infection < 100f;

        // [CÓMO EXPANDIR]: Si agregas una estadística nueva (ej. Radiación),
        // crea su propiedad aquí y añade un método ModifyRadiation(float delta).
        /// <summary>Ajusta la salud y limita el resultado al intervalo 0-100.</summary>
        public void ModifyHealth(float delta) => Health = Math.Clamp(Health + delta, 0f, 100f);
        /// <summary>Ajusta el oxígeno y limita el resultado al intervalo 0-100.</summary>
        public void ModifyOxygen(float delta) => Oxygen = Math.Clamp(Oxygen + delta, 0f, 100f);
        /// <summary>Ajusta la energía y limita el resultado al intervalo 0-100.</summary>
        public void ModifyEnergy(float delta) => Energy = Math.Clamp(Energy + delta, 0f, 100f);
        /// <summary>Ajusta la cordura y limita el resultado al intervalo 0-100.</summary>
        public void ModifySanity(float delta) => Sanity = Math.Clamp(Sanity + delta, 0f, 100f);
        /// <summary>Ajusta la infección y limita el resultado al intervalo 0-100.</summary>
        public void ModifyInfection(float delta) => Infection = Math.Clamp(Infection + delta, 0f, 100f);
    }
}