namespace OxygenInDecrease.Models
{
    /// <summary>Representa una pila de un único tipo de objeto en un espacio del inventario.</summary>
    public class InventorySlot
    {
        /// <summary>Tipo de objeto que ocupa este espacio.</summary>
        public ResourceItem Item { get; init; }
        /// <summary>Cantidad de unidades en la pila; armas y mochilas se apilan de una en una.</summary>
        public int Quantity { get; init; }
    }
}
