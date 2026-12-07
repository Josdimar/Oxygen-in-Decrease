using System.Collections.Generic;
using System.Linq;

namespace OxygenInDecrease.Models
{
    /// <summary>Enemigos y botín persistentes de una sala descubierta durante una expedición.</summary>
    public class RoomEncounter
    {
        /// <summary>Nombre del lugar encontrado.</summary>
        public string Name { get; init; } = "";
        /// <summary>Indica que esta sala es un compartimento oculto y no un alijo común.</summary>
        public bool IsSecretRoom { get; init; }
        /// <summary>Texto narrativo que describe la sala y las opciones de respuesta.</summary>
        public string Description { get; init; } = "";
        /// <summary>Enemigos que siguen activos en el encuentro.</summary>
        public List<Enemy> Enemies { get; init; } = new();
        /// <summary>Unidades de chatarra que quedan en la sala.</summary>
        public int Scrap { get; set; }
        /// <summary>Unidades de componentes electrónicos que quedan en la sala.</summary>
        public int ElectronicParts { get; set; }
        /// <summary>Unidades de tela que quedan en la sala.</summary>
        public int Fabric { get; set; }
        /// <summary>Unidades de químicos que quedan en la sala.</summary>
        public int Chemicals { get; set; }
        /// <summary>Unidades de acero que quedan en la sala.</summary>
        public int Steel { get; set; }
        /// <summary>Unidades de placas de circuito que quedan en la sala.</summary>
        public int CircuitBoards { get; set; }
        /// <summary>Unidades de granos de café que quedan en la sala.</summary>
        public int CoffeeBeans { get; set; }
        /// <summary>Unidades de antivirales que quedan en la sala.</summary>
        public int Antivirals { get; set; }
        /// <summary>Unidades de raciones que quedan en la sala.</summary>
        public int Rations { get; set; }
        /// <summary>Unidades de botiquines que quedan en la sala.</summary>
        public int Medkits { get; set; }
        /// <summary>Objeto especial hallado, como un arma; null cuando no hay uno pendiente.</summary>
        public ResourceItem? SpecialItem { get; set; }
        /// <summary>Cantidad del objeto especial que permanece en la sala.</summary>
        public int SpecialItemAmount { get; set; }
        /// <summary>Indica si ya se consumió la hora de la primera recogida de este alijo.</summary>
        public bool LootTimeCharged { get; set; }
        /// <summary>Evita contabilizar dos veces el mismo combate para el avance del mapa.</summary>
        public bool EncounterCounted { get; set; }
        /// <summary>Indica que ya no hay enemigos vivos y se puede recoger el botín.</summary>
        public bool HasLoot => Enemies.All(enemy => enemy.CurrentHealth <= 0f);
        /// <summary>Indica si queda algún recurso u objeto especial sin recoger.</summary>
        public bool HasRemainingLoot =>
            Scrap + ElectronicParts + Fabric + Chemicals + Steel + CircuitBoards + CoffeeBeans + Antivirals + Rations + Medkits > 0 ||
            (SpecialItem.HasValue && SpecialItemAmount > 0);

        /// <summary>Devuelve cuántas unidades de un objeto quedan disponibles en la sala.</summary>
        public int GetLootAmount(ResourceItem item) => item switch
        {
            ResourceItem.Scrap => Scrap,
            ResourceItem.ElectronicParts => ElectronicParts,
            ResourceItem.Fabric => Fabric,
            ResourceItem.Chemicals => Chemicals,
            ResourceItem.Steel => Steel,
            ResourceItem.CircuitBoards => CircuitBoards,
            ResourceItem.CoffeeBeans => CoffeeBeans,
            ResourceItem.Antivirals => Antivirals,
            ResourceItem.Rations => Rations,
            ResourceItem.Medkits => Medkits,
            _ when SpecialItem == item => SpecialItemAmount,
            _ => 0
        };

        /// <summary>Retira hasta la cantidad solicitada del botín y devuelve las unidades efectivamente retiradas.</summary>
        public int RemoveLoot(ResourceItem item, int amount)
        {
            int removed = Math.Min(Math.Max(0, amount), GetLootAmount(item));
            if (removed == 0)
                return 0;

            switch (item)
            {
                case ResourceItem.Scrap: Scrap -= removed; break;
                case ResourceItem.ElectronicParts: ElectronicParts -= removed; break;
                case ResourceItem.Fabric: Fabric -= removed; break;
                case ResourceItem.Chemicals: Chemicals -= removed; break;
                case ResourceItem.Steel: Steel -= removed; break;
                case ResourceItem.CircuitBoards: CircuitBoards -= removed; break;
                case ResourceItem.CoffeeBeans: CoffeeBeans -= removed; break;
                case ResourceItem.Antivirals: Antivirals -= removed; break;
                case ResourceItem.Rations: Rations -= removed; break;
                case ResourceItem.Medkits: Medkits -= removed; break;
                default:
                    SpecialItemAmount -= removed;
                    if (SpecialItemAmount == 0)
                        SpecialItem = null;
                    break;
            }

            return removed;
        }
    }
}
