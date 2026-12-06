// Models/WorldEvent.cs
using System;
using OxygenInDecrease.Core;

namespace OxygenInDecrease.Models
{
    /// <summary>Evento temporal que modifica sistemas de la estación y ofrece una interacción al jugador.</summary>
    public class WorldEvent
    {
        /// <summary>Identificador único para evitar duplicar eventos activos.</summary>
        public string Id { get; init; } = "";
        /// <summary>Título mostrado en el panel de eventos.</summary>
        public string Title { get; init; } = "";
        /// <summary>Contexto narrativo del incidente.</summary>
        public string Description { get; init; } = "";
        /// <summary>Resumen visible de los efectos sobre el jugador o la estación.</summary>
        public string EffectDescription { get; init; } = "";
        /// <summary>Texto del botón de respuesta.</summary>
        public string InteractionLabel { get; init; } = "";
        /// <summary>Explicación del efecto de interactuar con el evento.</summary>
        public string InteractionDescription { get; init; } = "";
        /// <summary>Horas consumidas al realizar la interacción.</summary>
        public int InteractionHours { get; init; } = 1;
        /// <summary>Peso relativo previsto para la aparición; el selector actual elige uniformemente entre eventos disponibles.</summary>
        public float TriggerWeight { get; init; } = 1.0f; // Peso relativo de aparición
        /// <summary>Duración del evento antes de resolverse automáticamente.</summary>
        public int DurationHours { get; init; } = 4;

        /// <summary>Acciones que modifican el estado en los distintos momentos del ciclo de vida del evento.</summary>
        // [CÓMO EXPANDIR]: Usar Action<GameState> evita llenar el código de "switch/case".
        /// <summary>Efecto aplicado cuando el evento comienza.</summary>
        public Action<GameState>? OnTrigger { get; init; }
        /// <summary>Efecto aplicado cuando el jugador responde al evento.</summary>
        public Action<GameState>? OnInteract { get; init; }
        /// <summary>Efecto aplicado cuando el evento finaliza.</summary>
        public Action<GameState>? OnResolve { get; init; }
    }
}