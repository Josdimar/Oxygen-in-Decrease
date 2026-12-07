// Core/GameState.cs
using System.Collections.Generic;
using OxygenInDecrease.Models;

namespace OxygenInDecrease.Core
{
    /// <summary>Estado mutable de una partida: jugador, base, inventario, progreso del mapa e historial.</summary>
    public class GameState
    {
        /// <summary>Día actual de la partida; comienza en el día uno.</summary>
        public int Day { get; set; } = 1;
        /// <summary>Hora actual en formato de 24 horas.</summary>
        public int Hour { get; set; } = 8; // 0 a 23
        /// <summary>Salud, oxígeno, energía, cordura e infección del jugador.</summary>
        public SurvivalStats PlayerStats { get; set; } = new();

        // Estado de los sistemas de la estación (afectados por eventos)
        /// <summary>Indica si hay energía eléctrica para los sistemas de la base.</summary>
        public bool HasPower { get; set; } = true;
        /// <summary>Indica si funciona el generador de oxígeno.</summary>
        public bool IsOxygenGeneratorWorking { get; set; } = true;
        /// <summary>Indica si está activa la penalización de una tormenta solar.</summary>
        public bool IsSolarStormActive { get; set; } = false;

        /// <summary>Objetos que transporta el jugador durante las expediciones.</summary>
        public Inventory Inventory { get; } = new();
        /// <summary>Almacén común de la base; comienza con los 50 objetos de una estantería nivel 1.</summary>
        public BaseStorage BaseStorage { get; } = new(50);
        /// <summary>Accesor para consultar o actualizar la cantidad transportada de chatarra.</summary>
        public int Scrap { get => Inventory.Get(ResourceItem.Scrap); set => Inventory.Set(ResourceItem.Scrap, value); }
        /// <summary>Cantidad transportada de raciones.</summary>
        public int Rations { get => Inventory.Get(ResourceItem.Rations); set => Inventory.Set(ResourceItem.Rations, value); }
        /// <summary>Cantidad transportada de botiquines.</summary>
        public int Medkits { get => Inventory.Get(ResourceItem.Medkits); set => Inventory.Set(ResourceItem.Medkits, value); }
        /// <summary>Arma elegida automáticamente según munición, prioridad melee y disponibilidad.</summary>
        public ResourceItem? EquippedWeapon => Inventory.GetPreferredWeapon();
        /// <summary>Durabilidad de armadura disponible para absorber daño.</summary>
        public int ArmorDurability { get; set; }
        /// <summary>Puntuación obtenida por tiempo, encuentros, salas y desbloqueos.</summary>
        public long Score { get; set; }
        /// <summary>Horas completas de juego transcurridas desde el inicio a las 08:00 del primer día.</summary>
        public int SurvivedHours => Math.Max(0, (Day - 1) * 24 + Hour - 8);
        /// <summary>Nivel de mejora actual de cada mueble de la base.</summary>
        public Dictionary<BaseFurniture, int> FurnitureLevels { get; } = new()
        {
            [BaseFurniture.CraftingTable] = 1,
            [BaseFurniture.Bed] = 1,
            [BaseFurniture.AirRecycler] = 1,
            [BaseFurniture.CoffeeMachine] = 0,
            [BaseFurniture.MedicalCabinet] = 0,
            [BaseFurniture.StorageRack] = 1
        };
        /// <summary>Sala activa sin resolver; null si no hay encuentro.</summary>
        public RoomEncounter? CurrentRoom { get; set; }
        /// <summary>Indica si el jugador está en la base y no en una expedición.</summary>
        public bool IsAtBase { get; set; } = true;
        /// <summary>Identificador del nodo seleccionado; null mientras está en la base.</summary>
        public string? CurrentNodeId { get; set; }
        /// <summary>Progreso de investigación y desbloqueo persistente de los nodos.</summary>
        public Dictionary<string, NodeProgress> NodeProgress { get; } = new()
        {
            ["perimeter"] = new NodeProgress { IsUnlocked = true },
            ["laboratory"] = new NodeProgress(),
            ["maintenance"] = new NodeProgress(),
            ["communications"] = new NodeProgress()
        };

        // Registro de eventos activos y bitácora de mensajes para la UI
        /// <summary>Eventos activos que afectan a la estación y sus horas restantes.</summary>
        public List<(WorldEvent EventData, int RemainingHours)> ActiveEvents { get; } = new();
        /// <summary>Bitácora visible ordenada de más reciente a más antigua, con máximo 100 entradas.</summary>
        public List<string> EventLog { get; } = new() { "Día 1: Sistemas iniciales estables. La base está operativa." };

        /// <summary>Añade un mensaje con hora y elimina el más antiguo si se supera el límite.</summary>
        public void AddLog(string message)
        {
            EventLog.Insert(0, $"[D{Day} {Hour:00}:00] {message}");
            if (EventLog.Count > 100) EventLog.RemoveAt(EventLog.Count - 1);
        }

        /// <summary>Devuelve lo transportado y, si está en la base, suma lo almacenado.</summary>
        public int GetAvailableItemCount(ResourceItem item) =>
            Inventory.Get(item) + (IsAtBase ? BaseStorage.Get(item) : 0);

        /// <summary>Consume primero el almacén y luego los suministros equivalentes de la mochila.</summary>
        public bool TryConsumeAvailable(IReadOnlyDictionary<ResourceItem, int> costs)
        {
            if (costs.Any(cost => cost.Value < 0 || GetAvailableItemCount(cost.Key) < cost.Value))
                return false;

            foreach (var cost in costs)
            {
                int fromStorage = IsAtBase ? Math.Min(BaseStorage.Get(cost.Key), cost.Value) : 0;
                int fromInventory = cost.Value - fromStorage;
                BaseStorage.Remove(cost.Key, fromStorage);
                Inventory.Set(cost.Key, Inventory.Get(cost.Key) - fromInventory);
            }
            return true;
        }

        /// <summary>Comprueba el espacio de almacén y mochila después de consumir los ingredientes.</summary>
        public bool CanAddAtBaseAfterConsuming(
            ResourceItem item,
            int amount,
            IReadOnlyDictionary<ResourceItem, int> consumed)
        {
            if (!IsAtBase || consumed.Any(cost => cost.Value < 0 || GetAvailableItemCount(cost.Key) < cost.Value))
                return false;

            int removedFromStorage = consumed.Sum(cost => Math.Min(BaseStorage.Get(cost.Key), cost.Value));
            int storageFreeAfterConsumption =
                Math.Max(0, BaseStorage.Capacity - BaseStorage.UsedCapacity + removedFromStorage);
            var backpackCosts = consumed.ToDictionary(
                cost => cost.Key,
                cost => cost.Value - Math.Min(BaseStorage.Get(cost.Key), cost.Value));
            int backpackCapacity = Inventory.GetAddCapacityAfterConsuming(item, backpackCosts);
            long totalCapacity = (long)storageFreeAfterConsumption + backpackCapacity;
            return amount <= totalCapacity;
        }

        /// <summary>Guarda primero el objeto en la base y lleva en la mochila lo que no quepa.</summary>
        public int AddAtBase(ResourceItem item, int amount)
        {
            if (!IsAtBase)
                return Inventory.Add(item, amount);

            int stored = BaseStorage.Add(item, amount);
            return stored + Inventory.Add(item, amount - stored);
        }

        /// <summary>Deposita los objetos transportados hasta llenar la capacidad del almacén.</summary>
        public int DepositCarriedItems()
        {
            if (!IsAtBase) return 0;

            int depositedTotal = 0;
            foreach (var item in Inventory.GetItems())
            {
                int deposited = BaseStorage.Add(item.Key, item.Value);
                if (deposited <= 0) continue;
                Inventory.Set(item.Key, item.Value - deposited);
                depositedTotal += deposited;
            }
            return depositedTotal;
        }

        /// <summary>Retira del almacén tantas unidades de un objeto como quepan en la mochila.</summary>
        public int WithdrawFromBase(ResourceItem item, int amount)
        {
            if (!IsAtBase || amount <= 0) return 0;
            int transferable = Math.Min(amount, Math.Min(BaseStorage.Get(item), Inventory.GetAddCapacity(item)));
            int added = Inventory.Add(item, transferable);
            BaseStorage.Remove(item, added);
            return added;
        }
    }
}