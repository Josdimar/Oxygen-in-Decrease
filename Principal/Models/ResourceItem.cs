namespace OxygenInDecrease.Models
{
    /// <summary>Todos los recursos, consumibles, armas y equipo que pueden guardarse en inventarios.</summary>
    public enum ResourceItem
    {
        /// <summary>Material básico para fabricar objetos y mejorar muebles.</summary>
        Scrap,
        /// <summary>Componentes electrónicos usados en equipo y sistemas de la base.</summary>
        ElectronicParts,
        /// <summary>Material flexible para equipo médico y herramientas.</summary>
        Fabric,
        /// <summary>Reactivos para fabricación y tratamientos.</summary>
        Chemicals,
        /// <summary>Ración que recupera energía.</summary>
        Rations,
        /// <summary>Consumible que recupera salud.</summary>
        Medkits,
        /// <summary>Filtro portátil que repara el generador de oxígeno.</summary>
        OxygenFilters,
        /// <summary>Batería para restablecer la energía de la estación.</summary>
        Batteries,
        /// <summary>Kit que repara el sistema de oxígeno o la energía de la base.</summary>
        RepairKits,
        /// <summary>Cilindro que restaura oxígeno al jugador.</summary>
        OxygenCanisters,
        /// <summary>Metal refinado requerido por armas y mejoras.</summary>
        Steel,
        /// <summary>Componente electrónico avanzado.</summary>
        CircuitBoards,
        /// <summary>Arma cuerpo a cuerpo que no consume munición.</summary>
        WeaponBlade,
        /// <summary>Arma de fuego que utiliza balas.</summary>
        WeaponPistol,
        /// <summary>Arma de fuego que utiliza cartuchos.</summary>
        WeaponShotgun,
        /// <summary>Munición para la pistola.</summary>
        Ammunition,
        /// <summary>Munición para la escopeta.</summary>
        ShotgunShells,
        /// <summary>Placas consumibles que añaden durabilidad defensiva.</summary>
        ArmorPlates,
        /// <summary>Consumible que recupera energía y cordura.</summary>
        Stimulants,
        /// <summary>Explosivo que daña a todos los enemigos de una sala.</summary>
        Grenades,
        /// <summary>Mochila de tier 3 que amplía el inventario a 36 slots cuando está equipada.</summary>
        Backpack,
        /// <summary>Ingrediente para usar la cafetera de la base.</summary>
        CoffeeBeans,
        /// <summary>Medicamento para tratar la infección en la base.</summary>
        Antivirals,
        /// <summary>Mochila de tier 2 que amplía el inventario a 28 slots cuando está equipada.</summary>
        RusticBackpack,
        /// <summary>Arma melee de tier 1 fabricada con una tubería y sin consumo de munición.</summary>
        WeaponPipe,
        /// <summary>Arma melee de tier 3 con mayor daño que la cuchilla improvisada.</summary>
        WeaponMachete,
        /// <summary>Armadura equipable de tier 2 que reduce el daño recibido en un 25 %.</summary>
        ArmorTier2,
        /// <summary>Armadura equipable de tier 3 que reduce el daño recibido en un 40 %.</summary>
        ArmorTier3
    }
}
