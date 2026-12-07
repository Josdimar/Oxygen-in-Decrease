using System;
using System.Collections.Generic;
using System.Linq;
using OxygenInDecrease.Core;
using OxygenInDecrease.Models;

namespace OxygenInDecrease.Systems
{
    /// <summary>Genera salas y resuelve exploración, saqueo, combate y regreso a la base.</summary>
    public class ExplorationSystem
    {
        /// <summary>Avanza el tiempo tras las acciones de exploración y combate.</summary>
        private readonly TimeSimulationSystem _timeSystem;
        /// <summary>Actualiza los objetivos de zona cuando se despeja una sala.</summary>
        private readonly WorldMapSystem _mapSystem;
        /// <summary>Generador aleatorio para salas, botín y combates.</summary>
        private readonly Random _rng = new();
        /// <summary>Plantillas copiadas al generar salas con enemigos.</summary>
        private readonly List<Enemy> _enemyCatalog = new()
        {
            new Enemy
            {
                Id = "crawler",
                Name = "Rastreador",
                Type = ThreatType.AlienOrganism,
                MaxHealth = 28f,
                BaseDamage = 8f,
                InfectionChance = 0.08f
            },
            new Enemy
            {
                Id = "drone",
                Name = "Dron corrupto",
                Type = ThreatType.CorruptedDrone,
                MaxHealth = 38f,
                BaseDamage = 11f,
                InfectionChance = 0f
            },
            new Enemy
            {
                Id = "infected",
                Name = "Infectado",
                Type = ThreatType.ViralOutbreak,
                MaxHealth = 32f,
                BaseDamage = 7f,
                InfectionChance = 0.2f
            },
            new Enemy
            {
                Id = "spitter",
                Name = "Escupidor ácido",
                Type = ThreatType.AlienOrganism,
                MinimumZone = 2,
                MaxHealth = 36f,
                BaseDamage = 11f,
                InfectionChance = 0.22f
            },
            new Enemy
            {
                Id = "bruiser",
                Name = "Bruto blindado",
                Type = ThreatType.AlienOrganism,
                MinimumZone = 2,
                MaxHealth = 58f,
                BaseDamage = 15f,
                InfectionChance = 0.02f
            },
            new Enemy
            {
                Id = "stalker",
                Name = "Acechador",
                Type = ThreatType.ViralOutbreak,
                MinimumZone = 3,
                MaxHealth = 44f,
                BaseDamage = 14f,
                InfectionChance = 0.15f
            },
            new Enemy
            {
                Id = "sentinel",
                Name = "Centinela de asalto",
                Type = ThreatType.CorruptedDrone,
                MinimumZone = 4,
                MaxHealth = 68f,
                BaseDamage = 17f,
                InfectionChance = 0f
            },
            new Enemy
            {
                Id = "broodmother",
                Name = "Madre de cría",
                Type = ThreatType.AlienOrganism,
                MinimumZone = 4,
                MaxHealth = 74f,
                BaseDamage = 16f,
                InfectionChance = 0.25f
            }
        };

        /// <summary>Crea el sistema de exploración con los servicios de tiempo y progresión del mapa.</summary>
        public ExplorationSystem(TimeSimulationSystem timeSystem, WorldMapSystem mapSystem)
        {
            _timeSystem = timeSystem;
            _mapSystem = mapSystem;
        }

        /// <summary>Consume dos horas y genera una sala secreta, un alijo o un encuentro con enemigos.</summary>
        public void Explore(GameState state)
        {
            if (!state.PlayerStats.IsAlive || state.IsAtBase || state.CurrentNodeId == null || state.CurrentRoom != null) return;

            state.AddLog($"Exploras {state.CurrentNodeId} (2 h).");
            _timeSystem.AdvanceTime(state, 2);
            if (!state.PlayerStats.IsAlive) return;

            int dangerLevel = _mapSystem.GetDangerLevel(state.CurrentNodeId);
            if (_rng.NextDouble() < 0.1)
            {
                state.CurrentRoom = CreateSecretRoom();
                state.Score += 250;
                state.AddLog("¡Hallazgo excepcional! Encontraste una sala secreta con un arma.");
            }
            else
            {
                state.CurrentRoom = _rng.NextDouble() < 0.55
                    ? CreateLootRoom(dangerLevel)
                    : CreateEnemyRoom(dangerLevel);
            }

            state.AddLog($"Encontraste: {state.CurrentRoom.Name}.");
        }

        /// <summary>Transfiere una cantidad elegida del objeto y conserva en la sala cualquier excedente.</summary>
        public int CollectLoot(GameState state, ResourceItem item, int amount)
        {
            var room = state.CurrentRoom;
            if (room == null || !room.HasLoot || !state.PlayerStats.IsAlive || amount <= 0)
                return 0;

            int available = room.GetLootAmount(item);
            int added = state.Inventory.Add(item, Math.Min(amount, available));
            if (added == 0)
            {
                state.AddLog("No hay espacio en la mochila. Libera un slot antes de recoger más botín.");
                return 0;
            }

            room.RemoveLoot(item, added);
            state.AddLog($"Recogiste {added} {CraftingSystem.GetShortItemName(item)}.");
            FinishLootCollection(state, room);
            return added;
        }

        /// <summary>Recoge automáticamente todos los tipos de botín hasta llenar el inventario.</summary>
        public int CollectAllLoot(GameState state)
        {
            var room = state.CurrentRoom;
            if (room == null || !room.HasLoot || !state.PlayerStats.IsAlive)
                return 0;

            int totalCollected = 0;
            foreach (ResourceItem item in Enum.GetValues<ResourceItem>())
            {
                int available = room.GetLootAmount(item);
                if (available <= 0)
                    continue;

                int requested = Math.Min(available, state.Inventory.GetAddCapacity(item));
                int added = state.Inventory.Add(item, requested);
                if (added <= 0)
                    continue;

                room.RemoveLoot(item, added);
                totalCollected += added;
            }

            if (totalCollected == 0)
            {
                state.AddLog("No hay espacio en la mochila. Libera un slot antes de recoger más botín.");
                return 0;
            }

            string remainingLoot = room.HasRemainingLoot
                ? "Lo que no cupo permanece en la sala."
                : "No quedó botín en la sala.";
            state.AddLog($"Recogiste {totalCollected} objetos del alijo. {remainingLoot}");
            FinishLootCollection(state, room);
            return totalCollected;
        }

        /// <summary>Aplica una sola hora por sala y cierra el encuentro cuando ya no queda botín.</summary>
        private void FinishLootCollection(GameState state, RoomEncounter room)
        {
            bool chargeLootTime = !room.LootTimeCharged;
            room.LootTimeCharged = true;
            if (!room.HasRemainingLoot)
            {
                if (!room.EncounterCounted)
                {
                    state.Score += 100;
                    _mapSystem.CompleteEncounter(state);
                }
                state.CurrentRoom = null;
                state.AddLog("La sala quedó completamente saqueada.");
            }

            if (chargeLootTime)
                _timeSystem.AdvanceTime(state, 1);
        }

        /// <summary>Ataca al primer enemigo, consume munición si corresponde y resuelve contraataques.</summary>
        public void Attack(GameState state)
        {
            var room = state.CurrentRoom;
            if (room == null || room.Enemies.Count == 0 || !state.PlayerStats.IsAlive) return;

            var target = room.Enemies[0];
            ResourceItem? weapon = state.Inventory.GetPreferredWeapon();
            ResourceItem? requiredAmmo = InventorySystem.GetRequiredAmmo(weapon);
            int damage = InventorySystem.GetWeaponDamage(weapon);
            if (requiredAmmo.HasValue)
            {
                if (state.Inventory.Get(requiredAmmo.Value) <= 0)
                {
                    state.AddLog($"Sin {CraftingSystem.GetItemName(requiredAmmo.Value)}: no puedes disparar.");
                    return;
                }
                state.Inventory.Set(requiredAmmo.Value, state.Inventory.Get(requiredAmmo.Value) - 1);
            }

            target.CurrentHealth = Math.Max(0f, target.CurrentHealth - damage);
            state.AddLog($"Atacas a {target.Name} con {GetWeaponName(weapon)}: {damage} de daño.");
            if (target.CurrentHealth <= 0f)
            {
                state.AddLog($"Eliminaste a {target.Name}.");
                room.Enemies.RemoveAt(0);
                state.Score += 50;
            }

            if (room.Enemies.Count == 0)
            {
                CompleteCombatRoom(state, room);
            }
            else
            {
                EnemiesCounterattack(state, room);
            }

            _timeSystem.AdvanceTime(state, 1);
        }

        /// <summary>Consume una granada para dañar a todos los enemigos y resolver sus contraataques.</summary>
        public void ThrowGrenade(GameState state)
        {
            var room = state.CurrentRoom;
            if (room == null || room.Enemies.Count == 0 || !state.PlayerStats.IsAlive ||
                state.Inventory.Get(ResourceItem.Grenades) <= 0)
                return;

            state.Inventory.Set(ResourceItem.Grenades, state.Inventory.Get(ResourceItem.Grenades) - 1);
            foreach (var enemy in room.Enemies)
                enemy.CurrentHealth = Math.Max(0f, enemy.CurrentHealth - 35f);

            int defeated = room.Enemies.RemoveAll(enemy => enemy.CurrentHealth <= 0f);
            state.Score += defeated * 50L;
            state.AddLog($"Granada: 35 de daño a cada enemigo; {defeated} derrotados.");

            if (room.Enemies.Count == 0)
                CompleteCombatRoom(state, room);
            else
                EnemiesCounterattack(state, room);

            _timeSystem.AdvanceTime(state, 1);
        }

        /// <summary>Abandona la sala sin recoger botín ni avanzar el progreso del nodo.</summary>
        public void Flee(GameState state)
        {
            if (state.CurrentRoom == null || !state.PlayerStats.IsAlive) return;

            state.AddLog("Abandonas la sala y regresas al módulo (-1 h).");
            state.CurrentRoom = null;
            _timeSystem.AdvanceTime(state, 1);
        }

        /// <summary>Deja el botín restante y permite seguir explorando el nodo actual.</summary>
        public void ContinueExploring(GameState state)
        {
            var room = state.CurrentRoom;
            if (state.IsAtBase || state.CurrentNodeId == null ||
                room is not { HasLoot: true, HasRemainingLoot: true } ||
                !state.PlayerStats.IsAlive)
                return;

            state.AddLog($"Dejaste el botín restante de {room.Name} y sigues en el nodo actual (-1 h).");
            state.CurrentRoom = null;
            _timeSystem.AdvanceTime(state, 1);
        }

        /// <summary>Finaliza la expedición, deposita objetos en la estantería y avanza una hora.</summary>
        public void ReturnToBase(GameState state)
        {
            if (state.IsAtBase) return;

            if (state.CurrentRoom != null)
                state.AddLog($"Abandonaste {state.CurrentRoom.Name}; el botín no recogido se perdió.");
            state.CurrentRoom = null;
            state.CurrentNodeId = null;
            state.IsAtBase = true;
            int depositedItems = state.DepositCarriedItems();
            state.AddLog("Regresaste a la base.");
            if (depositedItems > 0)
                state.AddLog($"Guardaste automáticamente {depositedItems} objetos en la estantería.");
            if (state.Inventory.UsedSlots > 0)
                state.AddLog($"La estantería está llena o no tiene espacio suficiente: conservas {state.Inventory.UsedSlots} slots de objetos contigo.");
            _timeSystem.AdvanceTime(state, 1);
        }

        /// <summary>Crea una sala de suministros sin amenazas con recursos aleatorios y posibilidad de arma.</summary>
        private RoomEncounter CreateLootRoom(int dangerLevel)
        {
            int extraLoot = Math.Max(0, dangerLevel - 1);
            return new RoomEncounter
            {
                Name = _rng.Next(2) == 0 ? "Almacén abandonado" : "Puesto de suministros",
                Description = "No hay amenazas. Elige recoger el alijo.",
                Scrap = _rng.Next(2 + extraLoot, 6 + extraLoot),
                ElectronicParts = _rng.Next(0, 3 + extraLoot),
                Fabric = _rng.Next(0, 3 + extraLoot),
                Chemicals = _rng.Next(0, 2 + extraLoot),
                Steel = _rng.Next(0, 2 + extraLoot),
                CircuitBoards = _rng.Next(0, 2 + extraLoot),
                CoffeeBeans = _rng.Next(0, 3 + extraLoot),
                Antivirals = _rng.Next(0, 2 + extraLoot),
                Rations = _rng.Next(0, 3 + extraLoot),
                Medkits = _rng.Next(0, 2 + extraLoot),
                SpecialItem = _rng.NextDouble() < 0.04 + extraLoot * 0.02 ? RandomWeapon() : null,
                SpecialItemAmount = 1
            };
        }

        /// <summary>Crea una sala secreta poco frecuente que siempre contiene un arma.</summary>
        private RoomEncounter CreateSecretRoom()
        {
            return new RoomEncounter
            {
                Name = "Sala secreta",
                IsSecretRoom = true,
                Description = "Un compartimento oculto intacto. Has encontrado un arma.",
                Scrap = _rng.Next(3, 7),
                ElectronicParts = _rng.Next(1, 4),
                Steel = _rng.Next(1, 3),
                CircuitBoards = _rng.Next(0, 2),
                SpecialItem = RandomWeapon(),
                SpecialItemAmount = 1
            };
        }

        /// <summary>Crea una sala con un enemigo o con una horda de varios.</summary>
        private RoomEncounter CreateEnemyRoom(int dangerLevel)
        {
            double hordeChance = 0.3 + (dangerLevel - 1) * 0.1;
            bool isHorde = _rng.NextDouble() < hordeChance;
            int minimumHordeSize = dangerLevel >= 4 ? 3 : 2;
            int maximumHordeSize = dangerLevel >= 3 ? 5 : 4;
            int enemyCount = isHorde
                ? _rng.Next(minimumHordeSize, maximumHordeSize)
                : 1;
            float healthMultiplier = 1f + (dangerLevel - 1) * 0.18f;
            float damageMultiplier = 1f + (dangerLevel - 1) * 0.12f;
            var availableEnemies = _enemyCatalog
                .Where(enemy => enemy.MinimumZone <= dangerLevel)
                .ToList();
            var enemies = Enumerable.Range(0, enemyCount)
                .Select(_ => availableEnemies[_rng.Next(availableEnemies.Count)]
                    .Clone(healthMultiplier, damageMultiplier))
                .ToList();

            return new RoomEncounter
            {
                Name = enemyCount == 1 ? "Sala infestada" : "Horda en el corredor",
                Description = enemyCount == 1
                    ? $"Una amenaza de peligro {dangerLevel}/4 bloquea el paso. Ataca o huye."
                    : $"Horda de {enemyCount} en una zona de peligro {dangerLevel}/4. Ataca o huye.",
                Enemies = enemies
            };
        }

        /// <summary>Elige al azar el tipo de arma del botín.</summary>
        private ResourceItem RandomWeapon() => _rng.Next(5) switch
        {
            0 => ResourceItem.WeaponPipe,
            1 => ResourceItem.WeaponBlade,
            2 => ResourceItem.WeaponMachete,
            3 => ResourceItem.WeaponPistol,
            _ => ResourceItem.WeaponShotgun
        };

        /// <summary>Devuelve el nombre visible del arma o el de los puños.</summary>
        private static string GetWeaponName(ResourceItem? weapon) =>
            weapon.HasValue ? CraftingSystem.GetItemName(weapon.Value) : "puños";

        /// <summary>Otorga botín de combate y contabiliza la sala una sola vez para el objetivo del nodo.</summary>
        private void CompleteCombatRoom(GameState state, RoomEncounter room)
        {
            int electronics = _rng.Next(1, 4);
            int steel = _rng.Next(0, 3);
            int chemicals = _rng.Next(0, 2);
            room.Scrap += 2;
            room.ElectronicParts += electronics;
            room.Steel += steel;
            room.Chemicals += chemicals;
            room.EncounterCounted = true;
            state.Score += 100;
            state.AddLog($"Sector despejado. El botín queda en la sala: 2 chatarra, {electronics} componentes, {steel} acero y {chemicals} químicos.");
            _mapSystem.CompleteEncounter(state);
        }

        /// <summary>Aplica el daño de cada enemigo vivo, la absorción de armadura y posibles infecciones.</summary>
        private void EnemiesCounterattack(GameState state, RoomEncounter room)
        {
            foreach (var enemy in room.Enemies)
            {
                float absorbed = Math.Min(state.ArmorDurability, enemy.BaseDamage);
                state.ArmorDurability = Math.Max(0, state.ArmorDurability - (int)Math.Ceiling(absorbed));
                float damageAfterPlates = enemy.BaseDamage - absorbed;
                float damageReduction = InventorySystem.GetArmorDamageReduction(state.Inventory.EquippedArmor);
                float damageTaken = damageAfterPlates * (1f - damageReduction);
                state.PlayerStats.ModifyHealth(-damageTaken);
                if (absorbed > 0f)
                    state.AddLog($"Tus placas de refuerzo absorbieron {absorbed:0} de daño.");
                if (damageReduction > 0f && damageAfterPlates > 0f)
                    state.AddLog($"Tu armadura redujo {damageAfterPlates - damageTaken:0} de daño.");

                if (damageTaken > 0f && enemy.InfectionChance > 0f && _rng.NextDouble() < enemy.InfectionChance)
                {
                    state.PlayerStats.ModifyInfection(8f);
                    state.AddLog($"{enemy.Name} te infectó (+8 infección).");
                }
                else if (damageTaken > 0f)
                {
                    state.AddLog($"{enemy.Name} te golpeó (-{damageTaken:0} salud).");
                }
            }
        }
    }
}
