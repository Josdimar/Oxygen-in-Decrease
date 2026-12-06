using System.Collections.Generic;
using System.Linq;
using OxygenInDecrease.Core;
using OxygenInDecrease.Models;

namespace OxygenInDecrease.Systems
{
    /// <summary>Define los nodos de expedición y avanza su progresión de desbloqueo.</summary>
    public class WorldMapSystem
    {
        private readonly List<WorldNode> _nodes = new()
        {
            new WorldNode
            {
                Id = "perimeter",
                Name = "Perímetro",
                Description = "Pasillos exteriores y depósitos abandonados.",
                DangerLevel = 1,
                UnlocksNodeId = "laboratory"
            },
            new WorldNode
            {
                Id = "laboratory",
                Name = "Laboratorio",
                Description = "Laboratorios sellados con químicos y equipo médico.",
                DangerLevel = 2,
                UnlocksNodeId = "maintenance"
            },
            new WorldNode
            {
                Id = "maintenance",
                Name = "Mantenimiento",
                Description = "Talleres con piezas, baterías y herramientas.",
                DangerLevel = 3,
                UnlocksNodeId = "communications"
            },
            new WorldNode
            {
                Id = "communications",
                Name = "Comunicaciones",
                Description = "Centro de transmisión y registros de la estación.",
                DangerLevel = 4
            }
        };

        /// <summary>Destinos de expedición ordenados según su progresión.</summary>
        public IReadOnlyList<WorldNode> Nodes => _nodes;

        /// <summary>Comprueba si el jugador ha desbloqueado un nodo.</summary>
        public bool IsUnlocked(GameState state, string nodeId) =>
            state.NodeProgress.TryGetValue(nodeId, out var progress) && progress.IsUnlocked;

        /// <summary>Devuelve la cantidad de encuentros completados en un nodo.</summary>
        public int GetProgress(GameState state, WorldNode node) =>
            state.NodeProgress.TryGetValue(node.Id, out var progress)
                ? progress.CompletedEncounters
                : 0;

        /// <summary>Devuelve el nivel de peligro de un nodo conocido o el del perímetro como valor seguro.</summary>
        public int GetDangerLevel(string? nodeId) =>
            _nodes.FirstOrDefault(node => node.Id == nodeId)?.DangerLevel ?? 1;

        /// <summary>Cuenta una sala despejada y desbloquea el siguiente nodo al alcanzar el objetivo.</summary>
        public void CompleteEncounter(GameState state)
        {
            if (state.CurrentNodeId == null ||
                !_nodes.Any(node => node.Id == state.CurrentNodeId) ||
                !state.NodeProgress.TryGetValue(state.CurrentNodeId, out var progress) ||
                progress.CompletedEncounters >= GetRequiredEncounters(state.CurrentNodeId))
                return;

            progress.CompletedEncounters++;
            var currentNode = _nodes.First(node => node.Id == state.CurrentNodeId);
            state.AddLog(
                $"Investigación en {currentNode.Name}: {progress.CompletedEncounters}/{currentNode.EncountersToComplete} zonas registradas.");

            if (progress.CompletedEncounters < currentNode.EncountersToComplete ||
                currentNode.UnlocksNodeId == null)
                return;

            var unlockedNode = _nodes.First(node => node.Id == currentNode.UnlocksNodeId);
            state.NodeProgress[unlockedNode.Id].IsUnlocked = true;
            state.Score += 500;
            state.AddLog($"Zona completada: se desbloqueó {unlockedNode.Name} en el mapa.");
        }

        /// <summary>Obtiene el objetivo de encuentros configurado para el identificador de nodo.</summary>
        private int GetRequiredEncounters(string nodeId) =>
            _nodes.First(node => node.Id == nodeId).EncountersToComplete;
    }
}
