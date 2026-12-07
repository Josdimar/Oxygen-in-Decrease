// Systems/EventSystem.cs
using System;
using System.Collections.Generic;
using System.Linq;
using OxygenInDecrease.Core;
using OxygenInDecrease.Models;

namespace OxygenInDecrease.Systems
{
    /// <summary>Registra incidentes, aplica sus efectos y elige eventos aleatorios con el paso del tiempo.</summary>
    public class EventSystem
    {
        /// <summary>Probabilidad base de que ocurra un evento por cada hora simulada.</summary>
        private const double EventChancePerHour = 0.05;
        private readonly List<WorldEvent> _eventCatalog = new();
        private readonly Random _rng = new();

        /// <summary>Crea el catálogo de eventos disponible durante la partida.</summary>
        public EventSystem()
        {
            RegisterDefaultEvents();
        }

        /// <summary>Registra incidentes predeterminados y sus efectos de inicio, respuesta y resolución.</summary>
        private void RegisterDefaultEvents()
        {
            // EVENTO 1: Llamarada Solar
            _eventCatalog.Add(new WorldEvent
            {
                Id = "solar_flare",
                Title = "LLAMARADA SOLAR",
                Description = "Radiación corta las comunicaciones.",
                EffectDescription = "Al inicio: -12 cordura; luego -3/h.",
                InteractionLabel = "Aislar módulo (2 h)",
                InteractionDescription = "+8 cordura; neutraliza el evento.",
                InteractionHours = 2,
                DurationHours = 6,
                TriggerWeight = 1.0f,
                OnTrigger = state =>
                {
                    state.IsSolarStormActive = true;
                    state.PlayerStats.ModifySanity(-12f);
                    state.AddLog("ALERTA: Llamarada solar detectada. Escudos al límite.");
                    state.AddLog("Respuesta disponible: aislar el módulo para recuperar 8 de cordura.");
                },
                OnInteract = state =>
                {
                    state.PlayerStats.ModifySanity(8f);
                    state.AddLog("Aislaste el módulo y recuperaste 8 de cordura.");
                },
                OnResolve = state =>
                {
                    state.IsSolarStormActive = false;
                    state.AddLog("La llamarada solar ya no afecta al módulo.");
                }
            });

            // EVENTO 2: Corte de Energía
            _eventCatalog.Add(new WorldEvent
            {
                Id = "power_outage",
                Title = "CORTE DE ENERGÍA",
                Description = "El corte afecta al soporte vital.",
                EffectDescription = "Energía -3.5/h; cordura -3/h.",
                InteractionLabel = "Reiniciar reactor (2 h)",
                InteractionDescription = "Restaura energía y detiene las penalizaciones.",
                InteractionHours = 2,
                DurationHours = 5,
                TriggerWeight = 1.2f,
                OnTrigger = state =>
                {
                    state.HasPower = false;
                    state.AddLog("FALLO CRÍTICO: Corte de energía en el sector habitable.");
                    state.AddLog("Respuesta disponible: reiniciar el reactor para recuperar la energía.");
                },
                OnInteract = state =>
                {
                    state.HasPower = true;
                    state.AddLog("Reiniciaste el reactor auxiliar.");
                },
                OnResolve = state =>
                {
                    state.HasPower = true;
                    state.AddLog("La energía auxiliar quedó restablecida.");
                }
            });

            // EVENTO 3: Falla en Generación de Oxígeno
            _eventCatalog.Add(new WorldEvent
            {
                Id = "o2_failure",
                Title = "FALLA DE OXÍGENO",
                Description = "Los depuradores de CO2 están obstruidos.",
                EffectDescription = "Oxígeno -6/h en vez de -1.5/h.",
                InteractionLabel = "Desatascar filtros (2 h)",
                InteractionDescription = "Repara filtros y devuelve 10 de oxígeno.",
                InteractionHours = 2,
                DurationHours = 4,
                TriggerWeight = 0.9f,
                OnTrigger = state =>
                {
                    state.IsOxygenGeneratorWorking = false;
                    state.AddLog("PELIGRO: Generador de oxígeno averiado.");
                    state.AddLog("Respuesta disponible: desatascar los filtros y recuperar 10 de oxígeno.");
                },
                OnInteract = state =>
                {
                    state.IsOxygenGeneratorWorking = true;
                    state.PlayerStats.ModifyOxygen(10f);
                    state.AddLog("Desatascaste los filtros y recuperaste 10 de oxígeno.");
                },
                OnResolve = state =>
                {
                    state.IsOxygenGeneratorWorking = true;
                    state.AddLog("Depuradores de oxígeno estabilizados.");
                }
            });

            // [CÓMO EXPANDIR]: Copia uno de los bloques _eventCatalog.Add(...) superiores
            // para crear "Fuga de Virus en Ventilación", "Impacto de Micrometeoritos", etc.
        }

        /// <summary>Responde al evento activo indicado y lo elimina después de resolverlo.</summary>
        public bool InteractWithEvent(GameState state, WorldEvent expectedEvent)
        {
            int index = state.ActiveEvents.FindIndex(active => ReferenceEquals(active.EventData, expectedEvent));
            if (index < 0 || !state.PlayerStats.IsAlive) return false;

            var eventData = state.ActiveEvents[index].EventData;
            eventData.OnInteract?.Invoke(state);
            eventData.OnResolve?.Invoke(state);
            state.ActiveEvents.RemoveAt(index);
            return true;
        }

        /// <summary>Reduce duraciones, resuelve incidentes vencidos y puede iniciar un nuevo evento aleatorio.</summary>
        public void EvaluateRandomEvent(GameState state, int elapsedHours)
        {
            // 1. Actualizar duración de eventos ya activos
            for (int i = state.ActiveEvents.Count - 1; i >= 0; i--)
            {
                var current = state.ActiveEvents[i];
                int newRemaining = current.RemainingHours - elapsedHours;

                if (newRemaining <= 0)
                {
                    current.EventData.OnResolve?.Invoke(state);
                    state.ActiveEvents.RemoveAt(i);
                }
                else
                {
                    state.ActiveEvents[i] = (current.EventData, newRemaining);
                }
            }

            // Conserva una probabilidad por hora independiente sin exceder el 100 %.
            double chance = 1d - Math.Pow(1d - EventChancePerHour, elapsedHours);
            if (_rng.NextDouble() > chance) return;

            // Filtrar eventos que no estén activos actualmente
            var available = _eventCatalog
                .Where(e => state.ActiveEvents.All(a => a.EventData.Id != e.Id))
                .ToList();

            if (available.Count == 0) return;

            var chosen = available[_rng.Next(available.Count)];
            state.ActiveEvents.Add((chosen, chosen.DurationHours));
            chosen.OnTrigger?.Invoke(state);
        }
    }
}