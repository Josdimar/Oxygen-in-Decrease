using System;
using System.Collections.Generic;
using OxygenInDecrease.Core;
using OxygenInDecrease.Models;

namespace OxygenInDecrease.Systems
{
    /// <summary>Gestiona la construcción y uso de muebles, sus costes, efectos y capacidad de almacén.</summary>
    public class BaseFurnitureSystem
    {
        private readonly TimeSimulationSystem _timeSystem;

        private static readonly IReadOnlyDictionary<BaseFurniture, string> FurnitureNames =
            new Dictionary<BaseFurniture, string>
            {
                [BaseFurniture.CraftingTable] = "Mesa de crafteo",
                [BaseFurniture.Bed] = "Cama médica",
                [BaseFurniture.AirRecycler] = "Reciclador de aire",
                [BaseFurniture.CoffeeMachine] = "Sillón cafetero",
                [BaseFurniture.MedicalCabinet] = "Botiquín de pared",
                [BaseFurniture.StorageRack] = "Estantería de almacén"
            };

        /// <summary>Crea el sistema de muebles con la simulación temporal de sus acciones.</summary>
        public BaseFurnitureSystem(TimeSimulationSystem timeSystem)
        {
            _timeSystem = timeSystem;
        }

        /// <summary>Consulta el nivel de un mueble; los muebles ausentes cuentan como no instalados.</summary>
        public int GetLevel(GameState state, BaseFurniture furniture) =>
            state.FurnitureLevels.TryGetValue(furniture, out int level) ? level : 0;

        /// <summary>Calcula los materiales necesarios para el siguiente nivel del mueble.</summary>
        public IReadOnlyDictionary<ResourceItem, int> GetUpgradeCost(GameState state, BaseFurniture furniture)
        {
            int nextLevel = GetLevel(state, furniture) + 1;
            return furniture switch
            {
                BaseFurniture.CraftingTable => new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = nextLevel * 3,
                    [ResourceItem.ElectronicParts] = nextLevel * 2,
                    [ResourceItem.Steel] = nextLevel
                },
                BaseFurniture.Bed => new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = nextLevel * 2,
                    [ResourceItem.Fabric] = nextLevel * 2,
                    [ResourceItem.Chemicals] = nextLevel
                },
                BaseFurniture.AirRecycler => new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = nextLevel * 2,
                    [ResourceItem.ElectronicParts] = nextLevel * 2,
                    [ResourceItem.CircuitBoards] = nextLevel
                },
                BaseFurniture.CoffeeMachine => new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = nextLevel * 2,
                    [ResourceItem.ElectronicParts] = nextLevel,
                    [ResourceItem.Steel] = nextLevel
                },
                BaseFurniture.MedicalCabinet => new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = nextLevel * 2,
                    [ResourceItem.Chemicals] = nextLevel * 2,
                    [ResourceItem.ElectronicParts] = nextLevel
                },
                BaseFurniture.StorageRack => new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = nextLevel * 3,
                    [ResourceItem.Steel] = nextLevel * 2,
                    [ResourceItem.ElectronicParts] = nextLevel
                },
                _ => throw new ArgumentOutOfRangeException(nameof(furniture))
            };
        }

        /// <summary>Comprueba el límite de nivel, ubicación y materiales disponibles antes de mejorar.</summary>
        public bool CanUpgrade(GameState state, BaseFurniture furniture)
        {
            int level = GetLevel(state, furniture);
            if (level >= 3) return false;
            foreach (var cost in GetUpgradeCost(state, furniture))
            {
                if (state.GetAvailableItemCount(cost.Key) < cost.Value)
                    return false;
            }
            return true;
        }

        /// <summary>Consume materiales, aumenta un nivel y actualiza la capacidad si se mejora la estantería.</summary>
        public bool Upgrade(GameState state, BaseFurniture furniture)
        {
            if (!state.IsAtBase || !state.PlayerStats.IsAlive || !CanUpgrade(state, furniture))
                return false;

            var cost = GetUpgradeCost(state, furniture);
            if (!state.TryConsumeAvailable(cost))
                return false;

            int newLevel = GetLevel(state, furniture) + 1;
            state.FurnitureLevels[furniture] = newLevel;
            if (furniture == BaseFurniture.StorageRack)
                state.BaseStorage.SetCapacity(GetStorageCapacity(newLevel));
            state.AddLog($"Mejoraste {FurnitureNames[furniture]} al nivel {newLevel}.");
            return true;
        }

        /// <summary>Usa cama, cafetera o botiquín de pared y avanza el tiempo correspondiente.</summary>
        public bool Use(GameState state, BaseFurniture furniture)
        {
            if (!state.IsAtBase || !state.PlayerStats.IsAlive || GetLevel(state, furniture) <= 0)
                return false;

            int level = GetLevel(state, furniture);
            switch (furniture)
            {
                case BaseFurniture.Bed:
                    state.PlayerStats.ModifyHealth(10f + level * 5f);
                    state.PlayerStats.ModifyEnergy(20f + level * 5f);
                    state.PlayerStats.ModifySanity(5f * level);
                    state.AddLog($"Dormiste en la cama médica: +{10 + level * 5} salud, +{20 + level * 5} energía y +{5 * level} cordura.");
                    _timeSystem.AdvanceTime(state, 4);
                    return true;
                case BaseFurniture.CoffeeMachine:
                    if (state.PlayerStats.Sanity >= 100f && state.PlayerStats.Energy >= 100f)
                    {
                        state.AddLog("Tu cordura y energía están al máximo; guarda los granos de café.");
                        return false;
                    }
                    if (state.GetAvailableItemCount(ResourceItem.CoffeeBeans) <= 0)
                    {
                        state.AddLog("No tienes granos de café para usar la cafetera.");
                        return false;
                    }
                    state.TryConsumeAvailable(new Dictionary<ResourceItem, int> { [ResourceItem.CoffeeBeans] = 1 });
                    state.PlayerStats.ModifySanity(15f + level * 5f);
                    state.PlayerStats.ModifyEnergy(5f);
                    state.AddLog($"Tomaste café: +{15 + level * 5} cordura y +5 energía.");
                    _timeSystem.AdvanceTime(state, 1);
                    return true;
                case BaseFurniture.MedicalCabinet:
                    if (state.PlayerStats.Infection <= 0f)
                    {
                        state.AddLog("No tienes infección que tratar; conserva los antivirales.");
                        return false;
                    }
                    if (state.GetAvailableItemCount(ResourceItem.Antivirals) <= 0)
                    {
                        state.AddLog("No tienes antivirales para el botiquín de pared.");
                        return false;
                    }
                    state.TryConsumeAvailable(new Dictionary<ResourceItem, int> { [ResourceItem.Antivirals] = 1 });
                    float infectionBefore = state.PlayerStats.Infection;
                    state.PlayerStats.ModifyInfection(-(15f + level * 10f));
                    state.AddLog($"Tratamiento aplicado: infección -{infectionBefore - state.PlayerStats.Infection:0}.");
                    _timeSystem.AdvanceTime(state, 2);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Oxígeno adicional que recupera el reciclador pasivamente por hora.</summary>
        public float GetOxygenBonus(GameState state) =>
            Math.Max(0, GetLevel(state, BaseFurniture.AirRecycler) - 1);

        /// <summary>Devuelve el límite exacto de objetos para cada nivel de estantería.</summary>
        public static int GetStorageCapacity(int level) => level switch
        {
            1 => 50,
            2 => 75,
            3 => 100,
            _ => 0
        };

        /// <summary>Devuelve el nombre visible del tipo de mueble.</summary>
        public static string GetName(BaseFurniture furniture) => FurnitureNames[furniture];

        /// <summary>Describe el efecto y los requisitos de uso del nivel actual del mueble.</summary>
        public static string GetEffect(BaseFurniture furniture, int level)
        {
            return furniture switch
            {
                BaseFurniture.CraftingTable => level == 0
                    ? "Instálala para desbloquear recetas de taller. Cada nivel habilita recetas más avanzadas."
                    : $"Desbloquea recetas hasta nivel {level}; cada nivel extra también aumenta los lotes de varias recetas.",
                BaseFurniture.Bed => $"Al usarla: +{10 + level * 5} salud, +{20 + level * 5} energía y +{5 * level} cordura (4 h).",
                BaseFurniture.AirRecycler => level == 0
                    ? "Instálalo para recuperar oxígeno más rápido; cada nivel después del primero suma +1 O2/h sin eventos."
                    : $"Aumenta la regeneración pasiva de oxígeno en {Math.Max(0, level - 1)} por hora.",
                BaseFurniture.CoffeeMachine => level == 0
                    ? "Instala cafetera; requiere granos de café para recuperar cordura y energía."
                    : $"Consume 1 café: +{15 + level * 5} cordura y +5 energía (1 h).",
                BaseFurniture.MedicalCabinet => level == 0
                    ? "Instala un botiquín de pared; requiere antivirales para tratar la infección."
                    : $"Consume 1 antiviral y reduce {15 + level * 10} de infección (2 h).",
                BaseFurniture.StorageRack => level == 0
                    ? "Estantería de base para guardar los recursos que traes de expedición. Capacidad: 50 objetos al nivel 1."
                    : $"Almacena {GetStorageCapacity(level)} objetos en total; el nivel {level} aumenta la capacidad de la estantería.",
                _ => ""
            };
        }
    }
}
