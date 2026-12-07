using System;
using System.Collections.Generic;
using System.Linq;
using Raylib_cs;
using OxygenInDecrease.Core;
using OxygenInDecrease.Models;
using OxygenInDecrease.Systems;

namespace OxygenInDecrease.UI
{
    /// <summary>Dibuja y enruta las vistas de la partida: base, mapa, encuentros y menús.</summary>
    public class BaseScreen : IGameScreen
    {
        /// <summary>Máximo de recetas mostradas por página del taller.</summary>
        private const int CraftingPageSize = 6;
        /// <summary>Máximo de muebles mostrados por página.</summary>
        private const int FurniturePageSize = 3;
        /// <summary>Cantidad de tipos de objeto visibles en cada página del alijo.</summary>
        private const int LootPageSize = 5;
        /// <summary>Recursos que pueden aparecer como botín normal en una sala.</summary>
        private static readonly ResourceItem[] LootResourceItems =
        {
            ResourceItem.Scrap,
            ResourceItem.ElectronicParts,
            ResourceItem.Fabric,
            ResourceItem.Chemicals,
            ResourceItem.Steel,
            ResourceItem.CircuitBoards,
            ResourceItem.CoffeeBeans,
            ResourceItem.Antivirals,
            ResourceItem.Rations,
            ResourceItem.Medkits
        };

        /// <summary>Panel principal activo de la pantalla de juego.</summary>
        private enum View
        {
            /// <summary>Instalaciones de la base y acceso a expediciones.</summary>
            Base,
            /// <summary>Destinos de expedición desbloqueados.</summary>
            Map,
            /// <summary>Acciones y progreso del nodo seleccionado.</summary>
            Node,
            /// <summary>Objetos transportados y utilizables del jugador.</summary>
            Inventory,
            /// <summary>Recetas y resultados del taller.</summary>
            Crafting,
            /// <summary>Instalación, mejoras y uso de muebles.</summary>
            Furniture
        }

        /// <summary>Estado de partida que muestra y modifica esta pantalla.</summary>
        private readonly GameState _state;
        /// <summary>Avanza la simulación de supervivencia durante las acciones.</summary>
        private readonly TimeSimulationSystem _timeSystem;
        /// <summary>Gestiona las interacciones con eventos activos.</summary>
        private readonly EventSystem _eventSystem;
        /// <summary>Ejecuta acciones de exploración, saqueo y combate.</summary>
        private readonly ExplorationSystem _explorationSystem;
        /// <summary>Proporciona información de destinos y progresión.</summary>
        private readonly WorldMapSystem _mapSystem;
        /// <summary>Proporciona recetas y acciones de fabricación.</summary>
        private readonly CraftingSystem _craftingSystem;
        /// <summary>Aplica los efectos de uso de objetos.</summary>
        private readonly InventorySystem _inventorySystem;
        /// <summary>Aplica el uso y las mejoras de muebles de la base.</summary>
        private readonly BaseFurnitureSystem _furnitureSystem;
        /// <summary>Acción que abandona la partida y vuelve al menú principal.</summary>
        private readonly Action _returnToMenu;
        /// <summary>Guarda los resultados de las partidas terminadas.</summary>
        private readonly LeaderboardStore _leaderboardStore;
        /// <summary>Controla las bandas sonoras, alarmas y efectos de esta partida.</summary>
        private readonly AudioManager _audioManager;
        /// <summary>Vista seleccionada para el panel izquierdo.</summary>
        private View _view = View.Base;
        /// <summary>Indica si el menú de pausa está abierto.</summary>
        private bool _isPaused;
        /// <summary>Vista de configuración opcional abierta desde la pausa.</summary>
        private SettingsScreen? _pauseSettingsScreen;
        /// <summary>Página de recetas seleccionada.</summary>
        private int _craftingPage;
        /// <summary>Página de muebles seleccionada.</summary>
        private int _furniturePage;
        /// <summary>Receta bajo el cursor, mostrada en el panel de detalles.</summary>
        private CraftingRecipe? _hoveredRecipe;
        /// <summary>Página de objetos disponibles en el alijo actual.</summary>
        private int _lootPage;
        /// <summary>Referencia al alijo cuyo menú está activo para reiniciar la selección al cambiar de sala.</summary>
        private RoomEncounter? _lootRoom;
        /// <summary>Objeto seleccionado para configurar su cantidad de recogida.</summary>
        private ResourceItem? _selectedLootItem;
        /// <summary>Texto editable de la cantidad exacta que se recogerá.</summary>
        private string _lootQuantityText = "0";
        /// <summary>Indica si el campo numérico del alijo tiene el foco del teclado.</summary>
        private bool _isEditingLootQuantity;
        /// <summary>Objeto seleccionado para descartar desde el inventario.</summary>
        private ResourceItem? _discardingItem;
        /// <summary>Cantidad exacta que se descartará del inventario.</summary>
        private string _discardQuantityText = "1";
        /// <summary>Indica si el campo de cantidad de descarte tiene el foco del teclado.</summary>
        private bool _isEditingDiscardQuantity;
        /// <summary>Elige una ilustración de alijo y la conserva mientras permanezca en esa sala.</summary>
        private readonly Random _backgroundRandom = new();
        private RoomEncounter? _lootBackgroundRoom;
        private ScenarioBackground _lootRoomBackground = ScenarioBackground.LootCacheA;
        /// <summary>Nombre escrito por el jugador al terminar la partida.</summary>
        private string _leaderboardPlayerName = "";
        /// <summary>Impide registrar más de una vez la misma partida.</summary>
        private bool _leaderboardSubmitted;
        /// <summary>Error de disco que se muestra si no se puede guardar el resultado.</summary>
        private string? _leaderboardSaveError;
        /// <summary>Impide reproducir más de una vez el sonido de muerte.</summary>
        private bool _deathSoundPlayed;

        /// <summary>Conecta el estado de partida y los sistemas utilizados por la pantalla.</summary>
        public BaseScreen(
            GameState state,
            TimeSimulationSystem timeSystem,
            EventSystem eventSystem,
            ExplorationSystem explorationSystem,
            WorldMapSystem mapSystem,
            CraftingSystem craftingSystem,
            InventorySystem inventorySystem,
            BaseFurnitureSystem furnitureSystem,
            Action returnToMenu,
            LeaderboardStore leaderboardStore,
            AudioManager audioManager)
        {
            _state = state;
            _timeSystem = timeSystem;
            _eventSystem = eventSystem;
            _explorationSystem = explorationSystem;
            _mapSystem = mapSystem;
            _craftingSystem = craftingSystem;
            _inventorySystem = inventorySystem;
            _furnitureSystem = furnitureSystem;
            _returnToMenu = returnToMenu;
            _leaderboardStore = leaderboardStore;
            _audioManager = audioManager;
        }

        /// <summary>Actualiza la pantalla; el tiempo del juego avanza solo mediante acciones explícitas.</summary>
        public void Update()
        {
            if (!_state.PlayerStats.IsAlive)
            {
                _audioManager.SetMusicScene(MusicScene.None);
                _audioManager.SetEventAlarm(false);
                if (!_deathSoundPlayed)
                {
                    _audioManager.PlayEffect(AudioEffect.PlayerDeath);
                    _deathSoundPlayed = true;
                }
            }
            else
            {
                MusicScene scene = _state.IsAtBase
                    ? MusicScene.Base
                    : _state.CurrentRoom?.Enemies.Count > 0
                        ? MusicScene.Combat
                        : _state.CurrentRoom is { HasLoot: true }
                            ? MusicScene.Loot
                            : MusicScene.Base;
                _audioManager.SetMusicScene(scene);
                _audioManager.SetEventAlarm(_state.ActiveEvents.Count > 0);
            }

            if (_state.PlayerStats.IsAlive || _leaderboardSubmitted)
                return;

            if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && _leaderboardPlayerName.Length > 0)
                _leaderboardPlayerName = _leaderboardPlayerName[..^1];

            int codepoint = Raylib.GetCharPressed();
            while (codepoint > 0)
            {
                if (_leaderboardPlayerName.Length < LeaderboardStore.MaximumPlayerNameLength && codepoint <= char.MaxValue)
                {
                    char character = (char)codepoint;
                    if (char.IsLetterOrDigit(character) || character == ' ' || character == '-' || character == '_')
                        _leaderboardPlayerName += character;
                }

                codepoint = Raylib.GetCharPressed();
            }
        }

        /// <summary>Dibuja la vista activa, las capas superpuestas y las ayudas pendientes.</summary>
        public void Draw()
        {
            UIHelper.BeginFrame();
            int width = Raylib.GetScreenWidth();
            int height = Raylib.GetScreenHeight();
            if (_isPaused)
            {
                DrawPauseScreen();
                UIHelper.DrawPendingTooltip();
                return;
            }

            if (_discardingItem.HasValue)
            {
                DrawDiscardItemDialog(width, height);
                UIHelper.DrawPendingTooltip();
                return;
            }

            ScenarioBackgrounds.Draw(GetActiveBackground());
            DrawHeaderAndStats();

            int mainTop = (int)(height * 0.205f);
            int logTop = (int)(height * 0.68f);
            int margin = UIHelper.FontSize(24);
            int gap = UIHelper.FontSize(16);
            int columnWidth = (width - margin * 2 - gap) / 2;
            int left = margin;
            int right = left + columnWidth + gap;
            int mainHeight = logTop - mainTop - UIHelper.FontSize(8);

            DrawMainPanel(left, mainTop, columnWidth, mainHeight);
            DrawEventsPanel(right, mainTop, columnWidth, mainHeight);
            DrawLog(logTop);
            UIHelper.DrawPendingTooltip();

            if (!_state.PlayerStats.IsAlive)
            {
                Raylib.DrawRectangle(0, 0, width, height, new Color(0, 0, 0, 205));
                DrawDeathScreen(width, height);
            }
        }

        /// <summary>Solicita un nombre y registra una sola vez la puntuación y el tiempo sobrevivido.</summary>
        private void DrawDeathScreen(int width, int height)
        {
            int centerY = height / 2;
            DrawCenteredText("HAS PERECIDO EN EL VACÍO", centerY - UIHelper.FontSize(135), 30, Color.Red);
            DrawCenteredText($"PUNTUACIÓN FINAL: {_state.Score}", centerY - UIHelper.FontSize(88), 20, Color.Gold);
            DrawCenteredText(
                $"TIEMPO SOBREVIVIDO: {_state.SurvivedHours / 24} d  {_state.SurvivedHours % 24:00} h",
                centerY - UIHelper.FontSize(55),
                16,
                Color.LightGray);

            int buttonWidth = Math.Min(UIHelper.FontSize(280), width - UIHelper.FontSize(32));
            int buttonHeight = UIHelper.FontSize(42);
            int buttonX = (width - buttonWidth) / 2;
            if (!_leaderboardSubmitted)
            {
                DrawCenteredText(
                    $"Introduce tu nombre (máximo {LeaderboardStore.MaximumPlayerNameLength} caracteres):",
                    centerY - UIHelper.FontSize(16),
                    14,
                    Color.RayWhite);
                int nameBoxWidth = Math.Min(UIHelper.FontSize(360), width - UIHelper.FontSize(32));
                int nameBoxHeight = UIHelper.FontSize(44);
                int nameBoxX = (width - nameBoxWidth) / 2;
                int nameBoxY = centerY + UIHelper.FontSize(10);
                var nameBox = new Rectangle(nameBoxX, nameBoxY, nameBoxWidth, nameBoxHeight);
                Raylib.DrawRectangleRec(nameBox, new Color(15, 25, 36, 255));
                Raylib.DrawRectangleLinesEx(nameBox, 2f, Color.SkyBlue);
                UIHelper.DrawText(
                    string.IsNullOrEmpty(_leaderboardPlayerName) ? "Escribe tu nombre" : _leaderboardPlayerName,
                    nameBoxX + UIHelper.FontSize(12),
                    nameBoxY + (nameBoxHeight - UIHelper.FontSize(18)) / 2,
                    18,
                    string.IsNullOrEmpty(_leaderboardPlayerName) ? Color.Gray : Color.RayWhite);

                if (UIHelper.DrawButton(
                        new Rectangle(buttonX, nameBoxY + nameBoxHeight + UIHelper.FontSize(12), buttonWidth, buttonHeight),
                        "Guardar puntuación",
                        Color.DarkGreen,
                        "Guarda tu nombre, puntuación y tiempo en la clasificación local."))
                    SaveLeaderboardEntry();

                if (!string.IsNullOrEmpty(_leaderboardSaveError))
                    DrawCenteredText(_leaderboardSaveError, nameBoxY + nameBoxHeight + buttonHeight + UIHelper.FontSize(18), 12, Color.Red);
            }
            else
            {
                DrawCenteredText("Resultado guardado en la clasificación local.", centerY - UIHelper.FontSize(8), 14, Color.Green);
                if (UIHelper.DrawButton(
                        new Rectangle(buttonX, centerY + UIHelper.FontSize(25), buttonWidth, buttonHeight),
                        "Volver al menú",
                        Color.DarkBlue,
                        "Vuelve al menú principal para iniciar una nueva partida."))
                    _returnToMenu();
            }
        }

        /// <summary>Guarda la partida terminada y conserva el error para mostrarlo si falla el acceso al disco.</summary>
        private void SaveLeaderboardEntry()
        {
            string playerName = _leaderboardPlayerName.Trim();
            if (string.IsNullOrWhiteSpace(playerName))
            {
                _leaderboardSaveError = "Escribe un nombre antes de guardar.";
                return;
            }

            try
            {
                _leaderboardStore.Add(playerName, _state.Score, _state.SurvivedHours);
                _leaderboardSubmitted = true;
                _leaderboardSaveError = null;
            }
            catch (System.IO.IOException exception)
            {
                _leaderboardSaveError = $"No se pudo guardar la puntuación: {exception.Message}";
            }
            catch (UnauthorizedAccessException exception)
            {
                _leaderboardSaveError = $"No hay permiso para guardar la puntuación: {exception.Message}";
            }
        }

        /// <summary>Selecciona el fondo apropiado para la ubicación y el tipo de sala actuales.</summary>
        private ScenarioBackground GetActiveBackground()
        {
            if (_state.IsAtBase)
                return _view == View.Map
                    ? ScenarioBackground.LevelSelection
                    : ScenarioBackground.Base;

            var room = _state.CurrentRoom;
            if (room == null)
                return ScenarioBackground.Exploration;
            if (room.IsSecretRoom)
                return ScenarioBackground.SecretRoom;
            if (!room.HasLoot)
                return ScenarioBackground.Combat;
            if (_lootBackgroundRoom != room)
            {
                _lootBackgroundRoom = room;
                _lootRoomBackground = _backgroundRandom.Next(2) == 0
                    ? ScenarioBackground.LootCacheA
                    : ScenarioBackground.LootCacheB;
            }

            return _lootRoomBackground;
        }

        /// <summary>Dibuja ubicación, controles, puntuación y las cinco barras de supervivencia.</summary>
        private void DrawHeaderAndStats()
        {
            int width = Raylib.GetScreenWidth();
            int height = Raylib.GetScreenHeight();
            UIHelper.DrawText($"DÍA {_state.Day} - {_state.Hour:00}:00", 24, 12, 21, Color.SkyBlue);
            string location = _state.IsAtBase
                ? "BASE"
                : _mapSystem.Nodes.FirstOrDefault(node => node.Id == _state.CurrentNodeId)?.Name ?? "EXPEDICIÓN";
            UIHelper.DrawText(location, width / 2 - UIHelper.FontSize(40), 15, 17, Color.Gold);

            string power = _state.HasPower ? "ENERGÍA OK" : "ENERGÍA CAÍDA";
            string oxygen = _state.IsOxygenGeneratorWorking ? "O2 OK" : "O2 AVERIADO";
            var statusColor = _state.HasPower && _state.IsOxygenGeneratorWorking ? Color.Green : Color.Red;
            int buttonWidth = UIHelper.FontSize(92);
            int buttonHeight = UIHelper.FontSize(34);
            int buttonGap = UIHelper.FontSize(5);
            int right = width - UIHelper.FontSize(12);
            if (UIHelper.DrawButton(
                    new Rectangle(right - buttonWidth, 8, buttonWidth, buttonHeight),
                    "Pausa",
                    Color.DarkGray,
                    "Pausa la partida. Desde aquí puedes reanudar, cambiar la configuración o volver al menú principal."))
                _isPaused = true;
            right -= buttonWidth + buttonGap;
            if (UIHelper.DrawButton(
                    new Rectangle(right - buttonWidth, 8, buttonWidth, buttonHeight),
                    "Inventario",
                    Color.DarkBlue,
                    "Consulta y utiliza tus recursos. Los materiales se pueden gastar en el taller de la base."))
                _view = View.Inventory;
            right -= buttonWidth + buttonGap;

            if (!_state.IsAtBase &&
                UIHelper.DrawButton(
                    new Rectangle(right - buttonWidth, 8, buttonWidth, buttonHeight),
                    "Base",
                    Color.Maroon,
                    "Abandona el nodo actual y vuelve a la base. Si hay una sala sin recoger, su botín se pierde.")
                && _state.PlayerStats.IsAlive)
            {
                _explorationSystem.ReturnToBase(_state);
                _view = View.Base;
            }
            UIHelper.DrawText($"{power} | {oxygen}", UIHelper.FontSize(24), 47, 13, statusColor);
            UIHelper.DrawText($"PUNTOS: {_state.Score}", width / 2 - UIHelper.FontSize(42), 47, 14, Color.Gold);

            int sideMargin = UIHelper.FontSize(24);
            int statGap = UIHelper.FontSize(10);
            int statWidth = (width - sideMargin * 2 - statGap * 4) / 5;
            int statY = (int)(height * 0.15f);
            int recyclerLevel = _state.FurnitureLevels[BaseFurniture.AirRecycler];
            int oxygenRecovery = 2 + Math.Max(0, recyclerLevel - 1);
            string sanityInfo = "Cordura mide tu estabilidad mental. Si llega a 0, una crisis mental te causa 2 de daño a la salud por hora. La base permite recuperarla descansando.";
            UIHelper.DrawStatBar(sideMargin, statY, statWidth, "Salud", _state.PlayerStats.Health, Color.Red,
                "Salud: si llega a 0, mueres. Enemigos la reducen; descansar en la base y usar botiquines la restauran.");
            UIHelper.DrawStatBar(sideMargin + (statWidth + statGap), statY, statWidth, "Oxígeno", _state.PlayerStats.Oxygen, Color.SkyBlue,
                $"Oxígeno: si llega a 0, mueres. Sin incidentes y con el generador operativo sube {oxygenRecovery}/h (el reciclador mejora la recuperación); con incidentes baja 1.5/h; con el generador averiado baja 6/h.");
            UIHelper.DrawStatBar(sideMargin + (statWidth + statGap) * 2, statY, statWidth, "Energía", _state.PlayerStats.Energy, Color.Orange,
                "Energía representa hambre y fatiga. Baja 2/h (3.5/h si falla la energía de la base). A 0, pierdes 2.5 de salud por hora. Raciones y descanso la recuperan.");
            UIHelper.DrawStatBar(sideMargin + (statWidth + statGap) * 3, statY, statWidth, "Cordura", _state.PlayerStats.Sanity, Color.Purple,
                sanityInfo);
            UIHelper.DrawStatBar(sideMargin + (statWidth + statGap) * 4, statY, statWidth, "Infección", _state.PlayerStats.Infection, Color.DarkGreen,
                "Infección avanza 1.2/h y causa 0.8 de daño/h mientras sea mayor que 0. Al llegar a 100, es letal.");
        }

        /// <summary>Muestra controles de pausa o configuración sin avanzar el tiempo de juego.</summary>
        private void DrawPauseScreen()
        {
            int width = Raylib.GetScreenWidth();
            int height = Raylib.GetScreenHeight();
            Raylib.DrawRectangle(0, 0, width, height, new Color(5, 8, 14, 235));

            if (_pauseSettingsScreen != null)
            {
                _pauseSettingsScreen.Draw();
                return;
            }

            DrawCenteredText("PARTIDA EN PAUSA", height / 2 - UIHelper.FontSize(150), 32, Color.SkyBlue);
            DrawCenteredText($"Puntuación actual: {_state.Score}", height / 2 - UIHelper.FontSize(105), 17, Color.Gold);
            DrawCenteredText("+5 por hora | +50 por enemigo | +100 por sala | +500 por nuevo nodo", height / 2 - UIHelper.FontSize(78), 12, Color.LightGray);

            int buttonWidth = Math.Min(UIHelper.FontSize(330), width - UIHelper.FontSize(40));
            int buttonHeight = UIHelper.FontSize(42);
            int buttonGap = UIHelper.FontSize(13);
            int x = (width - buttonWidth) / 2;
            int y = height / 2 - UIHelper.FontSize(60);

            if (UIHelper.DrawButton(
                    new Rectangle(x, y, buttonWidth, buttonHeight),
                    "Volver al juego",
                    Color.DarkGreen,
                    "Cierra la pausa y continúa la partida. El tiempo no avanza mientras esta pantalla está abierta."))
                _isPaused = false;
            if (UIHelper.DrawButton(
                    new Rectangle(x, y + buttonHeight + buttonGap, buttonWidth, buttonHeight),
                    "Configuración",
                    Color.DarkBlue,
                    "Abre las opciones de resolución, sonido y volumen."))
                _pauseSettingsScreen = new SettingsScreen(() => _pauseSettingsScreen = null, _audioManager);
            if (UIHelper.DrawButton(
                    new Rectangle(x, y + (buttonHeight + buttonGap) * 2, buttonWidth, buttonHeight),
                    "Volver al menú principal",
                    Color.Maroon,
                    "Abandona la partida y vuelve al menú. Pulsa Comenzar partida allí para reiniciar."))
                _returnToMenu();
        }

        /// <summary>Dibuja el panel izquierdo y delega en la vista seleccionada.</summary>
        private void DrawMainPanel(int x, int y, int width, int height)
        {
            Raylib.DrawRectangle(x, y, width, height, new Color(5, 9, 16, 215));
            Raylib.DrawRectangleLines(x, y, width, height, Color.Gray);
            string heading = _view switch
            {
                View.Base => "BASE | Refugio y taller",
                View.Map => "MAPA | 3/3 desbloquea el siguiente nodo",
                View.Node => "EXPEDICIÓN | Nodo actual",
                View.Inventory => "INVENTARIO | Recursos y objetos utilizables",
                View.Crafting => $"TALLER Nv.{_state.FurnitureLevels[BaseFurniture.CraftingTable]}/3 | Página {_craftingPage + 1}/{(_craftingSystem.Recipes.Count + CraftingPageSize - 1) / CraftingPageSize}",
                View.Furniture => $"MUEBLES | Página {_furniturePage + 1}/{(Enum.GetValues<BaseFurniture>().Length + FurniturePageSize - 1) / FurniturePageSize}",
                _ => ""
            };

            UIHelper.DrawText(heading, x + UIHelper.FontSize(10), y + UIHelper.FontSize(7), 16, Color.Gold);
            if (_view == View.Map &&
                UIHelper.DrawButton(
                    new Rectangle(x + width - UIHelper.FontSize(88), y + UIHelper.FontSize(5), UIHelper.FontSize(78), UIHelper.FontSize(25)),
                    "Volver",
                    Color.DarkBlue))
                _view = View.Base;

            switch (_view)
            {
                case View.Base:
                    DrawBaseActions(x, y, width);
                    break;
                case View.Map:
                    DrawMap(x, y, width, height);
                    break;
                case View.Node:
                    DrawNodeActions(x, y, width, height);
                    break;
                case View.Inventory:
                    DrawInventory(x, y, width, height);
                    break;
                case View.Crafting:
                    DrawCrafting(x, y, width, height);
                    break;
                case View.Furniture:
                    DrawFurniture(x, y, width, height);
                    break;
            }
        }

        /// <summary>Muestra acciones de viaje, fabricación, muebles y descanso en la base.</summary>
        private void DrawBaseActions(int x, int y, int width)
        {
            int inset = UIHelper.FontSize(12);
            int buttonGap = UIHelper.FontSize(10);
            int buttonWidth = (width - inset * 2 - buttonGap) / 2;
            int buttonHeight = UIHelper.FontSize(37);
            int startY = y + UIHelper.FontSize(42);

            if (UIHelper.DrawButton(
                    new Rectangle(x + inset, startY, buttonWidth, buttonHeight),
                    "Salir al mapa",
                    Color.DarkGreen,
                    "Abre el mapa para elegir un nodo desbloqueado y comenzar una expedición."))
                _view = View.Map;
            if (UIHelper.DrawButton(
                    new Rectangle(x + inset + buttonWidth + buttonGap, startY, buttonWidth, buttonHeight),
                    "Usar el taller",
                    Color.Brown,
                    "Consulta recetas y fabrica objetos con chatarra, componentes, tela y químicos. Solo funciona en la base."))
                _view = View.Crafting;

            int row2 = startY + buttonHeight + UIHelper.FontSize(12);
            if (UIHelper.DrawButton(
                    new Rectangle(x + inset, row2, buttonWidth, buttonHeight),
                    "Muebles y mejoras",
                    Color.Brown,
                    "Mejora la mesa, cama, reciclador de aire, cafetera, botiquín de pared y estantería usando recursos. Cada mueble ofrece efectos concretos."))
                _view = View.Furniture;
            if (UIHelper.DrawButton(
                    new Rectangle(x + inset + buttonWidth + buttonGap, row2, buttonWidth, buttonHeight),
                    "Usar cama médica",
                    Color.DarkBlue,
                    "Pasan 4 horas. La cama recupera salud, energía y cordura según su nivel; la simulación de la estación continúa."))
            {
                if (_furnitureSystem.Use(_state, BaseFurniture.Bed))
                    _audioManager.PlayEffect(AudioEffect.ItemUse);
            }

            int textY = row2 + buttonHeight + UIHelper.FontSize(8);
            UIHelper.DrawWrappedText(
                "La mesa habilita el crafteo; cada mejora de mueble fortalece un sistema o atributo.",
                x + inset,
                textY,
                width - inset * 2,
                UIHelper.FontSize(34),
                12,
                Color.LightGray);
            if (!_state.HasPower || !_state.IsOxygenGeneratorWorking)
                UIHelper.DrawWrappedText(
                    "Abre el inventario para instalar baterías/filtros o gastar un kit de reparación.",
                    x + inset,
                    textY + UIHelper.FontSize(20),
                    width - inset * 2,
                    UIHelper.FontSize(34),
                    12,
                    Color.Orange);
        }

        /// <summary>Muestra los nodos del mapa, su progreso de desbloqueo y opciones de viaje.</summary>
        private void DrawMap(int x, int y, int width, int height)
        {
            int inset = UIHelper.FontSize(12);
            int rowHeight = Math.Min(UIHelper.FontSize(34), Math.Max(UIHelper.FontSize(28), (height - UIHelper.FontSize(92)) / _mapSystem.Nodes.Count));
            int rowY = y + UIHelper.FontSize(38);

            foreach (var node in _mapSystem.Nodes)
            {
                bool unlocked = _mapSystem.IsUnlocked(_state, node.Id);
                int progress = _mapSystem.GetProgress(_state, node);
                string label;
                if (!unlocked)
                {
                    label = $"{node.Name}  [BLOQUEADO]  [PELIGRO {node.DangerLevel}/4]";
                }
                else if (progress >= node.EncountersToComplete && node.UnlocksNodeId != null)
                {
                    string nextName = _mapSystem.Nodes.First(next => next.Id == node.UnlocksNodeId).Name;
                    label = $"{node.Name} [PELIGRO {node.DangerLevel}/4] [{progress}/{node.EncountersToComplete}] > {nextName}";
                }
                else
                {
                    label = $"{node.Name}  [PELIGRO {node.DangerLevel}/4]  [{progress}/{node.EncountersToComplete}]";
                }
                var buttonColor = unlocked ? Color.DarkGreen : Color.DarkGray;
                string tooltip = unlocked
                    ? $"{node.Description} Peligro {node.DangerLevel}/4: {node.DangerDescription} Progreso de desbloqueo: {progress}/{node.EncountersToComplete}. El progreso abre la siguiente zona, no detiene la exploración."
                    : "Zona bloqueada. Completa 3 hallazgos en el nodo anterior para desbloquearla.";
                if (UIHelper.DrawButton(new Rectangle(x + inset, rowY, width - inset * 2, rowHeight), label, buttonColor, tooltip)
                    && unlocked && _state.PlayerStats.IsAlive)
                {
                    _state.CurrentNodeId = node.Id;
                    _state.IsAtBase = false;
                    _state.CurrentRoom = null;
                    _view = View.Node;
                    _state.AddLog($"Saliste de la base rumbo a {node.Name}: {node.Description}");
                    _timeSystem.AdvanceTime(_state, 1);
                }

                rowY += rowHeight + UIHelper.FontSize(5);
            }

        }

        /// <summary>Muestra controles de exploración y progreso del nodo.</summary>
        private void DrawNodeActions(int x, int y, int width, int height)
        {
            int inset = UIHelper.FontSize(12);
            int buttonWidth = width - inset * 2;
            int buttonHeight = UIHelper.FontSize(32);
            int rowY = y + UIHelper.FontSize(35);
            int textWidth = width - inset * 2;
            int contentBottom = y + height - UIHelper.FontSize(8);
            var node = _mapSystem.Nodes.FirstOrDefault(candidate => candidate.Id == _state.CurrentNodeId);
            if (node != null)
            {
                int progress = _mapSystem.GetProgress(_state, node);
                rowY = UIHelper.DrawWrappedText(
                    $"{node.Name} | Peligro {node.DangerLevel}/4: {node.DangerDescription} {node.Description}",
                    x + inset,
                    rowY,
                    textWidth,
                    UIHelper.FontSize(35),
                    12,
                    Color.LightGray);
                string goal = node.UnlocksNodeId == null
                    ? $"Progreso de zona: {progress}/{node.EncountersToComplete}. Sigue explorando para obtener recursos y sobrevivir."
                    : progress >= node.EncountersToComplete
                        ? $"¡{_mapSystem.Nodes.First(next => next.Id == node.UnlocksNodeId).Name} desbloqueado! El 3/3 abre el siguiente nodo; aquí puedes seguir explorando y combatiendo."
                        : $"Progreso para desbloquear {_mapSystem.Nodes.First(next => next.Id == node.UnlocksNodeId).Name}: {progress}/{node.EncountersToComplete}. Al llegar a 3/3 podrás continuar; no termina la exploración.";
                rowY = UIHelper.DrawWrappedText(
                    goal,
                    x + inset,
                    rowY + UIHelper.FontSize(3),
                    textWidth,
                    UIHelper.FontSize(40),
                    12,
                    Color.SkyBlue);
            }

            rowY += UIHelper.FontSize(8);

            if (_state.CurrentRoom == null)
            {
                if (rowY + buttonHeight > contentBottom) return;
                if (UIHelper.DrawButton(
                        new Rectangle(x + inset, rowY, buttonWidth, buttonHeight),
                        "Investigar sector (2 h)",
                        Color.DarkGreen,
                        "Explora una sala. Puede contener botín o enemigos. Cada zona registrada aporta al objetivo 3/3 para desbloquear el siguiente nodo; puedes continuar después.")
                    && _state.PlayerStats.IsAlive)
                {
                    _explorationSystem.Explore(_state);
                    if (_state.CurrentRoom is { } discoveredRoom)
                    {
                        AudioEffect discoveryEffect = discoveredRoom.IsSecretRoom
                            ? AudioEffect.SecretFound
                            : discoveredRoom.HasLoot
                                ? AudioEffect.LootFound
                                : AudioEffect.CombatStart;
                        _audioManager.PlayEffect(discoveryEffect);
                    }
                }
                rowY += buttonHeight + UIHelper.FontSize(7);
                UIHelper.DrawWrappedText(
                    "El progreso 3/3 solo desbloquea el siguiente nodo; puedes seguir explorando este.",
                    x + inset,
                    rowY,
                    textWidth,
                    Math.Max(0, contentBottom - rowY),
                    11,
                    Color.LightGray);
            }
            else
            {
                DrawEncounter(x + inset, rowY, buttonWidth, contentBottom);
            }

        }

        /// <summary>Muestra la acción de recoger botín o las opciones de combate de la sala.</summary>
        private void DrawEncounter(int x, int y, int width, int contentBottom)
        {
            var room = _state.CurrentRoom!;
            UIHelper.DrawText(room.Name, x, y, 14, Color.SkyBlue);
            y += UIHelper.FontSize(20);

            if (room.HasLoot)
            {
                string lootMessage = room.SpecialItem.HasValue
                    ? $"Alijo disponible, incluido {CraftingSystem.GetItemName(room.SpecialItem.Value)}. En el panel derecho elige qué llevar; puedes dejar el resto y seguir explorando."
                    : "Alijo disponible. En el panel derecho elige qué llevar; puedes dejar el resto y seguir explorando.";
                int availableHeight = Math.Max(0, contentBottom - y);
                if (availableHeight > 0)
                {
                    int buttonHeight = Math.Min(UIHelper.FontSize(28), availableHeight);
                    int buttonY = contentBottom - buttonHeight;
                    int messageHeight = Math.Max(0, buttonY - y - UIHelper.FontSize(5));
                    UIHelper.DrawWrappedText(
                        lootMessage,
                        x,
                        y,
                        width,
                        messageHeight,
                        10,
                        Color.LightGray);
                    if (UIHelper.DrawButton(
                            new Rectangle(x, buttonY, width, buttonHeight),
                            "Seguir explorando",
                            Color.DarkBlue,
                            "Deja en esta sala todo el botín que aún no hayas recogido y permite investigar otro sector del mismo nodo sin regresar a la base. La acción consume 1 hora.")
                        && _state.PlayerStats.IsAlive)
                        _explorationSystem.ContinueExploring(_state);
                }
            }
            else
            {
                string enemies = string.Join(
                    "  |  ",
                    room.Enemies.Take(3).Select(enemy => $"{enemy.Name} {enemy.CurrentHealth:0}"));
                if (room.Enemies.Count > 3) enemies += $"  (+{room.Enemies.Count - 3})";
                UIHelper.DrawText(enemies, x, y, 11, Color.Orange);
                y += UIHelper.FontSize(16);
                int actionGap = UIHelper.FontSize(6);
                int actionWidth = (width - actionGap) / 2;
                int encounterButtonHeight = Math.Min(UIHelper.FontSize(28), Math.Max(1, contentBottom - y));
                if (UIHelper.DrawButton(new Rectangle(x, y, actionWidth, encounterButtonHeight), "Atacar (1 h)", new Color(120, 20, 20, 255),
                        GetAttackTooltip())
                    && _state.PlayerStats.IsAlive)
                    PerformAttack();
                if (UIHelper.DrawButton(new Rectangle(x + actionWidth + actionGap, y, actionWidth, encounterButtonHeight), "Huir (1 h)", Color.DarkGray,
                        "Abandona esta sala sin recoger su botín ni contarla como zona despejada. El nodo queda disponible para seguir explorándolo.")
                    && _state.PlayerStats.IsAlive)
                    _explorationSystem.Flee(_state);
                UIHelper.DrawText(
                    $"Daño por ataque: {InventorySystem.GetWeaponDamage(_state.EquippedWeapon)}. Los enemigos restantes contraatacan.",
                    x, y + encounterButtonHeight + UIHelper.FontSize(3), 10, Color.LightGray);
            }
        }

        /// <summary>Reproduce impactos de combate según el ataque y la respuesta de los enemigos.</summary>
        private void PerformAttack()
        {
            RoomEncounter? room = _state.CurrentRoom;
            if (room == null || room.Enemies.Count == 0)
                return;

            ResourceItem? weapon = _state.EquippedWeapon;
            ResourceItem? requiredAmmo = InventorySystem.GetRequiredAmmo(weapon);
            bool canAttack = !requiredAmmo.HasValue || _state.Inventory.Get(requiredAmmo.Value) > 0;
            if (!canAttack)
            {
                _explorationSystem.Attack(_state);
                return;
            }

            int enemyCountBefore = room.Enemies.Count;
            float playerHealthBefore = _state.PlayerStats.Health;
            _explorationSystem.Attack(_state);
            _audioManager.PlayEffect(requiredAmmo.HasValue ? AudioEffect.WeaponFire : AudioEffect.MeleeImpact);
            _audioManager.PlayEffect(room.Enemies.Count < enemyCountBefore ? AudioEffect.EnemyDown : AudioEffect.EnemyHit);
            if (_state.PlayerStats.Health < playerHealthBefore)
                _audioManager.PlayEffect(AudioEffect.EnemyAttack);
        }

        /// <summary>Lista objetos transportados y permite usarlos, equiparlos o descartarlos.</summary>
        private void DrawInventory(int x, int y, int width, int height)
        {
            int inset = UIHelper.FontSize(12);
            int columnGap = UIHelper.FontSize(8);
            var items = Enum.GetValues<ResourceItem>();
            int columnCount = 3;
            int rowCount = (items.Length + columnCount - 1) / columnCount;
            int itemWidth = (width - inset * 2 - columnGap * (columnCount - 1)) / columnCount;
            int startY = y + UIHelper.FontSize(98);
            int listBottom = y + height - UIHelper.FontSize(35);
            int rowHeight = Math.Max(1, Math.Min(UIHelper.FontSize(22), (listBottom - startY) / rowCount));
            string weaponName = _state.EquippedWeapon.HasValue
                ? CraftingSystem.GetShortItemName(_state.EquippedWeapon.Value)
                : "Puños";
            int summaryRightPadding = _state.IsAtBase ? UIHelper.FontSize(82) : 0;
            UIHelper.DrawWrappedText(
                $"Carga: {_state.Inventory.UsedSlots}/{_state.Inventory.MaxSlots} | Ataque automático: {weaponName} | Placas: {_state.ArmorDurability}",
                x + inset,
                y + UIHelper.FontSize(22),
                width - inset * 2 - summaryRightPadding,
                UIHelper.FontSize(16),
                9,
                Color.SkyBlue,
                1);
            int headerButtonY = y + UIHelper.FontSize(19);
            int headerButtonWidth = UIHelper.FontSize(70);
            if (_state.IsAtBase &&
                UIHelper.DrawButton(
                    new Rectangle(x + width - inset - headerButtonWidth, headerButtonY, headerButtonWidth, UIHelper.FontSize(24)),
                    "Guardar",
                    Color.DarkBlue,
                    $"Deposita en la estantería tantos objetos de tu mochila como permita su capacidad ({_state.BaseStorage.UsedCapacity}/{_state.BaseStorage.Capacity})."))
            {
                int deposited = _state.DepositCarriedItems();
                _state.AddLog(deposited > 0
                    ? $"Guardaste {deposited} objetos en la estantería de la base."
                    : "No se pudo guardar nada: la mochila está vacía o la estantería está llena.");
            }

            DrawEquipmentSlots(x + inset, y + UIHelper.FontSize(42), width - inset * 2);

            for (int i = 0; i < items.Length; i++)
            {
                int col = i % columnCount;
                int row = i / columnCount;
                int itemX = x + inset + col * (itemWidth + columnGap);
                int itemY = startY + row * rowHeight;
                ResourceItem item = items[i];
                int amount = _state.Inventory.Get(item);
                int iconSize = Math.Min(UIHelper.FontSize(18), rowHeight);
                GameAtlas.DrawItem(item, itemX, itemY, iconSize);
                UIHelper.DrawText(
                    $"{CraftingSystem.GetShortItemName(item)} x{amount}",
                    itemX + iconSize + UIHelper.FontSize(3),
                    itemY + UIHelper.FontSize(3),
                    10,
                    amount > 0 ? Color.RayWhite : Color.Gray);

                int useWidth = UIHelper.FontSize(48);
                var itemInfoRect = new Rectangle(itemX, itemY, itemWidth - useWidth, rowHeight);
                var mouse = Raylib.GetMousePosition();
                bool isHoveringItem = Raylib.CheckCollisionPointRec(mouse, itemInfoRect);
                if (isHoveringItem)
                {
                    string tooltip = amount > 0
                        ? $"{GetItemTooltip(item)} Clic derecho para descartar una cantidad."
                        : GetItemTooltip(item);
                    UIHelper.RegisterHoverTooltip(tooltip, mouse, 1);
                    if (amount > 0 && Raylib.IsMouseButtonPressed(MouseButton.Right))
                    {
                        _discardingItem = item;
                        _discardQuantityText = amount.ToString();
                        _isEditingDiscardQuantity = false;
                    }
                }

                if (amount > 0 && InventorySystem.CanUse(_state, item) &&
                    UIHelper.DrawButton(
                        new Rectangle(itemX + itemWidth - useWidth, itemY, useWidth, rowHeight),
                        InventorySystem.IsEquipment(item)
                            ? "Equipar"
                            : item == ResourceItem.Grenades ? "Lanzar" : "Usar",
                        Color.DarkGreen,
                        GetItemTooltip(item)))
                {
                    if (item == ResourceItem.Grenades)
                    {
                        bool inCombat = _state.CurrentRoom?.Enemies.Count > 0;
                        _explorationSystem.ThrowGrenade(_state);
                        if (inCombat)
                            _audioManager.PlayEffect(AudioEffect.Explosion);
                    }
                    else
                    {
                        if (_inventorySystem.Use(_state, item))
                            _audioManager.PlayEffect(AudioEffect.ItemUse);
                    }
                }
            }

            if (_discardingItem.HasValue)
                return;

            int backY = y + height - UIHelper.FontSize(35);
            if (UIHelper.DrawButton(new Rectangle(x + inset, backY, width - inset * 2, UIHelper.FontSize(28)), "Volver", Color.DarkGray))
                _view = _state.IsAtBase ? View.Base : View.Node;
        }

        /// <summary>Muestra un selector para descartar una cantidad elegida del inventario.</summary>
        private void DrawDiscardItemDialog(int screenWidth, int screenHeight)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            {
                _discardingItem = null;
                _isEditingDiscardQuantity = false;
                return;
            }

            ResourceItem item = _discardingItem!.Value;
            int available = _state.Inventory.Get(item);
            if (available <= 0)
            {
                _discardingItem = null;
                return;
            }

            int panelWidth = Math.Min(UIHelper.FontSize(460), screenWidth - UIHelper.FontSize(32));
            int panelHeight = Math.Min(UIHelper.FontSize(220), screenHeight - UIHelper.FontSize(32));
            int panelX = (screenWidth - panelWidth) / 2;
            int panelY = (screenHeight - panelHeight) / 2;
            Raylib.DrawRectangle(0, 0, screenWidth, screenHeight, new Color(0, 0, 0, 190));
            var panel = new Rectangle(panelX, panelY, panelWidth, panelHeight);
            Raylib.DrawRectangleRec(panel, new Color(9, 15, 23, 255));
            Raylib.DrawRectangleLinesEx(panel, 2f, Color.Orange);
            UIHelper.DrawText(
                "DESCARTAR OBJETOS",
                panelX + UIHelper.FontSize(12),
                panelY + UIHelper.FontSize(10),
                17,
                Color.Orange);
            GameAtlas.DrawItem(item, panelX + UIHelper.FontSize(14), panelY + UIHelper.FontSize(43), UIHelper.FontSize(30));
            UIHelper.DrawText(
                $"{CraftingSystem.GetItemName(item)} | Tienes {available}",
                panelX + UIHelper.FontSize(52),
                panelY + UIHelper.FontSize(48),
                12,
                Color.RayWhite);
            UIHelper.DrawText(
                "Esta acción elimina los objetos de forma permanente.",
                panelX + UIHelper.FontSize(12),
                panelY + UIHelper.FontSize(82),
                9,
                Color.LightGray);

            UIHelper.DrawText(
                $"Cantidad: {Math.Clamp(int.TryParse(_discardQuantityText, out int parsed) ? parsed : 0, 0, available)}/{available}",
                panelX + UIHelper.FontSize(12),
                panelY + UIHelper.FontSize(103),
                10,
                Color.Gold);

            int inset = UIHelper.FontSize(12);
            int sliderY = panelY + UIHelper.FontSize(122);
            var slider = new Rectangle(panelX + inset, sliderY, panelWidth - inset * 2, UIHelper.FontSize(12));
            Raylib.DrawRectangleRec(slider, Color.DarkGray);
            int quantity = Math.Clamp(int.TryParse(_discardQuantityText, out parsed) ? parsed : 0, 0, available);
            if (!_isEditingDiscardQuantity)
                _discardQuantityText = quantity.ToString();

            var mouse = Raylib.GetMousePosition();
            if (Raylib.IsMouseButtonDown(MouseButton.Left) && Raylib.CheckCollisionPointRec(mouse, slider))
            {
                quantity = Math.Clamp(
                    (int)MathF.Round((mouse.X - slider.X) / slider.Width * available),
                    0,
                    available);
                _discardQuantityText = quantity.ToString();
                _isEditingDiscardQuantity = false;
            }

            Raylib.DrawRectangleRec(
                new Rectangle(slider.X, slider.Y, slider.Width * quantity / available, slider.Height),
                Color.Orange);
            Raylib.DrawRectangleLines((int)slider.X, (int)slider.Y, (int)slider.Width, (int)slider.Height, Color.LightGray);
            var amountField = new Rectangle(
                panelX + panelWidth - inset - UIHelper.FontSize(76),
                panelY + UIHelper.FontSize(146),
                UIHelper.FontSize(76),
                UIHelper.FontSize(22));
            UpdateDiscardQuantityInput(amountField, available);
            quantity = Math.Clamp(int.TryParse(_discardQuantityText, out parsed) ? parsed : 0, 0, available);
            if (!_isEditingDiscardQuantity)
                _discardQuantityText = quantity.ToString();

            UIHelper.DrawText(
                "Cantidad exacta:",
                panelX + inset,
                (int)amountField.Y + UIHelper.FontSize(4),
                9,
                Color.LightGray);
            Raylib.DrawRectangleRec(
                amountField,
                _isEditingDiscardQuantity ? new Color(38, 54, 72, 255) : new Color(22, 27, 35, 255));
            Raylib.DrawRectangleLines(
                (int)amountField.X,
                (int)amountField.Y,
                (int)amountField.Width,
                (int)amountField.Height,
                _isEditingDiscardQuantity ? Color.SkyBlue : Color.Gray);
            UIHelper.DrawText(
                _discardQuantityText + (_isEditingDiscardQuantity ? "|" : ""),
                (int)amountField.X + UIHelper.FontSize(5),
                (int)amountField.Y + UIHelper.FontSize(3),
                9,
                Color.RayWhite);

            int buttonGap = UIHelper.FontSize(8);
            int buttonY = panelY + panelHeight - UIHelper.FontSize(42);
            int buttonWidth = (panelWidth - inset * 2 - buttonGap) / 2;
            bool canDiscard = quantity > 0;
            if (UIHelper.DrawButton(
                    new Rectangle(panelX + inset, buttonY, buttonWidth, UIHelper.FontSize(30)),
                    $"Descartar x{quantity}",
                    canDiscard ? Color.Maroon : Color.DarkGray,
                    "Elimina permanentemente la cantidad seleccionada del inventario.")
                && canDiscard)
            {
                _state.Inventory.Set(item, available - quantity);
                _state.AddLog($"Descartaste {quantity} {CraftingSystem.GetShortItemName(item)}.");
                _discardingItem = null;
                _isEditingDiscardQuantity = false;
            }

            if (UIHelper.DrawButton(
                    new Rectangle(panelX + inset + buttonWidth + buttonGap, buttonY, buttonWidth, UIHelper.FontSize(30)),
                    "Cancelar",
                    Color.DarkBlue))
            {
                _discardingItem = null;
                _isEditingDiscardQuantity = false;
            }
        }

        /// <summary>Permite escribir una cantidad numérica exacta para descartar.</summary>
        private void UpdateDiscardQuantityInput(Rectangle amountField, int maxQuantity)
        {
            if (Raylib.IsMouseButtonPressed(MouseButton.Left))
            {
                if (Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), amountField))
                {
                    _isEditingDiscardQuantity = true;
                    _discardQuantityText = "";
                }
                else
                {
                    _isEditingDiscardQuantity = false;
                }
            }

            if (!_isEditingDiscardQuantity)
                return;

            if (Raylib.IsKeyPressed(KeyboardKey.Enter))
                _isEditingDiscardQuantity = false;
            else if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && _discardQuantityText.Length > 0)
                _discardQuantityText = _discardQuantityText[..^1];

            int character = Raylib.GetCharPressed();
            while (character > 0)
            {
                if (character >= '0' && character <= '9' && _discardQuantityText.Length < 8)
                    _discardQuantityText += (char)character;
                character = Raylib.GetCharPressed();
            }

            if (_discardQuantityText.Length > 0 && int.TryParse(_discardQuantityText, out int parsed))
                _discardQuantityText = Math.Clamp(parsed, 0, maxQuantity).ToString();
        }

        /// <summary>Dibuja los slots exclusivos de armas, mochila y armadura equipada.</summary>
        private void DrawEquipmentSlots(int x, int y, int width)
        {
            int gap = UIHelper.FontSize(5);
            int slotWidth = (width - gap * 3) / 4;
            int slotHeight = UIHelper.FontSize(50);
            DrawWeaponEquipmentSlot(
                x,
                y,
                slotWidth,
                slotHeight,
                "MELEE",
                _state.Inventory.EquippedMeleeWeapon,
                isMelee: true);
            DrawWeaponEquipmentSlot(
                x + slotWidth + gap,
                y,
                slotWidth,
                slotHeight,
                "DISTANCIA",
                _state.Inventory.EquippedRangedWeapon,
                isMelee: false);
            DrawBackpackEquipmentSlot(
                x + (slotWidth + gap) * 2,
                y,
                slotWidth,
                slotHeight);
            DrawArmorEquipmentSlot(
                x + (slotWidth + gap) * 3,
                y,
                slotWidth,
                slotHeight);
        }

        /// <summary>Muestra la prioridad automática del arma y permite guardarla.</summary>
        private void DrawWeaponEquipmentSlot(
            int x,
            int y,
            int width,
            int height,
            string label,
            ResourceItem? weapon,
            bool isMelee)
        {
            Raylib.DrawRectangleLines(x, y, width, height, Color.SkyBlue);
            UIHelper.DrawText(label, x + UIHelper.FontSize(4), y + UIHelper.FontSize(2), 8, Color.Gold);
            if (!weapon.HasValue)
            {
                UIHelper.DrawText("Vacío", x + UIHelper.FontSize(4), y + UIHelper.FontSize(15), 9, Color.Gray);
                return;
            }

            GameAtlas.DrawItem(weapon.Value, x + UIHelper.FontSize(4), y + UIHelper.FontSize(14), UIHelper.FontSize(14));
            UIHelper.DrawText(
                CraftingSystem.GetShortItemName(weapon.Value),
                x + UIHelper.FontSize(21),
                y + UIHelper.FontSize(16),
                8,
                Color.RayWhite);

            int buttonY = y + height - UIHelper.FontSize(19);
            if (UIHelper.DrawButton(
                    new Rectangle(x, buttonY, width, UIHelper.FontSize(17)),
                    "Guardar",
                    Color.DarkGray,
                    isMelee
                        ? "El arma melee se usa automáticamente si no tienes un arma a distancia con munición. Al guardarla, los ataques usarán el arma a distancia disponible o los puños."
                        : "El arma a distancia tiene prioridad automática mientras queden balas. Sin munición se usa el arma melee y, si no hay, los puños."))
            {
                bool removed = isMelee
                    ? _state.Inventory.UnequipMeleeWeapon()
                    : _state.Inventory.UnequipRangedWeapon();
                _state.AddLog(removed
                    ? $"Guardaste {CraftingSystem.GetItemName(weapon.Value)} en la mochila."
                    : "No hay espacio en la mochila para guardar esa arma.");
            }
        }

        /// <summary>Dibuja y permite guardar la mochila puesta si la capacidad restante lo permite.</summary>
        private void DrawBackpackEquipmentSlot(int x, int y, int width, int height)
        {
            Raylib.DrawRectangleLines(x, y, width, height, Color.SkyBlue);
            UIHelper.DrawText("MOCHILA", x + UIHelper.FontSize(4), y + UIHelper.FontSize(2), 8, Color.Gold);
            ResourceItem? backpack = _state.Inventory.EquippedBackpack;
            if (!backpack.HasValue)
            {
                UIHelper.DrawText("Básica | 12 slots", x + UIHelper.FontSize(4), y + UIHelper.FontSize(15), 8, Color.Gray);
                return;
            }

            GameAtlas.DrawItem(backpack.Value, x + UIHelper.FontSize(4), y + UIHelper.FontSize(14), UIHelper.FontSize(14));
            UIHelper.DrawText(
                $"{CraftingSystem.GetShortItemName(backpack.Value)} | {_state.Inventory.MaxSlots}",
                x + UIHelper.FontSize(21),
                y + UIHelper.FontSize(16),
                8,
                Color.RayWhite);
            if (UIHelper.DrawButton(
                    new Rectangle(x, y + height - UIHelper.FontSize(19), width, UIHelper.FontSize(17)),
                    "Guardar",
                    Color.DarkGray,
                    "Devuelve la mochila al inventario. No se puede quitar si los objetos exceden la capacidad básica."))
            {
                bool removed = _state.Inventory.UnequipBackpack();
                _state.AddLog(removed
                    ? $"Guardaste {CraftingSystem.GetItemName(backpack.Value)} en la mochila de objetos."
                    : "No puedes quitar esa mochila: primero libera slots hasta que quepan los objetos en la mochila básica.");
            }
        }

        /// <summary>Dibuja la armadura equipada, su reducción de daño y la opción de guardarla.</summary>
        private void DrawArmorEquipmentSlot(int x, int y, int width, int height)
        {
            Raylib.DrawRectangleLines(x, y, width, height, Color.SkyBlue);
            UIHelper.DrawText("ARMADURA", x + UIHelper.FontSize(4), y + UIHelper.FontSize(2), 8, Color.Gold);
            ResourceItem? armor = _state.Inventory.EquippedArmor;
            if (!armor.HasValue)
            {
                UIHelper.DrawText("Vacío", x + UIHelper.FontSize(4), y + UIHelper.FontSize(15), 9, Color.Gray);
                return;
            }

            GameAtlas.DrawItem(armor.Value, x + UIHelper.FontSize(4), y + UIHelper.FontSize(14), UIHelper.FontSize(14));
            string armorTier = armor == ResourceItem.ArmorTier2 ? "T2" : "T3";
            UIHelper.DrawText(
                $"{armorTier} -{InventorySystem.GetArmorDamageReduction(armor):P0}",
                x + UIHelper.FontSize(21),
                y + UIHelper.FontSize(16),
                8,
                Color.RayWhite);
            var armorDetails = new Rectangle(x, y + UIHelper.FontSize(12), width, height - UIHelper.FontSize(38));
            if (Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), armorDetails))
                UIHelper.RegisterHoverTooltip(GetItemTooltip(armor.Value), Raylib.GetMousePosition(), 2);

            if (UIHelper.DrawButton(
                    new Rectangle(x, y + height - UIHelper.FontSize(19), width, UIHelper.FontSize(17)),
                    "Guardar",
                    Color.DarkGray,
                    "Devuelve la armadura al inventario. La reducción de daño deja de aplicarse."))
            {
                bool removed = _state.Inventory.UnequipArmor();
                _state.AddLog(removed
                    ? $"Guardaste {CraftingSystem.GetItemName(armor.Value)} en la mochila."
                    : "No hay espacio en la mochila para guardar esa armadura.");
            }
        }

        /// <summary>Muestra recetas paginadas y ejecuta las fabricaciones disponibles.</summary>
        private void DrawCrafting(int x, int y, int width, int height)
        {
            int inset = UIHelper.FontSize(12);
            int totalPages = (_craftingSystem.Recipes.Count + CraftingPageSize - 1) / CraftingPageSize;
            _craftingPage = Math.Clamp(_craftingPage, 0, totalPages - 1);
            int columns = 2;
            int rows = (CraftingPageSize + columns - 1) / columns;
            int gap = UIHelper.FontSize(8);
            int cardWidth = (width - inset * 2 - gap) / columns;
            int cardHeight = Math.Max(UIHelper.FontSize(34), (height - UIHelper.FontSize(74)) / rows);
            int startY = y + UIHelper.FontSize(38);
            int buttonWidth = UIHelper.FontSize(56);
            int firstRecipe = _craftingPage * CraftingPageSize;
            int lastRecipe = Math.Min(firstRecipe + CraftingPageSize, _craftingSystem.Recipes.Count);
            _hoveredRecipe = _craftingSystem.Recipes[firstRecipe];

            for (int i = firstRecipe; i < lastRecipe; i++)
            {
                var recipe = _craftingSystem.Recipes[i];
                int localIndex = i - firstRecipe;
                int col = localIndex % columns;
                int row = localIndex / columns;
                int cardX = x + inset + col * (cardWidth + gap);
                int cardY = startY + row * cardHeight;
                var cardRect = new Rectangle(cardX, cardY, cardWidth, cardHeight - UIHelper.FontSize(1));
                Raylib.DrawRectangleLines(cardX, cardY, (int)cardRect.Width, (int)cardRect.Height, Color.Gray);

                bool canCraft = _craftingSystem.CanCraft(_state, recipe);
                int iconSize = Math.Min(
                    UIHelper.FontSize(22),
                    Math.Max(UIHelper.FontSize(14), cardHeight - UIHelper.FontSize(28)));
                int contentX = cardX + UIHelper.FontSize(5);
                GameAtlas.DrawItem(recipe.Output, contentX, cardY + UIHelper.FontSize(2), iconSize);
                int textX = contentX + iconSize + UIHelper.FontSize(4);
                int buttonX = cardX + cardWidth - inset - buttonWidth;
                int titleWidth = Math.Max(1, buttonX - textX - UIHelper.FontSize(4));
                string recipeTitle = UIHelper.MeasureText(recipe.Name, 8) > titleWidth
                    ? CraftingSystem.GetShortItemName(recipe.Output)
                    : recipe.Name;
                UIHelper.DrawText(recipeTitle, textX, cardY + UIHelper.FontSize(2), 8,
                    canCraft ? Color.RayWhite : Color.Gray);
                int actualWorkshopLevel = _state.FurnitureLevels[BaseFurniture.CraftingTable];
                int outputAmount = CraftingSystem.GetOutputAmount(_state, recipe);
                UIHelper.DrawText(
                    $"Taller req. {recipe.RequiredWorkshopLevel} | Salida x{outputAmount}",
                    textX,
                    cardY + UIHelper.FontSize(12),
                    8,
                    actualWorkshopLevel >= recipe.RequiredWorkshopLevel ? Color.LightGray : Color.Orange);

                var costLines = UIHelper.WrapText(
                    CraftingSystem.FormatShortCosts(recipe.Costs),
                    cardWidth - UIHelper.FontSize(12),
                    8);
                int costLineHeight = UIHelper.FontSize(8);
                int availableCostLines = Math.Clamp(
                    (cardHeight - UIHelper.FontSize(32)) / costLineHeight + 1,
                    0,
                    2);
                for (int line = 0; line < Math.Min(availableCostLines, costLines.Count); line++)
                    UIHelper.DrawText(
                        costLines[line],
                        cardX + UIHelper.FontSize(5),
                        cardY + UIHelper.FontSize(28 + line * 8),
                        8,
                        Color.LightGray);

                if (Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), cardRect))
                    _hoveredRecipe = recipe;

                if (UIHelper.DrawButton(
                        new Rectangle(cardX + cardWidth - inset - buttonWidth, cardY + UIHelper.FontSize(1), buttonWidth, UIHelper.FontSize(20)),
                        "Crear",
                        canCraft ? Color.DarkGreen : Color.DarkGray,
                        GetRecipeTooltip(recipe))
                    && canCraft)
                {
                if (_craftingSystem.Craft(_state, recipe.Id))
                    _audioManager.PlayEffect(AudioEffect.Craft);
                }
            }

            int navY = y + height - UIHelper.FontSize(35);
            int navGap = UIHelper.FontSize(6);
            int navWidth = (width - inset * 2 - navGap * 2) / 3;
            if (UIHelper.DrawButton(new Rectangle(x + inset, navY, navWidth, UIHelper.FontSize(28)), "Anterior", Color.DarkBlue)
                && _craftingPage > 0)
                _craftingPage--;
            if (UIHelper.DrawButton(
                    new Rectangle(x + inset + navWidth + navGap, navY, navWidth, UIHelper.FontSize(28)),
                    "Siguiente",
                    Color.DarkBlue)
                && _craftingPage < totalPages - 1)
                _craftingPage++;
            if (UIHelper.DrawButton(
                    new Rectangle(x + inset + (navWidth + navGap) * 2, navY, navWidth, UIHelper.FontSize(28)),
                    "Volver",
                    Color.DarkGray))
                _view = View.Base;
        }

        /// <summary>Genera una ayuda con efectos, nivel del taller y materiales de la receta.</summary>
        private string GetRecipeTooltip(CraftingRecipe recipe)
        {
            int currentLevel = _state.FurnitureLevels[BaseFurniture.CraftingTable];
            var blockers = new List<string>();
            if (!_state.IsAtBase)
                blockers.Add("Debes estar en la base.");
            if (!_state.PlayerStats.IsAlive)
                blockers.Add("El jugador no puede fabricar mientras está muerto.");
            if (currentLevel < recipe.RequiredWorkshopLevel)
                blockers.Add($"Requiere taller nivel {recipe.RequiredWorkshopLevel}; tienes nivel {currentLevel}.");

            bool materialsAvailable = true;
            foreach (var cost in recipe.Costs)
            {
                int available = _state.GetAvailableItemCount(cost.Key);
                if (available < cost.Value)
                {
                    materialsAvailable = false;
                    blockers.Add($"Faltan {cost.Value - available} {CraftingSystem.GetShortItemName(cost.Key)}.");
                }
            }

            if (materialsAvailable &&
                _state.IsAtBase &&
                !_state.CanAddAtBaseAfterConsuming(
                    recipe.Output,
                    CraftingSystem.GetOutputAmount(_state, recipe),
                    recipe.Costs))
                blockers.Add("No hay espacio en la mochila o la estantería para el resultado.");

            string requirements =
                $"{recipe.Description} Requiere taller nivel {recipe.RequiredWorkshopLevel} (actual: {currentLevel}). Coste: {CraftingSystem.FormatCosts(recipe.Costs)}.";
            return blockers.Count == 0
                ? requirements
                : $"{requirements} No se puede fabricar: {string.Join(" ", blockers)}";
        }

        /// <summary>Muestra resultado, costes, disponibilidad y requisito de progresión de la receta.</summary>
        private void DrawCraftingDetailsPanel(int x, int y, int width, int height, CraftingRecipe recipe)
        {
            Raylib.DrawRectangleLines(x, y, width, height, Color.SkyBlue);
            UIHelper.DrawText("DETALLES DE LA RECETA", x + UIHelper.FontSize(10), y + UIHelper.FontSize(7), 15, Color.Gold);

            int currentLevel = _state.FurnitureLevels[BaseFurniture.CraftingTable];
            int textX = x + UIHelper.FontSize(10);
            int textY = y + UIHelper.FontSize(34);
            UIHelper.DrawText(
                $"{recipe.Name} -> x{CraftingSystem.GetOutputAmount(_state, recipe)} {CraftingSystem.GetShortItemName(recipe.Output)}",
                textX,
                textY,
                11,
                Color.RayWhite);
            textY += UIHelper.FontSize(18);

            bool levelLocked = currentLevel < recipe.RequiredWorkshopLevel;
            UIHelper.DrawText(
                $"Nivel de taller requerido: {recipe.RequiredWorkshopLevel}/3 (actual: {currentLevel}/3)",
                textX,
                textY,
                10,
                levelLocked ? Color.Orange : new Color(120, 210, 120, 255));
            textY += UIHelper.FontSize(17);

            UIHelper.DrawText("Materiales necesarios:", textX, textY, 10, Color.Gold);
            textY += UIHelper.FontSize(15);
            foreach (var cost in recipe.Costs)
            {
                int available = _state.GetAvailableItemCount(cost.Key);
                Color color = available >= cost.Value ? new Color(120, 210, 120, 255) : Color.Orange;
                GameAtlas.DrawItem(cost.Key, textX, textY, UIHelper.FontSize(12));
                UIHelper.DrawText(
                    $"{CraftingSystem.GetItemName(cost.Key)}: {cost.Value} necesarios (tienes {available})",
                    textX + UIHelper.FontSize(16),
                    textY,
                    9,
                    color);
                textY += UIHelper.FontSize(13);
            }

            bool materialsAvailable = recipe.Costs.All(cost =>
                _state.GetAvailableItemCount(cost.Key) >= cost.Value);
            if (materialsAvailable &&
                !_state.CanAddAtBaseAfterConsuming(
                    recipe.Output,
                    CraftingSystem.GetOutputAmount(_state, recipe),
                    recipe.Costs))
            {
                UIHelper.DrawText(
                    "No hay espacio para guardar el resultado en mochila/estantería.",
                    textX,
                    textY,
                    9,
                    Color.Orange);
                textY += UIHelper.FontSize(13);
            }

            textY += UIHelper.FontSize(3);
            UIHelper.DrawText("Función:", textX, textY, 10, Color.Gold);
            textY += UIHelper.FontSize(14);
            foreach (string line in UIHelper.WrapText(recipe.Description, width - UIHelper.FontSize(20), 10))
            {
                int bottomLimit = y + height - UIHelper.FontSize(levelLocked ? 24 : 4);
                if (textY + UIHelper.FontSize(12) > bottomLimit)
                    break;
                UIHelper.DrawText(line, textX, textY, 10, Color.LightGray);
                textY += UIHelper.FontSize(13);
            }

            if (levelLocked)
            {
                UIHelper.DrawText(
                    $"Mejora la mesa de crafteo al nivel {recipe.RequiredWorkshopLevel} para desbloquear esta receta.",
                    textX,
                    y + height - UIHelper.FontSize(21),
                    9,
                    Color.Orange);
            }
        }

        /// <summary>Muestra eventos o, según el contexto, el almacén, combate o botín.</summary>
        private void DrawEventsPanel(int x, int y, int width, int height)
        {
            Raylib.DrawRectangle(x, y, width, height, new Color(5, 9, 16, 215));
            if (_view == View.Crafting && _hoveredRecipe != null)
            {
                DrawCraftingDetailsPanel(x, y, width, height, _hoveredRecipe);
                return;
            }

            if (_state.IsAtBase && _view == View.Inventory)
            {
                DrawBaseStoragePanel(x, y, width, height);
                return;
            }

            if (!_state.IsAtBase && _state.CurrentRoom is { HasLoot: false } combatRoom)
            {
                DrawCombatPanel(x, y, width, height, combatRoom);
                return;
            }

            if (!_state.IsAtBase && _state.CurrentRoom is { HasLoot: true, HasRemainingLoot: true } room)
            {
                DrawLootInventoryPanel(x, y, width, height, room);
                return;
            }

            Raylib.DrawRectangleLines(x, y, width, height, Color.Gray);
            UIHelper.DrawText("EVENTOS Y SISTEMAS", x + UIHelper.FontSize(10), y + UIHelper.FontSize(7), 16, Color.Gold);

            if (_state.ActiveEvents.Count == 0)
            {
                int recyclerLevel = _state.FurnitureLevels[BaseFurniture.AirRecycler];
                string oxygenStatus = _state.IsOxygenGeneratorWorking
                    ? $"Sin eventos: oxígeno +{2 + Math.Max(0, recyclerLevel - 1)}/h."
                    : "Generador averiado: oxígeno -6/h.";
                UIHelper.DrawText(oxygenStatus, x + UIHelper.FontSize(10), y + UIHelper.FontSize(37), 12, Color.LightGray);
                return;
            }

            int inset = UIHelper.FontSize(8);
            int cardTop = y + UIHelper.FontSize(34);
            int cardHeight = Math.Max(UIHelper.FontSize(56), (height - UIHelper.FontSize(42)) / _state.ActiveEvents.Count);
            var events = _state.ActiveEvents.ToArray();
            for (int i = 0; i < events.Length; i++)
            {
                var active = events[i];
                var eventData = active.EventData;
                int cardY = cardTop + i * cardHeight;
                int innerWidth = width - inset * 2;
                int iconSize = Math.Min(UIHelper.FontSize(30), cardHeight - UIHelper.FontSize(28));
                GameAtlas.DrawEventIcon(GetEventIcon(eventData.Title), x + inset, cardY, iconSize);
                int textX = x + inset + iconSize + UIHelper.FontSize(6);
                UIHelper.DrawText($"{eventData.Title} ({active.RemainingHours} h)", textX, cardY, 12, Color.Orange);
                UIHelper.DrawText(eventData.EffectDescription, textX, cardY + UIHelper.FontSize(15), 10, Color.Red);
                int buttonHeight = Math.Min(UIHelper.FontSize(23), cardHeight - UIHelper.FontSize(32));
                if (buttonHeight >= UIHelper.FontSize(18) &&
                    UIHelper.DrawButton(
                        new Rectangle(x + inset, cardY + cardHeight - buttonHeight, innerWidth, buttonHeight),
                        eventData.InteractionLabel,
                        Color.DarkBlue,
                        $"{eventData.InteractionDescription} Consume {eventData.InteractionHours} h; el incidente y los demás sistemas siguen avanzando durante la acción.")
                    && _state.PlayerStats.IsAlive)
                {
                    _timeSystem.AdvanceTime(_state, eventData.InteractionHours);
                    if (_state.PlayerStats.IsAlive)
                    {
                        if (_eventSystem.InteractWithEvent(_state, eventData))
                            _audioManager.PlayEffect(AudioEffect.ItemUse);
                    }
                }
            }
        }

        /// <summary>Muestra suministros compartidos y permite guardar, retirar y usar objetos.</summary>
        private void DrawBaseStoragePanel(int x, int y, int width, int height)
        {
                Raylib.DrawRectangleLines(x, y, width, height, Color.SkyBlue);
                UIHelper.DrawText("ESTANTERÍA DE LA BASE", x + UIHelper.FontSize(10), y + UIHelper.FontSize(7), 15, Color.Gold);

                int buttonWidth = UIHelper.FontSize(66);
                if (UIHelper.DrawButton(
                        new Rectangle(x + width - buttonWidth - UIHelper.FontSize(8), y + UIHelper.FontSize(5), buttonWidth, UIHelper.FontSize(23)),
                        "Guardar todo",
                        Color.DarkBlue,
                        "Deposita todo lo que quepa en la estantería; lo que exceda la capacidad se queda en tu mochila."))
                {
                    int deposited = _state.DepositCarriedItems();
                    _state.AddLog(deposited > 0
                        ? $"Guardaste {deposited} objetos en la estantería de la base."
                        : "No se pudo guardar nada: la mochila está vacía o la estantería está llena.");
                }

                UIHelper.DrawText(
                    $"Almacén: {_state.BaseStorage.UsedCapacity}/{_state.BaseStorage.Capacity} objetos | Mochila: {_state.Inventory.UsedSlots}/{_state.Inventory.MaxSlots} slots",
                    x + UIHelper.FontSize(10),
                    y + UIHelper.FontSize(29),
                    9,
                    Color.LightGray);

                var items = Enum.GetValues<ResourceItem>();
                int columns = 2;
                int rows = (items.Length + columns - 1) / columns;
                int inset = UIHelper.FontSize(8);
                int gap = UIHelper.FontSize(5);
                int top = y + UIHelper.FontSize(47);
                int cellWidth = (width - inset * 2 - gap) / columns;
                int rowHeight = Math.Max(UIHelper.FontSize(16), (height - UIHelper.FontSize(53)) / rows);
                int buttonGap = UIHelper.FontSize(3);
                int actionWidth = UIHelper.FontSize(52);

                for (int i = 0; i < items.Length; i++)
                {
                    ResourceItem item = items[i];
                    int column = i / rows;
                    int row = i % rows;
                    int cellX = x + inset + column * (cellWidth + gap);
                    int cellY = top + row * rowHeight;
                    int amount = _state.BaseStorage.Get(item);
                    int actions = InventorySystem.CanUse(_state, item) &&
                        amount > 0 &&
                        !InventorySystem.IsEquipment(item)
                        ? 2
                        : 1;
                    int labelWidth = cellWidth - (actionWidth + buttonGap) * actions - UIHelper.FontSize(7);
                    var labelRect = new Rectangle(cellX, cellY, Math.Max(1, labelWidth), rowHeight);
                    int itemIconSize = Math.Min(UIHelper.FontSize(12), Math.Max(1, rowHeight - UIHelper.FontSize(2)));
                    GameAtlas.DrawItem(
                        item,
                        cellX,
                        cellY + (rowHeight - itemIconSize) / 2,
                        itemIconSize);
                    Raylib.BeginScissorMode((int)labelRect.X, (int)labelRect.Y, (int)labelRect.Width, (int)labelRect.Height);
                    UIHelper.DrawText(
                        $"{CraftingSystem.GetShortItemName(item)} x{amount}",
                        cellX + itemIconSize + UIHelper.FontSize(3),
                        cellY + Math.Max(1, (rowHeight - UIHelper.FontSize(8)) / 2),
                        8,
                        amount > 0 ? Color.RayWhite : Color.Gray);
                    Raylib.EndScissorMode();

                    int withdrawX = cellX + cellWidth - actionWidth;
                    if (amount > 0 &&
                        UIHelper.DrawButton(
                            new Rectangle(withdrawX, cellY, actionWidth, Math.Min(rowHeight, UIHelper.FontSize(19))),
                            "Llevar",
                            _state.Inventory.GetAddCapacity(item) > 0 ? Color.DarkGreen : Color.DarkGray,
                            $"Retira de la estantería tantas unidades de {CraftingSystem.GetItemName(item)} como quepan en tu mochila."))
                    {
                        int moved = _state.WithdrawFromBase(item, amount);
                        if (moved > 0)
                            _audioManager.PlayEffect(AudioEffect.LootPickup);
                        _state.AddLog(moved > 0
                            ? $"Llevaste {moved} {CraftingSystem.GetShortItemName(item)} de la estantería."
                            : "No hay espacio en la mochila para retirar ese objeto.");
                    }

                    if (actions == 2 &&
                        UIHelper.DrawButton(
                            new Rectangle(withdrawX - actionWidth - buttonGap, cellY, actionWidth, Math.Min(rowHeight, UIHelper.FontSize(19))),
                            "Usar",
                            Color.DarkBlue,
                            GetItemTooltip(item)))
                    {
                        if (_inventorySystem.Use(_state, item))
                            _audioManager.PlayEffect(AudioEffect.ItemUse);
                    }

                    if (amount > 0)
                    {
                        var mouse = Raylib.GetMousePosition();
                        if (Raylib.CheckCollisionPointRec(mouse, labelRect))
                            UIHelper.RegisterHoverTooltip(GetItemTooltip(item), mouse, 1);
                }
            }
        }

        /// <summary>Muestra el menú de botín con páginas, selector de objeto, deslizador y cantidad exacta.</summary>
        private void DrawLootInventoryPanel(int x, int y, int width, int height, RoomEncounter room)
        {
            if (_lootRoom != room)
            {
                _lootRoom = room;
                _lootPage = 0;
                _selectedLootItem = null;
                _isEditingLootQuantity = false;
            }

            Raylib.DrawRectangleLines(x, y, width, height, Color.Gold);
            UIHelper.DrawText($"SAQUEO | {room.Name}", x + UIHelper.FontSize(10), y + UIHelper.FontSize(7), 15, Color.Gold);
            UIHelper.DrawText(
                $"Carga: {_state.Inventory.UsedSlots}/{_state.Inventory.MaxSlots} slots | Mochila Nv.{_state.Inventory.BackpackLevel}/3",
                x + UIHelper.FontSize(10),
                y + UIHelper.FontSize(30),
                9,
                Color.LightGray);

            int inset = UIHelper.FontSize(10);
            var items = LootResourceItems
                .Where(item => room.GetLootAmount(item) > 0)
                .ToList();
            if (room.SpecialItem.HasValue &&
                room.GetLootAmount(room.SpecialItem.Value) > 0 &&
                !items.Contains(room.SpecialItem.Value))
                items.Add(room.SpecialItem.Value);

            if (items.Count == 0)
            {
                UIHelper.DrawText("El alijo ya no contiene objetos.", x + inset, y + UIHelper.FontSize(55), 11, Color.Gray);
                return;
            }

            int rowHeight = UIHelper.FontSize(22);
            int pageSize = Math.Min(LootPageSize, items.Count);
            int controlsHeight = GetLootControlsHeight(width);
            while (pageSize > 1)
            {
                int candidatePages = (items.Count + pageSize - 1) / pageSize;
                int navigationHeight = candidatePages > 1 ? UIHelper.FontSize(22) : 2;
                int requiredHeight =
                    UIHelper.FontSize(48) +
                    pageSize * rowHeight +
                    UIHelper.FontSize(2) +
                    navigationHeight +
                    controlsHeight +
                    UIHelper.FontSize(5);
                if (requiredHeight <= height)
                    break;
                pageSize--;
            }

            int totalPages = (items.Count + pageSize - 1) / pageSize;
            _lootPage = Math.Clamp(_lootPage, 0, totalPages - 1);
            if (!_selectedLootItem.HasValue || !items.Contains(_selectedLootItem.Value))
                SelectLootItem(items[0], room);

            int listTop = y + UIHelper.FontSize(48);
            int firstItem = _lootPage * pageSize;
            int lastItem = Math.Min(firstItem + pageSize, items.Count);
            int buttonWidth = UIHelper.FontSize(72);

            for (int i = firstItem; i < lastItem; i++)
            {
                ResourceItem item = items[i];
                int rowY = listTop + (i - firstItem) * rowHeight;
                bool selected = _selectedLootItem == item;
                var row = new Rectangle(x + inset, rowY, width - inset * 2, rowHeight - 1);
                Raylib.DrawRectangleRec(row, selected ? new Color(34, 65, 78, 255) : new Color(24, 29, 38, 255));
                Raylib.DrawRectangleLines((int)row.X, (int)row.Y, (int)row.Width, (int)row.Height, selected ? Color.SkyBlue : Color.Gray);

                int iconSize = Math.Min(UIHelper.FontSize(16), rowHeight - 4);
                int contentY = rowY + (rowHeight - iconSize) / 2;
                GameAtlas.DrawItem(item, x + inset + UIHelper.FontSize(3), contentY, iconSize);
                UIHelper.DrawText(
                    $"{CraftingSystem.GetShortItemName(item)} x{room.GetLootAmount(item)}",
                    x + inset + iconSize + UIHelper.FontSize(8),
                    rowY + (rowHeight - UIHelper.FontSize(9)) / 2,
                    9,
                    Color.RayWhite);
                if (UIHelper.DrawButton(
                        new Rectangle(x + width - inset - buttonWidth, rowY, buttonWidth, rowHeight - 1),
                        selected ? "Elegido" : "Elegir",
                        selected ? Color.DarkGreen : Color.DarkBlue,
                        "Selecciona este objeto para ajustar cuántas unidades llevar."))
                    SelectLootItem(item, room);
            }

            int navigationY = listTop + pageSize * rowHeight + 2;
            if (totalPages > 1)
            {
                int navigationGap = UIHelper.FontSize(4);
                int pageLabelWidth = UIHelper.FontSize(36);
                int navigationWidth = (width - inset * 2 - pageLabelWidth - navigationGap * 2) / 2;
                if (UIHelper.DrawButton(
                        new Rectangle(x + inset, navigationY, navigationWidth, UIHelper.FontSize(17)),
                        "Anterior",
                        Color.DarkBlue)
                    && _lootPage > 0)
                    _lootPage--;
                if (UIHelper.DrawButton(
                        new Rectangle(x + width - inset - navigationWidth, navigationY, navigationWidth, UIHelper.FontSize(17)),
                        "Siguiente",
                        Color.DarkBlue)
                    && _lootPage < totalPages - 1)
                    _lootPage++;
                UIHelper.DrawText(
                    $"{_lootPage + 1}/{totalPages}",
                    x + width / 2 - UIHelper.FontSize(14),
                    navigationY + UIHelper.FontSize(1),
                    8,
                    Color.LightGray);
            }

            int detailsY = navigationY + (totalPages > 1 ? UIHelper.FontSize(22) : 2);
            DrawLootQuantityControls(x, y, width, height, room, _selectedLootItem!.Value, detailsY);
        }

        /// <summary>Selecciona un objeto y establece inicialmente la cantidad máxima que cabe.</summary>
        private void SelectLootItem(ResourceItem item, RoomEncounter room)
        {
            _selectedLootItem = item;
            _lootQuantityText = GetMaxLootQuantity(room, item).ToString();
            _isEditingLootQuantity = false;
        }

        /// <summary>Dibuja el deslizador, el campo numérico editable y la acción para recoger el objeto.</summary>
        private void DrawLootQuantityControls(
            int x,
            int y,
            int width,
            int height,
            RoomEncounter room,
            ResourceItem item,
            int top)
        {
            int inset = UIHelper.FontSize(10);
            int maxQuantity = GetMaxLootQuantity(room, item);
            UpdateLootQuantityInput(x, width, maxQuantity, top);
            int quantity = int.TryParse(_lootQuantityText, out int parsed)
                ? Math.Clamp(parsed, 0, maxQuantity)
                : 0;
            if (!_isEditingLootQuantity)
                _lootQuantityText = quantity.ToString();

            UIHelper.DrawText(
                $"{CraftingSystem.GetItemName(item)} | Cantidad: {quantity}/{maxQuantity}",
                x + inset,
                top,
                9,
                Color.Gold);

            int sliderY = top + UIHelper.FontSize(15);
            var slider = new Rectangle(
                x + inset,
                sliderY,
                width - inset * 2,
                UIHelper.FontSize(10));
            Raylib.DrawRectangleRec(slider, Color.DarkGray);
            if (maxQuantity > 0)
            {
                float fraction = (float)quantity / maxQuantity;
                Raylib.DrawRectangleRec(
                    new Rectangle(slider.X, slider.Y, slider.Width * fraction, slider.Height),
                    Color.SkyBlue);
                Raylib.DrawCircle(
                    (int)(slider.X + slider.Width * fraction),
                    (int)(slider.Y + slider.Height / 2),
                    Math.Max(4, UIHelper.FontSize(6) / 2),
                    Color.RayWhite);
                var mouse = Raylib.GetMousePosition();
                if (Raylib.IsMouseButtonDown(MouseButton.Left) &&
                    Raylib.CheckCollisionPointRec(mouse, slider))
                {
                    quantity = Math.Clamp(
                        (int)MathF.Round((mouse.X - slider.X) / slider.Width * maxQuantity),
                        0,
                        maxQuantity);
                    _lootQuantityText = quantity.ToString();
                    _isEditingLootQuantity = false;
                }
            }
            Raylib.DrawRectangleLines((int)slider.X, (int)slider.Y, (int)slider.Width, (int)slider.Height, Color.Gray);

            bool compactControls = width >= UIHelper.FontSize(330);
            bool wideControls = width >= UIHelper.FontSize(420);
            var amountField = GetLootQuantityField(x, width, top);
            int fieldY = (int)amountField.Y;
            UIHelper.DrawText(
                compactControls ? "Exacta:" : "Cantidad exacta:",
                x + inset,
                fieldY + UIHelper.FontSize(3),
                8,
                Color.LightGray);
            Raylib.DrawRectangleRec(
                amountField,
                _isEditingLootQuantity ? new Color(38, 54, 72, 255) : new Color(22, 27, 35, 255));
            Raylib.DrawRectangleLines(
                (int)amountField.X,
                (int)amountField.Y,
                (int)amountField.Width,
                (int)amountField.Height,
                _isEditingLootQuantity ? Color.SkyBlue : Color.Gray);
            UIHelper.DrawText(
                _lootQuantityText + (_isEditingLootQuantity ? "|" : ""),
                (int)amountField.X + UIHelper.FontSize(5),
                (int)amountField.Y + UIHelper.FontSize(2),
                9,
                Color.RayWhite);
            if (Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), amountField))
            {
                UIHelper.RegisterHoverTooltip(
                    "Haz clic y escribe una cantidad exacta usando números. Pulsa Enter para terminar.",
                    Raylib.GetMousePosition(),
                    2);
            }

            int takeY = compactControls ? fieldY : fieldY + UIHelper.FontSize(23);
            int takeWidth = compactControls ? UIHelper.FontSize(105) : width - inset * 2;
            int allWidth = wideControls ? UIHelper.FontSize(120) : width - inset * 2;
            int actionGap = Math.Max(3, (int)MathF.Round(UIHelper.Scale * 4f));
            int allX = wideControls ? x + width - inset - allWidth : x + inset;
            int takeX = wideControls
                ? allX - actionGap - takeWidth
                : compactControls
                    ? x + width - inset - takeWidth
                    : x + inset;
            int bottomMargin = UIHelper.FontSize(5);
            int takeHeight = Math.Min(UIHelper.FontSize(24), Math.Max(1, y + height - takeY - bottomMargin));
            bool canTake = quantity > 0 && maxQuantity > 0;
            if (UIHelper.DrawButton(
                    new Rectangle(takeX, takeY, takeWidth, takeHeight),
                    compactControls ? $"Llevar x{quantity}" : $"Llevar {quantity} {CraftingSystem.GetShortItemName(item)}",
                    canTake ? Color.DarkGreen : Color.DarkGray,
                    canTake
                        ? "Recoge la cantidad elegida. La primera recogida del alijo consume 1 hora; después puedes seguir eligiendo objetos sin coste adicional de saqueo."
                        : "No hay espacio disponible o la cantidad seleccionada es cero.")
                && canTake)
            {
                int collected = _explorationSystem.CollectLoot(_state, item, quantity);
                if (collected > 0)
                    _audioManager.PlayEffect(AudioEffect.LootPickup);
                if (collected > 0 && _state.CurrentRoom == room && room.GetLootAmount(item) > 0)
                    _lootQuantityText = GetMaxLootQuantity(room, item).ToString();
            }

            int collectAllY = wideControls ? takeY : takeY + takeHeight + actionGap;
            int collectAllHeight = Math.Min(
                UIHelper.FontSize(24),
                Math.Max(1, y + height - collectAllY - bottomMargin));
            if (UIHelper.DrawButton(
                    new Rectangle(allX, collectAllY, allWidth, collectAllHeight),
                    "Llevar todo",
                    Color.DarkBlue,
                    "Recoge automáticamente la mayor cantidad posible de cada recurso y objeto del alijo. Lo que no quepa permanece en la sala; solo la primera recogida consume una hora.")
                && _state.PlayerStats.IsAlive)
            {
                int collected = _explorationSystem.CollectAllLoot(_state);
                if (collected > 0)
                    _audioManager.PlayEffect(AudioEffect.LootPickup);
                if (collected > 0 && _state.CurrentRoom == room &&
                    _selectedLootItem.HasValue &&
                    room.GetLootAmount(_selectedLootItem.Value) > 0)
                    _lootQuantityText = GetMaxLootQuantity(room, _selectedLootItem.Value).ToString();
            }
        }

        /// <summary>Calcula el espacio vertical necesario para el selector según el ancho del panel.</summary>
        private static int GetLootControlsHeight(int width)
        {
            if (width >= UIHelper.FontSize(420))
                return UIHelper.FontSize(58);
            if (width >= UIHelper.FontSize(330))
                return UIHelper.FontSize(94);
            return UIHelper.FontSize(116);
        }

        /// <summary>Calcula el rectángulo compartido del campo numérico y su manejador de teclado.</summary>
        private static Rectangle GetLootQuantityField(int x, int width, int top)
        {
            int inset = UIHelper.FontSize(10);
            int sliderY = top + UIHelper.FontSize(15);
            int fieldY = sliderY + UIHelper.FontSize(15);
            int fieldWidth = UIHelper.FontSize(65);
            bool compactControls = width >= UIHelper.FontSize(330);
            int fieldX = compactControls
                ? x + inset + UIHelper.FontSize(55)
                : x + width - inset - fieldWidth;
            return new Rectangle(fieldX, fieldY, fieldWidth, UIHelper.FontSize(19));
        }

        /// <summary>Actualiza el campo de cantidad con clic, retroceso, dígitos y confirmación de teclado.</summary>
        private void UpdateLootQuantityInput(int x, int width, int maxQuantity, int top)
        {
            var field = GetLootQuantityField(x, width, top);
            if (Raylib.IsMouseButtonPressed(MouseButton.Left))
            {
                if (Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), field))
                {
                    _isEditingLootQuantity = true;
                    _lootQuantityText = "";
                }
                else
                {
                    _isEditingLootQuantity = false;
                }
            }

            if (!_isEditingLootQuantity)
                return;

            if (Raylib.IsKeyPressed(KeyboardKey.Enter))
                _isEditingLootQuantity = false;
            else if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && _lootQuantityText.Length > 0)
                _lootQuantityText = _lootQuantityText.Substring(0, _lootQuantityText.Length - 1);

            int character = Raylib.GetCharPressed();
            while (character > 0)
            {
                if (character >= '0' && character <= '9' && _lootQuantityText.Length < 8)
                    _lootQuantityText += (char)character;
                character = Raylib.GetCharPressed();
            }

            if (_lootQuantityText.Length > 0 && int.TryParse(_lootQuantityText, out int parsed))
                _lootQuantityText = Math.Clamp(parsed, 0, maxQuantity).ToString();
        }

        /// <summary>Limita la recogida al botín restante y a la capacidad actual del inventario.</summary>
        private int GetMaxLootQuantity(RoomEncounter room, ResourceItem item) =>
            Math.Min(room.GetLootAmount(item), _state.Inventory.GetAddCapacity(item));

        /// <summary>Dibuja las ilustraciones y la salud de los enemigos durante el combate.</summary>
        private static void DrawCombatPanel(int x, int y, int width, int height, RoomEncounter room)
        {
            Raylib.DrawRectangleLines(x, y, width, height, Color.Orange);
            UIHelper.DrawText($"ENCUENTRO | {room.Name}", x + UIHelper.FontSize(10), y + UIHelper.FontSize(7), 15, Color.Orange);
            var descriptionLines = UIHelper.WrapText(room.Description, width - UIHelper.FontSize(20), 11);
            int textY = y + UIHelper.FontSize(34);
            foreach (string line in descriptionLines.Take(2))
            {
                UIHelper.DrawText(line, x + UIHelper.FontSize(10), textY, 11, Color.LightGray);
                textY += UIHelper.FontSize(14);
            }

            int cellWidth = (width - UIHelper.FontSize(20)) / Math.Min(4, Math.Max(1, room.Enemies.Count));
            int enemySize = Math.Max(1, Math.Min(UIHelper.FontSize(72), cellWidth - UIHelper.FontSize(8)));
            int enemyTop = textY + UIHelper.FontSize(8);
            int shown = Math.Min(room.Enemies.Count, 4);
            for (int i = 0; i < shown; i++)
            {
                var enemy = room.Enemies[i];
                int enemyX = x + UIHelper.FontSize(10) + i * cellWidth;
                GameAtlas.DrawEnemy(enemy.Id, enemyX + (cellWidth - enemySize) / 2, enemyTop, enemySize);
                UIHelper.DrawText(
                    $"{enemy.Name} {enemy.CurrentHealth:0}/{enemy.MaxHealth:0}",
                    enemyX,
                    enemyTop + enemySize + UIHelper.FontSize(4),
                    9,
                    Color.Orange);
            }

            if (room.Enemies.Count > shown)
                UIHelper.DrawText($"+{room.Enemies.Count - shown} enemigos en la horda", x + UIHelper.FontSize(10), enemyTop + enemySize + UIHelper.FontSize(24), 10, Color.Orange);
        }

        /// <summary>Muestra niveles, efectos, costes y botones de muebles por página.</summary>
        private void DrawFurniture(int x, int y, int width, int height)
        {
            int inset = UIHelper.FontSize(10);
            int buttonWidth = UIHelper.FontSize(58);
            int upgradeWidth = UIHelper.FontSize(76);
            int totalPages = (Enum.GetValues<BaseFurniture>().Length + FurniturePageSize - 1) / FurniturePageSize;
            _furniturePage = Math.Clamp(_furniturePage, 0, totalPages - 1);
            int rowHeight = Math.Max(UIHelper.FontSize(42), (height - UIHelper.FontSize(82)) / FurniturePageSize);
            int rowY = y + UIHelper.FontSize(36);
            var furnitureItems = Enum.GetValues<BaseFurniture>();
            int firstFurniture = _furniturePage * FurniturePageSize;
            int lastFurniture = Math.Min(firstFurniture + FurniturePageSize, furnitureItems.Length);

            for (int i = firstFurniture; i < lastFurniture; i++)
            {
                BaseFurniture furniture = furnitureItems[i];
                int level = _furnitureSystem.GetLevel(_state, furniture);
                string effect = BaseFurnitureSystem.GetEffect(furniture, level);
                var rowRect = new Rectangle(x + inset, rowY, width - inset * 2, rowHeight - UIHelper.FontSize(3));
                Raylib.DrawRectangleLines((int)rowRect.X, (int)rowRect.Y, (int)rowRect.Width, (int)rowRect.Height, Color.Gray);
                int iconSize = UIHelper.FontSize(20);
                GameAtlas.DrawFurniture(furniture, x + inset, rowY, iconSize);
                int labelX = x + inset + iconSize + UIHelper.FontSize(4);
                string levelLabel = level == 0 ? "Sin instalar" : $"Nv.{level}/3";
                UIHelper.DrawText($"{BaseFurnitureSystem.GetName(furniture)} | {levelLabel}", labelX, rowY + UIHelper.FontSize(2), 10, Color.Gold);

                int upgradeX = x + width - inset - upgradeWidth;
                bool usable = furniture is BaseFurniture.Bed or BaseFurniture.CoffeeMachine or BaseFurniture.MedicalCabinet;
                bool showUseButton = usable && level > 0;
                int useX = upgradeX - buttonWidth - UIHelper.FontSize(5);
                var upgradeCost = level < 3 ? _furnitureSystem.GetUpgradeCost(_state, furniture) : null;
                string upgradeLabel = level == 0 ? "Instalar" : "Mejorar";
                string costLabel = level >= 3
                    ? "Nivel máximo alcanzado."
                    : $"{(level == 0 ? "Instalación" : $"Mejora a nivel {level + 1}")}: {FormatFurnitureCosts(upgradeCost!)}";
                var costLines = UIHelper.WrapText(costLabel, width - inset * 2 - UIHelper.FontSize(8), 8);
                bool hasAllMaterials = upgradeCost == null ||
                    upgradeCost.All(cost => _state.GetAvailableItemCount(cost.Key) >= cost.Value);
                Color requirementsColor = level >= 3
                    ? Color.LightGray
                    : hasAllMaterials ? new Color(120, 210, 120, 255) : Color.Orange;

                int descriptionWidth = width - inset * 2 - UIHelper.FontSize(8);
                var effectLines = UIHelper.WrapText(effect, descriptionWidth, 8);
                int maxEffectLines = Math.Max(1, (rowHeight - UIHelper.FontSize(38)) / UIHelper.FontSize(10));
                for (int line = 0; line < Math.Min(maxEffectLines, effectLines.Count); line++)
                    UIHelper.DrawText(
                        effectLines[line],
                        x + inset,
                        rowY + UIHelper.FontSize(17 + line * 10),
                        8,
                        Color.LightGray);

                int displayedCostLines = Math.Min(2, costLines.Count);
                int costY = rowY + rowHeight - UIHelper.FontSize(12 + Math.Max(0, displayedCostLines - 1) * 9);
                for (int line = 0; line < displayedCostLines; line++)
                    UIHelper.DrawText(
                        costLines[line],
                        x + inset,
                        costY + line * UIHelper.FontSize(9),
                        8,
                        requirementsColor);

                if (showUseButton &&
                    UIHelper.DrawButton(
                        new Rectangle(useX, rowY + UIHelper.FontSize(1), buttonWidth, UIHelper.FontSize(19)),
                        "Usar",
                        Color.DarkGreen,
                        effect))
                {
                    if (_furnitureSystem.Use(_state, furniture))
                        _audioManager.PlayEffect(AudioEffect.ItemUse);
                }

                bool canUpgrade = _furnitureSystem.CanUpgrade(_state, furniture);
                string upgradeTooltip = level >= 3
                    ? "Este mueble alcanzó el nivel máximo."
                    : $"{(level == 0 ? "Instala" : "Mejora")} {BaseFurnitureSystem.GetName(furniture)}. {effect} Requisitos: {CraftingSystem.FormatCosts(upgradeCost!)}.";
                if (level < 3 &&
                    UIHelper.DrawButton(
                        new Rectangle(upgradeX, rowY + UIHelper.FontSize(1), upgradeWidth, UIHelper.FontSize(19)),
                        upgradeLabel,
                        canUpgrade ? Color.DarkBlue : Color.DarkGray,
                        upgradeTooltip))
                {
                    if (_furnitureSystem.Upgrade(_state, furniture))
                        _audioManager.PlayEffect(AudioEffect.Craft);
                }

                rowY += rowHeight;
            }

            int navY = y + height - UIHelper.FontSize(31);
            int navGap = UIHelper.FontSize(6);
            int navWidth = (width - inset * 2 - navGap * 2) / 3;
            if (UIHelper.DrawButton(new Rectangle(x + inset, navY, navWidth, UIHelper.FontSize(24)), "Anterior", Color.DarkBlue)
                && _furniturePage > 0)
                _furniturePage--;
            if (UIHelper.DrawButton(
                    new Rectangle(x + inset + navWidth + navGap, navY, navWidth, UIHelper.FontSize(24)),
                    "Siguiente",
                    Color.DarkBlue)
                && _furniturePage < totalPages - 1)
                _furniturePage++;
            if (UIHelper.DrawButton(
                    new Rectangle(x + inset + (navWidth + navGap) * 2, navY, navWidth, UIHelper.FontSize(24)),
                    "Volver a la base",
                    Color.DarkGray))
                _view = View.Base;
        }

        /// <summary>Dibuja mensajes recientes con hora en el panel inferior de la bitácora.</summary>
        private void DrawLog(int y)
        {
            int width = Raylib.GetScreenWidth();
            int height = Raylib.GetScreenHeight();
            int margin = UIHelper.FontSize(24);
            int panelHeight = height - y - UIHelper.FontSize(14);
            Raylib.DrawRectangle(margin, y, width - margin * 2, panelHeight, new Color(5, 9, 16, 215));
            Raylib.DrawRectangleLines(margin, y, width - margin * 2, panelHeight, Color.Gray);
            UIHelper.DrawText("BITÁCORA | Registro de expedición y supervivencia", margin + UIHelper.FontSize(12), y + UIHelper.FontSize(8), 16, Color.Gold);

            int font = 12;
            int lineHeight = UIHelper.FontSize(font + 4);
            int textWidth = width - margin * 2 - UIHelper.FontSize(24);
            int availableLines = Math.Max(1, (panelHeight - UIHelper.FontSize(39)) / lineHeight);
            int textY = y + UIHelper.FontSize(32);
            int renderedLines = 0;

            foreach (string entry in _state.EventLog)
            {
                var lines = UIHelper.WrapText(entry, textWidth, font);
                if (renderedLines + lines.Count > availableLines)
                    break;

                foreach (string line in lines)
                {
                    UIHelper.DrawText(line, margin + UIHelper.FontSize(12), textY, font, Color.LightGray);
                    textY += lineHeight;
                    renderedLines++;
                }
            }
        }

        /// <summary>Formatea los requisitos de muebles y cantidades transportadas para la interfaz.</summary>
        private string FormatFurnitureCosts(System.Collections.Generic.IReadOnlyDictionary<ResourceItem, int> costs) =>
            string.Join(
                " | ",
                costs.Select(cost =>
                    $"{CraftingSystem.GetShortItemName(cost.Key)} x{cost.Value} (tienes {_state.Inventory.Get(cost.Key)})"));

        /// <summary>Dibuja una línea de texto centrada con respecto al ancho de ventana.</summary>
        private static void DrawCenteredText(string text, int y, int fontSize, Color color)
        {
            int x = (Raylib.GetScreenWidth() - UIHelper.MeasureText(text, fontSize)) / 2;
            UIHelper.DrawText(text, x, y, fontSize, color);
        }

        /// <summary>Devuelve el efecto del objeto y las instrucciones de uso según el contexto.</summary>
        private string GetItemTooltip(ResourceItem item) => item switch
        {
            ResourceItem.Scrap => "Material básico para fabricar equipo y mejorar muebles de la base.",
            ResourceItem.ElectronicParts => "Componentes para baterías, armas de fuego, filtros, reparaciones y muebles tecnológicos.",
            ResourceItem.Fabric => "Se usa en botiquines, mochilas, armaduras, camas y equipo médico.",
            ResourceItem.Chemicals => "Reactivos para tratamientos, oxígeno portátil, reparaciones, explosivos y otros consumibles.",
            ResourceItem.Rations => "Consume una ración para recuperar 30 de energía. Pasa 1 hora.",
            ResourceItem.Medkits => "Consume un botiquín para recuperar 35 de salud. Pasa 1 hora.",
            ResourceItem.OxygenFilters => "En la base, úsalo cuando el generador de oxígeno esté averiado: lo repara y añade 15 de oxígeno. No restablece la energía eléctrica.",
            ResourceItem.Batteries => "En la base, úsala cuando se haya cortado la energía eléctrica. Restablece la energía de la estación, reduce el drenaje de energía del jugador y la penalización de cordura; no repara el generador de oxígeno.",
            ResourceItem.RepairKits => "En la base, repara el generador de oxígeno si está averiado; si el generador funciona, restablece la energía eléctrica. No se puede gastar si ambos sistemas funcionan.",
            ResourceItem.OxygenCanisters => "Consumible portátil: úsalo desde el inventario para recuperar 40 de oxígeno. Pasa 1 hora.",
            ResourceItem.Steel => "Metal para fabricar armas, armadura, munición y mejorar varios muebles.",
            ResourceItem.CircuitBoards => "Componente avanzado para armas de fuego, granadas, el reciclador de aire y mejoras tecnológicas.",
            ResourceItem.WeaponPipe => "Arma melee tier 1: inflige 18 de daño sin consumir munición. Se usa si el arma a distancia no tiene balas.",
            ResourceItem.WeaponBlade => "Arma melee tier 2: inflige 28 de daño sin consumir munición. Se usa si el arma a distancia no tiene balas.",
            ResourceItem.WeaponMachete => "Arma melee tier 3: inflige 38 de daño sin consumir munición. Se usa si el arma a distancia no tiene balas.",
            ResourceItem.WeaponPistol => "Arma a distancia: inflige 32 de daño y tiene prioridad automática mientras haya balas. Cada ataque consume 1 munición.",
            ResourceItem.WeaponShotgun => "Arma a distancia: inflige 46 de daño y tiene prioridad automática mientras haya cartuchos. Cada ataque consume 1.",
            ResourceItem.Ammunition => "Munición exclusiva para la pistola de chatarra. Cada disparo consume 1 bala.",
            ResourceItem.ShotgunShells => "Cartuchos exclusivos para la escopeta artesanal. Cada disparo consume 1.",
            ResourceItem.ArmorPlates => "Kit de placas consumible, no se equipa. Añade hasta 25 puntos de durabilidad; esas placas absorben daño antes que la armadura y se desgastan al protegerte.",
            ResourceItem.ArmorTier2 => "Armadura equipable tier 2. Equípala desde el slot de armadura para reducir un 25 % el daño que atraviese tus placas. Requiere taller nivel 2.",
            ResourceItem.ArmorTier3 => "Armadura equipable tier 3. Equípala desde el slot de armadura para reducir un 40 % el daño que atraviese tus placas. Requiere taller nivel 3.",
            ResourceItem.Stimulants => "Cada dosis restaura 35 de energía y 15 de cordura. Pasa 1 hora.",
            ResourceItem.Grenades => "Durante un combate, lanza una para infligir 35 de daño a cada enemigo de la sala. Pasa 1 hora.",
            ResourceItem.Backpack => $"Mochila tier 3: equípala desde el slot de mochila para disponer de 36 slots. Si ya llevas otra, vuelve a tu inventario. Capacidad actual: {_state.Inventory.MaxSlots}.",
            ResourceItem.RusticBackpack => $"Mochila tier 2: equípala desde el slot de mochila para disponer de 28 slots. Si ya llevas otra, vuelve a tu inventario.",
            ResourceItem.CoffeeBeans => _state.FurnitureLevels[BaseFurniture.CoffeeMachine] <= 0
                ? "Ingrediente para el sillón cafetero; primero debes instalar el mueble en la base."
                : $"Consume 1 grano en la base para recuperar {15 + _state.FurnitureLevels[BaseFurniture.CoffeeMachine] * 5} de cordura y 5 de energía. Pasa 1 hora.",
            ResourceItem.Antivirals => _state.FurnitureLevels[BaseFurniture.MedicalCabinet] <= 0
                ? "Tratamiento contra la infección. Instala primero el botiquín de pared en la base."
                : $"En la base, consume 1 antiviral para reducir {15 + _state.FurnitureLevels[BaseFurniture.MedicalCabinet] * 10} de infección. Pasa 2 horas.",
            _ => "Objeto sin descripción disponible."
        };

        /// <summary>Relaciona el título de un evento con su icono correspondiente.</summary>
        private static int GetEventIcon(string title)
        {
            string normalized = title.ToLowerInvariant();
            if (normalized.Contains("fuga") || normalized.Contains("brecha")) return 2;
            if (normalized.Contains("tormenta") || normalized.Contains("solar")) return 3;
            if (normalized.Contains("virus") || normalized.Contains("infección")) return 4;
            if (normalized.Contains("energía") || normalized.Contains("batería")) return 5;
            if (normalized.Contains("oxígeno")) return 6;
            return 7;
        }

        /// <summary>Explica el daño del arma equipada, coste de munición y respuesta enemiga.</summary>
        private string GetAttackTooltip()
        {
            ResourceItem? ammo = InventorySystem.GetRequiredAmmo(_state.EquippedWeapon);
            string ammoInfo = ammo.HasValue
                ? $" Cada disparo consume 1 {CraftingSystem.GetItemName(ammo.Value)}."
                : " No consume munición.";
            return $"Infliges {InventorySystem.GetWeaponDamage(_state.EquippedWeapon)} de daño al primer enemigo.{ammoInfo} Prioridad automática: distancia con munición, luego melee y, si no hay, puños. Los enemigos restantes contraatacan; derrotarlos a todos despeja la sala y da recursos.";
        }
    }
}
