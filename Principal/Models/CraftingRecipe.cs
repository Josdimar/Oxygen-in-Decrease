using System.Collections.Generic;

namespace OxygenInDecrease.Models
{
    /// <summary>Define materiales, resultado y nivel de taller necesario para una fabricación.</summary>
    public class CraftingRecipe
    {
        /// <summary>Identificador estable utilizado por la interfaz para seleccionar la receta.</summary>
        public string Id { get; init; } = "";
        /// <summary>Nombre legible que aparece en la lista de recetas.</summary>
        public string Name { get; init; } = "";
        /// <summary>Explica el uso del resultado y sus efectos en el juego.</summary>
        public string Description { get; init; } = "";
        /// <summary>Materiales consumidos al fabricar una unidad de lote.</summary>
        public Dictionary<ResourceItem, int> Costs { get; init; } = new();
        /// <summary>Objeto producido por la receta.</summary>
        public ResourceItem Output { get; init; }
        /// <summary>Cantidad producida, antes de aplicar el multiplicador del taller.</summary>
        public int OutputAmount { get; init; } = 1;
        /// <summary>Nivel mínimo de mesa de crafteo para fabricar el resultado.</summary>
        public int RequiredWorkshopLevel { get; init; } = 1;
    }
}
