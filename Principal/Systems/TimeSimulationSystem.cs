// Systems/TimeSimulationSystem.cs
using OxygenInDecrease.Core;
using OxygenInDecrease.Models;
using System;

namespace OxygenInDecrease.Systems
{
    /// <summary>Avanza el reloj y aplica eventos y efectos de supervivencia por las horas transcurridas.</summary>
    public class TimeSimulationSystem
    {
        private readonly EventSystem _eventSystem;

        /// <summary>Crea la simulación con el sistema de eventos que se actualiza durante cada acción.</summary>
        public TimeSimulationSystem(EventSystem eventSystem)
        {
            _eventSystem = eventSystem;
        }

        /// <summary>Avanza el reloj, suma puntuación, actualiza eventos y aplica cambios a las estadísticas.</summary>
        /// <param name="state">Estado de partida que se actualizará.</param>
        /// <param name="hours">Horas de juego que se simularán; los valores no positivos no hacen nada.</param>
        public void AdvanceTime(GameState state, int hours)
        {
            if (!state.PlayerStats.IsAlive || hours <= 0) return;

            state.Score += hours * 5L;

            // 1. Avanzar reloj y días
            state.Hour += hours;
            while (state.Hour >= 24)
            {
                state.Hour -= 24;
                state.Day++;
            }

            // 2. Resolver eventos antes de calcular el oxígeno de este periodo.
            _eventSystem.EvaluateRandomEvent(state, hours);

            // 3. Calcular consumo base + penalizaciones por estado de la estación
            int recyclerLevel = state.FurnitureLevels.TryGetValue(BaseFurniture.AirRecycler, out int level)
                ? level
                : 0;
            float oxygenDeltaPerHour = !state.IsOxygenGeneratorWorking
                ? -6.0f
                : state.ActiveEvents.Count == 0 ? 2.0f + Math.Max(0, recyclerLevel - 1) : -1.5f;
            float energyDrainRate = state.HasPower ? 2.0f : 3.5f;
            float sanityDrainRate = (state.HasPower && !state.IsSolarStormActive) ? 1.0f : 3.0f;

            state.PlayerStats.ModifyOxygen(oxygenDeltaPerHour * hours);
            state.PlayerStats.ModifyEnergy(-energyDrainRate * hours);
            float previousSanity = state.PlayerStats.Sanity;
            state.PlayerStats.ModifySanity(-sanityDrainRate * hours);
            if (previousSanity > 0f && state.PlayerStats.Sanity <= 0f)
                state.AddLog("Crisis mental: con cordura en 0 pierdes 2 de salud por hora.");

            // 4. Efecto de infección viral progresiva
            if (state.PlayerStats.Infection > 0f)
            {
                state.PlayerStats.ModifyInfection(1.2f * hours);
                state.PlayerStats.ModifyHealth(-0.8f * hours);
            }

            // 5. Daño por inanición o falta de oxígeno
            if (state.PlayerStats.Energy <= 0f)
                state.PlayerStats.ModifyHealth(-2.5f * hours);
            if (state.PlayerStats.Sanity <= 0f)
                state.PlayerStats.ModifyHealth(-2f * hours);
        }
    }
}