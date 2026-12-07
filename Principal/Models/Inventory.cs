using System.Collections.Generic;
using System;
using System.Linq;

namespace OxygenInDecrease.Models
{
    /// <summary>Gestiona objetos transportados y el equipo asignado a cada categoría.</summary>
    public class Inventory
    {
        private readonly Dictionary<ResourceItem, int> _items = new();
        /// <summary>Arma melee actualmente asignada a su slot de equipo.</summary>
        public ResourceItem? EquippedMeleeWeapon { get; private set; }
        /// <summary>Arma a distancia actualmente asignada a su slot de equipo.</summary>
        public ResourceItem? EquippedRangedWeapon { get; private set; }
        /// <summary>Mochila equipada; no ocupa un slot del inventario mientras se lleva puesta.</summary>
        public ResourceItem? EquippedBackpack { get; private set; }
        /// <summary>Armadura equipada; no ocupa un slot del inventario mientras se lleva puesta.</summary>
        public ResourceItem? EquippedArmor { get; private set; }
        /// <summary>Progresión derivada de la mochila equipada: 0 sin mochila, 2 rústica y 3 avanzada.</summary>
        public int BackpackLevel => EquippedBackpack switch
        {
            ResourceItem.RusticBackpack => 2,
            ResourceItem.Backpack => 3,
            _ => 0
        };
        /// <summary>Slots totales disponibles; la mochila equipada amplía los 12 slots iniciales.</summary>
        public int MaxSlots => 12 + (BackpackLevel == 2 ? 16 : BackpackLevel == 3 ? 24 : 0);
        /// <summary>Slots ocupados considerando el tamaño de pila de cada objeto.</summary>
        public int UsedSlots => _items.Sum(item => GetSlotCount(item.Key, item.Value));
        /// <summary>
        /// Arma elegida automáticamente: distancia si tiene munición, si no melee y, en último lugar, puños.
        /// </summary>
        public ResourceItem? GetPreferredWeapon()
        {
            if (EquippedRangedWeapon.HasValue)
            {
                ResourceItem? ammo = EquippedRangedWeapon.Value switch
                {
                    ResourceItem.WeaponPistol => ResourceItem.Ammunition,
                    ResourceItem.WeaponShotgun => ResourceItem.ShotgunShells,
                    _ => null
                };
                if (ammo.HasValue && Get(ammo.Value) > 0)
                    return EquippedRangedWeapon;
            }

            return EquippedMeleeWeapon;
        }

        /// <summary>Devuelve la cantidad transportada o cero si no existe.</summary>
        public int Get(ResourceItem item) => _items.TryGetValue(item, out int amount) ? amount : 0;

        /// <summary>Establece la cantidad transportada; un valor no positivo elimina el objeto.</summary>
        public void Set(ResourceItem item, int amount)
        {
            if (amount <= 0)
                _items.Remove(item);
            else
                _items[item] = amount;
        }

        /// <summary>Añade tantas unidades como quepan y devuelve las aceptadas.</summary>
        public int Add(ResourceItem item, int amount)
        {
            if (amount <= 0) return 0;

            int current = Get(item);
            if (IsWeightless(item))
            {
                int weightlessAdded = Math.Min(amount, int.MaxValue - current);
                if (weightlessAdded > 0)
                    Set(item, current + weightlessAdded);
                return weightlessAdded;
            }

            int stackSize = GetStackSize(item);
            int availableSlots = Math.Max(0, MaxSlots - UsedSlots);
            int availableInExistingStack = current % stackSize == 0 ? 0 : stackSize - current % stackSize;
            int capacity = availableInExistingStack + availableSlots * stackSize;
            int added = Math.Min(amount, capacity);
            if (added > 0)
                Set(item, current + added);
            return added;
        }

        /// <summary>Comprueba si la cantidad cabe sin modificar el inventario.</summary>
        public bool CanAdd(ResourceItem item, int amount) =>
            amount >= 0 && amount <= GetAddCapacity(item);

        /// <summary>Comprueba el espacio disponible después de retirar los materiales indicados.</summary>
        public bool CanAddAfterConsuming(
            ResourceItem item,
            int amount,
            IReadOnlyDictionary<ResourceItem, int> consumed)
        {
            return amount >= 0 && amount <= GetAddCapacityAfterConsuming(item, consumed);
        }

        /// <summary>Calcula la cantidad máxima que cabe después de consumir los materiales indicados.</summary>
        public int GetAddCapacityAfterConsuming(
            ResourceItem item,
            IReadOnlyDictionary<ResourceItem, int> consumed)
        {
            if (consumed.Any(cost => cost.Value < 0 || Get(cost.Key) < cost.Value))
                return 0;

            int usedSlotsAfterConsumption = _items.Sum(entry =>
            {
                int remaining = entry.Value - (consumed.TryGetValue(entry.Key, out int cost) ? cost : 0);
                return remaining > 0 ? GetSlotCount(entry.Key, remaining) : 0;
            });
            int slotsAfterConsumption = Math.Max(0, MaxSlots - usedSlotsAfterConsumption);
            int itemAmountAfterConsumption = Math.Max(
                0,
                Get(item) - (consumed.TryGetValue(item, out int itemCost) ? itemCost : 0));
            if (IsWeightless(item))
                return int.MaxValue - itemAmountAfterConsumption;

            int stackSize = GetStackSize(item);
            int freeInExistingStack = itemAmountAfterConsumption % stackSize == 0
                ? 0
                : stackSize - itemAmountAfterConsumption % stackSize;
            return freeInExistingStack + slotsAfterConsumption * stackSize;
        }

        /// <summary>Devuelve la cantidad adicional máxima que cabe de un objeto.</summary>
        public int GetAddCapacity(ResourceItem item)
        {
            int current = Get(item);
            if (IsWeightless(item))
                return int.MaxValue - current;

            int stackSize = GetStackSize(item);
            int freeSlots = Math.Max(0, MaxSlots - UsedSlots);
            int freeInCurrentStack = current % stackSize == 0 ? 0 : stackSize - current % stackSize;
            return freeInCurrentStack + freeSlots * stackSize;
        }

        /// <summary>Genera slots ordenados por tipo de objeto y completa la capacidad con espacios vacíos.</summary>
        public IReadOnlyList<InventorySlot?> GetSlots()
        {
            var slots = new List<InventorySlot?>(MaxSlots);
            foreach (var item in _items.OrderBy(pair => pair.Key))
            {
                if (IsWeightless(item.Key))
                    continue;

                int remaining = item.Value;
                int stackSize = GetStackSize(item.Key);
                while (remaining > 0)
                {
                    int stackAmount = Math.Min(remaining, stackSize);
                    slots.Add(new InventorySlot { Item = item.Key, Quantity = stackAmount });
                    remaining -= stackAmount;
                }
            }

            while (slots.Count < MaxSlots)
                slots.Add(null);
            return slots;
        }

        /// <summary>Devuelve una copia de las cantidades para impedir cambios externos al diccionario.</summary>
        public IReadOnlyDictionary<ResourceItem, int> GetItems() =>
            new Dictionary<ResourceItem, int>(_items);

        /// <summary>Descarta una unidad del slot; devuelve 0 si el índice no es válido o está vacío.</summary>
        public int RemoveFromSlot(int slotIndex)
        {
            if (slotIndex < 0) return 0;
            var slots = GetSlots();
            if (slotIndex >= slots.Count || slots[slotIndex] == null) return 0;
            var slot = slots[slotIndex]!;
            Set(slot.Item, Get(slot.Item) - 1);
            return 1;
        }

        /// <summary>Equipa un arma desde la mochila y guarda la que ocupaba el slot de su categoría.</summary>
        public bool EquipWeapon(ResourceItem weapon)
        {
            bool isMelee = IsMeleeWeapon(weapon);
            bool isRanged = IsRangedWeapon(weapon);
            if ((!isMelee && !isRanged) || Get(weapon) <= 0)
                return false;

            ResourceItem? previous = isMelee ? EquippedMeleeWeapon : EquippedRangedWeapon;
            if (previous == weapon)
                return false;

            var originalItems = new Dictionary<ResourceItem, int>(_items);
            Set(weapon, Get(weapon) - 1);
            if (isMelee)
                EquippedMeleeWeapon = weapon;
            else
                EquippedRangedWeapon = weapon;

            if (previous.HasValue && Add(previous.Value, 1) != 1)
            {
                RestoreItems(originalItems);
                if (isMelee)
                    EquippedMeleeWeapon = previous;
                else
                    EquippedRangedWeapon = previous;
                return false;
            }

            return true;
        }

        /// <summary>Guarda en la mochila el arma melee equipada si hay espacio.</summary>
        public bool UnequipMeleeWeapon() => UnequipWeapon(isMelee: true);

        /// <summary>Guarda en la mochila el arma a distancia equipada si hay espacio.</summary>
        public bool UnequipRangedWeapon() => UnequipWeapon(isMelee: false);

        /// <summary>Equipa una mochila disponible y devuelve a la mochila de objetos la anterior.</summary>
        public bool EquipBackpack(ResourceItem backpack)
        {
            if (backpack is not (ResourceItem.RusticBackpack or ResourceItem.Backpack) ||
                Get(backpack) <= 0 ||
                EquippedBackpack == backpack)
                return false;

            var originalItems = new Dictionary<ResourceItem, int>(_items);
            ResourceItem? originalBackpack = EquippedBackpack;
            Set(backpack, Get(backpack) - 1);
            EquippedBackpack = backpack;

            if (originalBackpack.HasValue && Add(originalBackpack.Value, 1) != 1 ||
                UsedSlots > MaxSlots)
            {
                RestoreItems(originalItems);
                EquippedBackpack = originalBackpack;
                return false;
            }

            return true;
        }

        /// <summary>Guarda la mochila equipada en el inventario si su capacidad actual permite hacerlo.</summary>
        public bool UnequipBackpack()
        {
            if (!EquippedBackpack.HasValue)
                return false;

            ResourceItem backpack = EquippedBackpack.Value;
            var originalItems = new Dictionary<ResourceItem, int>(_items);
            EquippedBackpack = null;
            if (UsedSlots > MaxSlots || Add(backpack, 1) != 1 || UsedSlots > MaxSlots)
            {
                RestoreItems(originalItems);
                EquippedBackpack = backpack;
                return false;
            }

            return true;
        }

        /// <summary>Equipa una armadura disponible y devuelve al inventario la que ocupaba el slot.</summary>
        public bool EquipArmor(ResourceItem armor)
        {
            if (!IsArmor(armor) || Get(armor) <= 0 || EquippedArmor == armor)
                return false;

            var originalItems = new Dictionary<ResourceItem, int>(_items);
            ResourceItem? originalArmor = EquippedArmor;
            Set(armor, Get(armor) - 1);
            EquippedArmor = armor;

            if (originalArmor.HasValue && Add(originalArmor.Value, 1) != 1)
            {
                RestoreItems(originalItems);
                EquippedArmor = originalArmor;
                return false;
            }

            return true;
        }

        /// <summary>Guarda la armadura equipada en el inventario si hay espacio.</summary>
        public bool UnequipArmor()
        {
            if (!EquippedArmor.HasValue)
                return false;

            ResourceItem armor = EquippedArmor.Value;
            if (Add(armor, 1) != 1)
                return false;

            EquippedArmor = null;
            return true;
        }

        /// <summary>Guarda en el inventario el arma de la categoría indicada y actualiza el arma activa.</summary>
        private bool UnequipWeapon(bool isMelee)
        {
            ResourceItem? weapon = isMelee ? EquippedMeleeWeapon : EquippedRangedWeapon;
            if (!weapon.HasValue || Add(weapon.Value, 1) != 1)
                return false;

            if (isMelee)
                EquippedMeleeWeapon = null;
            else
                EquippedRangedWeapon = null;

            return true;
        }

        /// <summary>Restaura una copia anterior de las cantidades tras cancelar un cambio de equipo.</summary>
        private void RestoreItems(IReadOnlyDictionary<ResourceItem, int> items)
        {
            _items.Clear();
            foreach (var item in items)
                _items[item.Key] = item.Value;
        }

        /// <summary>Indica si el arma pertenece a la categoría melee.</summary>
        public static bool IsMeleeWeapon(ResourceItem item) =>
            item is ResourceItem.WeaponPipe or ResourceItem.WeaponBlade or ResourceItem.WeaponMachete;

        /// <summary>Indica si el arma pertenece a la categoría a distancia.</summary>
        public static bool IsRangedWeapon(ResourceItem item) =>
            item is ResourceItem.WeaponPistol or ResourceItem.WeaponShotgun;

        /// <summary>Indica si el objeto es una pieza de armadura equipable.</summary>
        public static bool IsArmor(ResourceItem item) =>
            item is ResourceItem.ArmorTier2 or ResourceItem.ArmorTier3;

        /// <summary>Calcula cuántos slots ocupa una cantidad dada de un tipo de objeto.</summary>
        private static int GetSlotCount(ResourceItem item, int amount) =>
            IsWeightless(item) ? 0 : (amount + GetStackSize(item) - 1) / GetStackSize(item);

        /// <summary>Devuelve el tamaño máximo de pila; armas, armaduras y mochilas no se apilan.</summary>
        private static int GetStackSize(ResourceItem item) =>
            IsMeleeWeapon(item) || IsRangedWeapon(item) || IsArmor(item) ||
            item is ResourceItem.Backpack or ResourceItem.RusticBackpack
                ? 1
                : 5;

        /// <summary>Indica qué munición se guarda sin ocupar capacidad de la mochila.</summary>
        private static bool IsWeightless(ResourceItem item) =>
            item is ResourceItem.Ammunition or ResourceItem.ShotgunShells;

        /// <summary>Consume todos los objetos solicitados solo si están disponibles.</summary>
        public bool TryConsume(IReadOnlyDictionary<ResourceItem, int> costs)
        {
            foreach (var cost in costs)
            {
                if (cost.Value < 0 || Get(cost.Key) < cost.Value)
                    return false;
            }

            foreach (var cost in costs)
                Set(cost.Key, Get(cost.Key) - cost.Value);

            return true;
        }
    }
}
