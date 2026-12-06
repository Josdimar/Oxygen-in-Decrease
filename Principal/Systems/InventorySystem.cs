using OxygenInDecrease.Core;
using OxygenInDecrease.Models;

namespace OxygenInDecrease.Systems
{
    /// <summary>Valida el uso de objetos y aplica efectos de consumibles y equipo.</summary>
    public class InventorySystem
    {
        private readonly TimeSimulationSystem _timeSystem;

        /// <summary>Crea el sistema de objetos con la simulación temporal de los consumibles.</summary>
        public InventorySystem(TimeSimulationSystem timeSystem)
        {
            _timeSystem = timeSystem;
        }

        /// <summary>Usa un objeto disponible si el contexto actual lo permite; si no, devuelve false.</summary>
        public bool Use(GameState state, ResourceItem item)
        {
            if (!state.PlayerStats.IsAlive || !CanUse(state, item) || state.GetAvailableItemCount(item) == 0)
                return false;

            if (IsWeapon(item))
            {
                if (!state.Inventory.EquipWeapon(item))
                    return false;
                string slot = Inventory.IsMeleeWeapon(item) ? "melee" : "a distancia";
                state.AddLog($"Asignaste {CraftingSystem.GetItemName(item)} al slot de armas {slot}.");
                return true;
            }

            if (item is ResourceItem.Backpack or ResourceItem.RusticBackpack)
            {
                if (!state.Inventory.EquipBackpack(item))
                    return false;
                state.AddLog($"Equipaste {CraftingSystem.GetItemName(item)}: capacidad de {state.Inventory.MaxSlots} slots.");
                return true;
            }

            if (Inventory.IsArmor(item))
            {
                if (!state.Inventory.EquipArmor(item))
                    return false;
                state.AddLog(
                    $"Equipaste {CraftingSystem.GetItemName(item)}: reduce {GetArmorDamageReduction(item):P0} el daño recibido.");
                return true;
            }

            if (!state.TryConsumeAvailable(new Dictionary<ResourceItem, int> { [item] = 1 }))
                return false;
            switch (item)
            {
                case ResourceItem.Rations:
                    state.PlayerStats.ModifyEnergy(30f);
                    state.AddLog("Consumiste una ración: +30 energía.");
                    break;
                case ResourceItem.Medkits:
                    state.PlayerStats.ModifyHealth(35f);
                    state.AddLog("Usaste un botiquín: +35 salud.");
                    break;
                case ResourceItem.OxygenCanisters:
                    state.PlayerStats.ModifyOxygen(40f);
                    state.AddLog("Usaste un cilindro: +40 oxígeno.");
                    break;
                case ResourceItem.OxygenFilters:
                    state.IsOxygenGeneratorWorking = true;
                    state.PlayerStats.ModifyOxygen(15f);
                    state.AddLog("Instalaste un filtro: generador de oxígeno reparado, +15 oxígeno.");
                    break;
                case ResourceItem.Batteries:
                    state.HasPower = true;
                    state.AddLog("Instalaste una batería: energía de la base restablecida.");
                    break;
                case ResourceItem.RepairKits:
                    if (!state.IsOxygenGeneratorWorking)
                    {
                        state.IsOxygenGeneratorWorking = true;
                        state.AddLog("Usaste un kit: generador de oxígeno reparado.");
                    }
                    else
                    {
                        state.HasPower = true;
                        state.AddLog("Usaste un kit: sistema eléctrico de la base reparado.");
                    }
                    break;
                case ResourceItem.ArmorPlates:
                    state.ArmorDurability = Math.Min(50, state.ArmorDurability + 25);
                    state.AddLog($"Aplicaste un kit de placas: absorción disponible {state.ArmorDurability}.");
                    break;
                case ResourceItem.Stimulants:
                    state.PlayerStats.ModifyEnergy(35f);
                    state.PlayerStats.ModifySanity(15f);
                    state.AddLog("Usaste estimulantes: +35 energía y +15 cordura.");
                    break;
                default:
                    return false;
            }

            _timeSystem.AdvanceTime(state, 1);
            return true;
        }

        /// <summary>Comprueba si un objeto puede utilizarse según el estado del jugador, la base y el encuentro.</summary>
        public static bool CanUse(GameState state, ResourceItem item) => item switch
        {
            ResourceItem.Rations => state.GetAvailableItemCount(item) > 0 && state.PlayerStats.Energy < 100f,
            ResourceItem.Medkits => state.GetAvailableItemCount(item) > 0 && state.PlayerStats.Health < 100f,
            ResourceItem.OxygenCanisters => state.GetAvailableItemCount(item) > 0 && state.PlayerStats.Oxygen < 100f,
            ResourceItem.OxygenFilters => state.IsAtBase && !state.IsOxygenGeneratorWorking,
            ResourceItem.Batteries => state.IsAtBase && !state.HasPower,
            ResourceItem.RepairKits => state.IsAtBase && (!state.HasPower || !state.IsOxygenGeneratorWorking),
            ResourceItem.ArmorPlates => state.ArmorDurability < 50,
            ResourceItem.Stimulants => state.PlayerStats.Energy < 100f || state.PlayerStats.Sanity < 100f,
            ResourceItem.Grenades => state.CurrentRoom != null && state.CurrentRoom.Enemies.Count > 0,
            ResourceItem.Backpack or ResourceItem.RusticBackpack =>
                state.Inventory.Get(item) > 0 && state.Inventory.EquippedBackpack != item,
            ResourceItem.ArmorTier2 or ResourceItem.ArmorTier3 =>
                state.Inventory.Get(item) > 0 && state.Inventory.EquippedArmor != item,
            ResourceItem.WeaponPipe or ResourceItem.WeaponBlade or ResourceItem.WeaponMachete
                or ResourceItem.WeaponPistol or ResourceItem.WeaponShotgun =>
                state.Inventory.Get(item) > 0 &&
                (Inventory.IsMeleeWeapon(item)
                    ? state.Inventory.EquippedMeleeWeapon != item
                    : state.Inventory.EquippedRangedWeapon != item),
            _ => false
        };

        /// <summary>Indica si el objeto es un arma equipable.</summary>
        public static bool IsWeapon(ResourceItem item) =>
            Inventory.IsMeleeWeapon(item) || Inventory.IsRangedWeapon(item);

        /// <summary>Indica si el objeto ocupa uno de los slots de equipo.</summary>
        public static bool IsEquipment(ResourceItem item) =>
            IsWeapon(item) || Inventory.IsArmor(item) ||
            item is ResourceItem.Backpack or ResourceItem.RusticBackpack;

        /// <summary>Devuelve la fracción del daño que reduce la armadura equipada.</summary>
        public static float GetArmorDamageReduction(ResourceItem? armor) => armor switch
        {
            ResourceItem.ArmorTier2 => 0.25f,
            ResourceItem.ArmorTier3 => 0.4f,
            _ => 0f
        };

        /// <summary>Devuelve el daño base del arma equipada o del ataque sin arma.</summary>
        public static int GetWeaponDamage(ResourceItem? weapon) => weapon switch
        {
            ResourceItem.WeaponPipe => 18,
            ResourceItem.WeaponBlade => 28,
            ResourceItem.WeaponMachete => 38,
            ResourceItem.WeaponPistol => 32,
            ResourceItem.WeaponShotgun => 46,
            _ => 10
        };

        /// <summary>Devuelve la munición necesaria para un arma de fuego o null si no requiere.</summary>
        public static ResourceItem? GetRequiredAmmo(ResourceItem? weapon) => weapon switch
        {
            ResourceItem.WeaponPistol => ResourceItem.Ammunition,
            ResourceItem.WeaponShotgun => ResourceItem.ShotgunShells,
            _ => null
        };
    }
}
