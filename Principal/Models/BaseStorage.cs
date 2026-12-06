using System;
using System.Collections.Generic;
using System.Linq;

namespace OxygenInDecrease.Models
{
    /// <summary>
    /// Gestiona los suministros compartidos de la base; la capacidad cuenta unidades, no slots.
    /// </summary>
    public class BaseStorage
    {
        private readonly Dictionary<ResourceItem, int> _items = new();

        /// <summary>Crea un almacén compartido con la capacidad de objetos indicada.</summary>
        public BaseStorage(int capacity)
        {
            Capacity = Math.Max(0, capacity);
        }

        /// <summary>Número máximo de objetos individuales que puede guardar la base.</summary>
        public int Capacity { get; private set; }

        /// <summary>Número de objetos individuales guardados actualmente.</summary>
        public int UsedCapacity => _items.Values.Sum();

        /// <summary>Devuelve la cantidad almacenada de un recurso.</summary>
        public int Get(ResourceItem item) =>
            _items.TryGetValue(item, out int amount) ? amount : 0;

        /// <summary>Añade tantas unidades como quepan y devuelve la cantidad aceptada.</summary>
        public int Add(ResourceItem item, int amount)
        {
            int accepted = Math.Min(Math.Max(0, amount), Math.Max(0, Capacity - UsedCapacity));
            if (accepted > 0)
                Set(item, Get(item) + accepted);
            return accepted;
        }

        /// <summary>Retira las unidades solicitadas si están disponibles.</summary>
        public bool Remove(ResourceItem item, int amount)
        {
            if (amount < 0 || Get(item) < amount)
                return false;
            Set(item, Get(item) - amount);
            return true;
        }

        /// <summary>Devuelve una copia de las cantidades para evitar cambios externos al almacén.</summary>
        public IReadOnlyDictionary<ResourceItem, int> GetItems() =>
            new Dictionary<ResourceItem, int>(_items);

        /// <summary>Consume de forma atómica los materiales de una receta o mejora.</summary>
        public bool TryConsume(IReadOnlyDictionary<ResourceItem, int> costs)
        {
            if (costs.Any(cost => cost.Value < 0 || Get(cost.Key) < cost.Value))
                return false;

            foreach (var cost in costs)
                Set(cost.Key, Get(cost.Key) - cost.Value);
            return true;
        }

        /// <summary>Amplía la capacidad sin alterar las cantidades guardadas.</summary>
        public void SetCapacity(int capacity)
        {
            if (capacity < UsedCapacity)
                throw new InvalidOperationException("La capacidad no puede ser menor que los objetos ya almacenados.");
            Capacity = Math.Max(0, capacity);
        }

        /// <summary>Actualiza internamente una cantidad y elimina entradas vacías.</summary>
        private void Set(ResourceItem item, int amount)
        {
            if (amount <= 0)
                _items.Remove(item);
            else
                _items[item] = amount;
        }
    }
}
