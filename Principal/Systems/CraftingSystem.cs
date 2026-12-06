using System.Collections.Generic;
using System.Linq;
using OxygenInDecrease.Core;
using OxygenInDecrease.Models;

namespace OxygenInDecrease.Systems
{
    /// <summary>Define objetos fabricables y aplica requisitos de taller, materiales y almacenamiento.</summary>
    public class CraftingSystem
    {
        /// <summary>Recetas disponibles, incluidas las bloqueadas que se muestran para indicar la progresión.</summary>
        public IReadOnlyList<CraftingRecipe> Recipes { get; } = new List<CraftingRecipe>
        {
            new CraftingRecipe
            {
                Id = "medkit",
                Name = "Botiquín",
                Description = "Botiquín consumible: úsalo desde el inventario para recuperar 35 de salud. La acción consume 1 hora.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 2,
                    [ResourceItem.Fabric] = 1,
                    [ResourceItem.Chemicals] = 1
                },
                Output = ResourceItem.Medkits
            },
            new CraftingRecipe
            {
                Id = "oxygen_filter",
                Name = "Filtro de oxígeno",
                Description = "En la base, úsalo cuando el generador de oxígeno esté averiado: lo repara y añade 15 de oxígeno. No restablece la energía eléctrica.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 2,
                    [ResourceItem.ElectronicParts] = 2
                },
                Output = ResourceItem.OxygenFilters
            },
            new CraftingRecipe
            {
                Id = "battery",
                Name = "Batería",
                Description = "En la base, úsala cuando se haya cortado la energía eléctrica. Restablece la energía de la estación, que reduce el drenaje de energía del jugador y la penalización de cordura. No repara el generador de oxígeno.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 2,
                    [ResourceItem.ElectronicParts] = 2,
                    [ResourceItem.Chemicals] = 1
                },
                Output = ResourceItem.Batteries
            },
            new CraftingRecipe
            {
                Id = "repair_kit",
                Name = "Kit de reparación",
                Description = "Kit de un solo uso para la base: repara el generador de oxígeno si está averiado; si el generador ya funciona, restablece la energía eléctrica. No se puede gastar si ambos sistemas funcionan.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 3,
                    [ResourceItem.ElectronicParts] = 1,
                    [ResourceItem.Fabric] = 1
                },
                Output = ResourceItem.RepairKits
            },
            new CraftingRecipe
            {
                Id = "oxygen_canister",
                Name = "Cilindro de oxígeno",
                Description = "Consumible portátil: úsalo desde el inventario para recuperar 40 de oxígeno. La acción consume 1 hora.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 1,
                    [ResourceItem.Chemicals] = 1,
                    [ResourceItem.ElectronicParts] = 1
                },
                Output = ResourceItem.OxygenCanisters
            },
            new CraftingRecipe
            {
                Id = "steel",
                Name = "Acero recuperado",
                Description = "Metal de fabricación, necesario para armas, armadura, munición y mejoras de muebles. Esta receta produce 2 unidades por nivel de taller 1; los niveles superiores aumentan el lote.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 2,
                    [ResourceItem.Chemicals] = 1
                },
                Output = ResourceItem.Steel,
                OutputAmount = 2
            },
            new CraftingRecipe
            {
                Id = "circuit_board",
                Name = "Placa de circuito",
                Description = "Componente electrónico avanzado usado en armas de fuego, explosivos, mejoras del reciclador y otros equipos de la base.",
                RequiredWorkshopLevel = 2,
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.ElectronicParts] = 2,
                    [ResourceItem.Scrap] = 1
                },
                Output = ResourceItem.CircuitBoards
            },
            new CraftingRecipe
            {
                Id = "pipe_weapon",
                Name = "Barra de tubería",
                Description = "Arma melee de tier 1: inflige 18 de daño sin consumir munición. Se usa si no hay un arma a distancia equipada con balas.",
                RequiredWorkshopLevel = 1,
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 3,
                    [ResourceItem.Steel] = 1,
                    [ResourceItem.Fabric] = 1
                },
                Output = ResourceItem.WeaponPipe
            },
            new CraftingRecipe
            {
                Id = "blade",
                Name = "Cuchilla improvisada",
                Description = "Arma melee de tier 2: inflige 28 de daño sin consumir munición. Se usa si no hay un arma a distancia equipada con balas.",
                RequiredWorkshopLevel = 2,
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 3,
                    [ResourceItem.Steel] = 2,
                    [ResourceItem.Fabric] = 1
                },
                Output = ResourceItem.WeaponBlade
            },
            new CraftingRecipe
            {
                Id = "machete",
                Name = "Machete de abordaje",
                Description = "Arma melee de tier 3: inflige 38 de daño sin consumir munición. Se usa si no hay un arma a distancia equipada con balas.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 5,
                    [ResourceItem.Steel] = 4,
                    [ResourceItem.CircuitBoards] = 1
                },
                Output = ResourceItem.WeaponMachete,
                RequiredWorkshopLevel = 3
            },
            new CraftingRecipe
            {
                Id = "pistol",
                Name = "Pistola de chatarra",
                Description = "Arma a distancia: inflige 32 de daño y tiene prioridad automática mientras haya balas. Cada ataque consume 1 munición; fabrica munición aparte.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 4,
                    [ResourceItem.ElectronicParts] = 2,
                    [ResourceItem.CircuitBoards] = 1,
                    [ResourceItem.Steel] = 1
                },
                Output = ResourceItem.WeaponPistol,
                RequiredWorkshopLevel = 2
            },
            new CraftingRecipe
            {
                Id = "shotgun",
                Name = "Escopeta artesanal",
                Description = "Arma a distancia pesada: inflige 46 de daño y tiene prioridad automática mientras haya cartuchos. Cada ataque consume 1 cartucho; fabrica cartuchos aparte.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 5,
                    [ResourceItem.CircuitBoards] = 2,
                    [ResourceItem.Steel] = 3
                },
                Output = ResourceItem.WeaponShotgun,
                RequiredWorkshopLevel = 3
            },
            new CraftingRecipe
            {
                Id = "ammunition",
                Name = "Munición",
                Description = "Crea 4 balas para la pistola de chatarra. Cada disparo consume 1; solo se puede utilizar con la pistola equipada.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 1,
                    [ResourceItem.ElectronicParts] = 1,
                    [ResourceItem.Steel] = 1
                },
                Output = ResourceItem.Ammunition,
                OutputAmount = 4,
                RequiredWorkshopLevel = 2
            },
            new CraftingRecipe
            {
                Id = "shotgun_shells",
                Name = "Cartuchos",
                Description = "Crea 3 cartuchos para la escopeta artesanal. Cada disparo consume 1; solo se puede utilizar con la escopeta equipada.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 1,
                    [ResourceItem.Steel] = 2
                },
                Output = ResourceItem.ShotgunShells,
                OutputAmount = 3,
                RequiredWorkshopLevel = 3
            },
            new CraftingRecipe
            {
                Id = "armor",
                Name = "Kit de placas",
                Description = "Consumible, no se equipa: añade hasta 25 puntos de durabilidad a las placas de refuerzo. Absorben daño antes de la armadura equipada y se desgastan al protegerte.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 3,
                    [ResourceItem.Steel] = 2,
                    [ResourceItem.Fabric] = 2
                },
                Output = ResourceItem.ArmorPlates,
                RequiredWorkshopLevel = 2
            },
            new CraftingRecipe
            {
                Id = "armor_t2",
                Name = "Traje reforzado",
                Description = "Armadura equipable de tier 2. Asígnala al slot de armadura para reducir un 25 % el daño que atraviese tus placas. Requiere taller nivel 2.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 4,
                    [ResourceItem.Fabric] = 3,
                    [ResourceItem.Steel] = 3
                },
                Output = ResourceItem.ArmorTier2,
                RequiredWorkshopLevel = 2
            },
            new CraftingRecipe
            {
                Id = "armor_t3",
                Name = "Exotraje de combate",
                Description = "Armadura equipable de tier 3. Asígnala al slot de armadura para reducir un 40 % el daño que atraviese tus placas. Requiere taller nivel 3.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 6,
                    [ResourceItem.Fabric] = 4,
                    [ResourceItem.Steel] = 4,
                    [ResourceItem.CircuitBoards] = 2
                },
                Output = ResourceItem.ArmorTier3,
                RequiredWorkshopLevel = 3
            },
            new CraftingRecipe
            {
                Id = "stimulants",
                Name = "Estimulantes",
                Description = "Crea 2 dosis. Cada dosis restaura 35 de energía y 15 de cordura; útil para evitar daño por agotamiento o crisis mental.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Chemicals] = 2,
                    [ResourceItem.Fabric] = 1
                },
                Output = ResourceItem.Stimulants,
                OutputAmount = 2
            },
            new CraftingRecipe
            {
                Id = "grenades",
                Name = "Granada de fragmentación",
                Description = "Crea 2 granadas. Lanza una durante el combate para infligir 35 de daño a cada enemigo de la sala, ideal contra hordas.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Scrap] = 2,
                    [ResourceItem.Chemicals] = 2,
                    [ResourceItem.CircuitBoards] = 1
                },
                Output = ResourceItem.Grenades,
                OutputAmount = 2,
                RequiredWorkshopLevel = 3
            },
            new CraftingRecipe
            {
                Id = "backpack",
                Name = "Mochila avanzada",
                Description = "Mochila tier 3: equípala desde el inventario para disponer de 36 slots. Si reemplaza otra mochila, la anterior vuelve al inventario.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Fabric] = 4,
                    [ResourceItem.Scrap] = 3,
                    [ResourceItem.ElectronicParts] = 1
                },
                Output = ResourceItem.Backpack,
                RequiredWorkshopLevel = 3
            },
            new CraftingRecipe
            {
                Id = "rustic_backpack",
                Name = "Mochila rústica",
                Description = "Mochila tier 2: equípala desde el inventario para disponer de 28 slots. Si reemplaza otra mochila, la anterior vuelve al inventario.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Fabric] = 3,
                    [ResourceItem.Scrap] = 2
                },
                Output = ResourceItem.RusticBackpack,
                RequiredWorkshopLevel = 2
            },
            new CraftingRecipe
            {
                Id = "antivirals",
                Name = "Antivirales",
                Description = "Úsalos desde el botiquín de pared mejorado para reducir la infección; cada tratamiento consume 2 horas. Se requieren infección y un mueble médico instalado.",
                Costs = new Dictionary<ResourceItem, int>
                {
                    [ResourceItem.Chemicals] = 2,
                    [ResourceItem.ElectronicParts] = 1,
                    [ResourceItem.Fabric] = 1
                },
                Output = ResourceItem.Antivirals,
                RequiredWorkshopLevel = 2
            }
        };

        /// <summary>Consume los costes y almacena el lote producido cuando se cumplen los requisitos.</summary>
        public bool Craft(GameState state, string recipeId)
        {
            if (!state.IsAtBase || !state.PlayerStats.IsAlive ||
                state.FurnitureLevels[BaseFurniture.CraftingTable] <= 0)
                return false;

            var recipe = Recipes.FirstOrDefault(candidate => candidate.Id == recipeId);
            if (recipe == null || !CanCraft(state, recipe) || !state.TryConsumeAvailable(recipe.Costs))
                return false;

            int outputAmount = GetOutputAmount(state, recipe);
            int added = state.AddAtBase(recipe.Output, outputAmount);
            if (added != outputAmount)
                throw new InvalidOperationException("No había espacio suficiente en el inventario para el objeto fabricado.");
            state.AddLog($"Fabricaste {outputAmount} {GetItemName(recipe.Output)}. {recipe.Description}");
            return true;
        }

        /// <summary>Comprueba ubicación, nivel del taller, mochila, materiales y capacidad para el resultado.</summary>
        public bool CanCraft(GameState state, CraftingRecipe recipe) =>
            state.IsAtBase &&
            state.FurnitureLevels[BaseFurniture.CraftingTable] > 0 &&
            state.FurnitureLevels[BaseFurniture.CraftingTable] >= recipe.RequiredWorkshopLevel &&
            (recipe.Output switch
            {
                ResourceItem.RusticBackpack => state.Inventory.BackpackLevel == 0,
                ResourceItem.Backpack => state.Inventory.BackpackLevel == 2,
                _ => true
            }) &&
            recipe.Costs.All(cost => state.GetAvailableItemCount(cost.Key) >= cost.Value) &&
            state.CanAddAtBaseAfterConsuming(recipe.Output, GetOutputAmount(state, recipe), recipe.Costs);

        /// <summary>Calcula el lote producido por una receta, incluidos los bonus del nivel del taller.</summary>
        public static int GetOutputAmount(GameState state, CraftingRecipe recipe) =>
            recipe.OutputAmount > 1
                ? recipe.OutputAmount + Math.Max(0, state.FurnitureLevels[BaseFurniture.CraftingTable] - 1)
                : recipe.OutputAmount;

        /// <summary>Convierte el identificador de un objeto en su nombre completo visible en español.</summary>
        public static string GetItemName(ResourceItem item) => item switch
        {
            ResourceItem.Scrap => "Chatarra",
            ResourceItem.ElectronicParts => "Componentes electrónicos",
            ResourceItem.Fabric => "Tela",
            ResourceItem.Chemicals => "Químicos",
            ResourceItem.Rations => "Raciones",
            ResourceItem.Medkits => "Botiquines",
            ResourceItem.OxygenFilters => "Filtros de oxígeno",
            ResourceItem.Batteries => "Baterías",
            ResourceItem.RepairKits => "Kits de reparación",
            ResourceItem.OxygenCanisters => "Cilindros de oxígeno",
            ResourceItem.Steel => "Acero",
            ResourceItem.CircuitBoards => "Placas de circuito",
            ResourceItem.WeaponBlade => "Cuchilla improvisada",
            ResourceItem.WeaponPipe => "Barra de tubería",
            ResourceItem.WeaponMachete => "Machete de abordaje",
            ResourceItem.WeaponPistol => "Pistola de chatarra",
            ResourceItem.WeaponShotgun => "Escopeta artesanal",
            ResourceItem.Ammunition => "Munición",
            ResourceItem.ShotgunShells => "Cartuchos",
            ResourceItem.ArmorPlates => "Kit de placas",
            ResourceItem.ArmorTier2 => "Traje reforzado",
            ResourceItem.ArmorTier3 => "Exotraje de combate",
            ResourceItem.Stimulants => "Estimulantes",
            ResourceItem.Grenades => "Granadas",
            ResourceItem.Backpack => "Mochila avanzada",
            ResourceItem.RusticBackpack => "Mochila rústica",
            ResourceItem.CoffeeBeans => "Granos de café",
            ResourceItem.Antivirals => "Antivirales",
            _ => item.ToString()
        };

        /// <summary>Devuelve un nombre abreviado para las celdas estrechas del inventario.</summary>
        public static string GetShortItemName(ResourceItem item) => item switch
        {
            ResourceItem.ElectronicParts => "Componentes",
            ResourceItem.OxygenFilters => "Filtros O2",
            ResourceItem.OxygenCanisters => "Cilindros O2",
            ResourceItem.WeaponBlade => "Cuchilla",
            ResourceItem.WeaponPipe => "Tubería",
            ResourceItem.WeaponMachete => "Machete",
            ResourceItem.WeaponPistol => "Pistola",
            ResourceItem.WeaponShotgun => "Escopeta",
            ResourceItem.ShotgunShells => "Cartuchos",
            ResourceItem.ArmorPlates => "Kit de placas",
            ResourceItem.ArmorTier2 => "Armadura T2",
            ResourceItem.ArmorTier3 => "Armadura T3",
            ResourceItem.CircuitBoards => "Placas circuito",
            ResourceItem.CoffeeBeans => "Café",
            _ => GetItemName(item)
        };

        /// <summary>Formatea los materiales de una receta con nombres completos.</summary>
        public static string FormatCosts(IReadOnlyDictionary<ResourceItem, int> costs) =>
            string.Join(", ", costs.Select(cost => $"{GetItemName(cost.Key)} x{cost.Value}"));

        /// <summary>Formatea los materiales de una receta con nombres abreviados para la interfaz.</summary>
        public static string FormatShortCosts(IReadOnlyDictionary<ResourceItem, int> costs) =>
            string.Join(" + ", costs.Select(cost => $"{GetShortItemName(cost.Key)} x{cost.Value}"));
    }
}
