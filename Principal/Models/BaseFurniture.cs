namespace OxygenInDecrease.Models
{
    /// <summary>Tipos de instalaciones que pueden construirse, mejorarse o utilizarse en la base.</summary>
    public enum BaseFurniture
    {
        /// <summary>Desbloquea recetas de fabricación según su nivel.</summary>
        CraftingTable,
        /// <summary>Recupera salud, energía y cordura a cambio de tiempo.</summary>
        Bed,
        /// <summary>Mejora la regeneración pasiva de oxígeno.</summary>
        AirRecycler,
        /// <summary>Consume granos para recuperar cordura y energía.</summary>
        CoffeeMachine,
        /// <summary>Consume antivirales para reducir la infección.</summary>
        MedicalCabinet,
        /// <summary>Almacena objetos y aumenta su capacidad al mejorarla.</summary>
        StorageRack
    }
}
