// Program.cs
using Raylib_cs;
using OxygenInDecrease.Core;
using OxygenInDecrease.Systems;
using OxygenInDecrease.UI;

namespace OxygenInDecrease
{
    /// <summary>Inicializa Raylib, construye las pantallas y administra el bucle de la aplicación.</summary>
    internal class Program
    {
        /// <summary>Inicia la aplicación y libera los recursos gráficos al salir.</summary>
        static void Main()
        {
            Raylib.InitWindow(960, 600, "Oxygen in Decrease");
            Raylib.SetWindowMinSize(960, 600);
            Raylib.SetTargetFPS(60);
            Raylib.InitAudioDevice();
            var audioManager = new AudioManager();
            UIHelper.SetAudioManager(audioManager);
            GameAtlas.Load();
            ScenarioBackgrounds.Load();

            bool exitRequested = false;
            var leaderboardStore = new LeaderboardStore();
            IGameScreen currentScreen;
            void SetScreen(IGameScreen screen) => currentScreen = screen;
            IGameScreen CreateMainMenu() => new MainMenuScreen(
                SetScreen,
                CreateGameScreen,
                () => exitRequested = true,
                leaderboardStore,
                audioManager);
            IGameScreen CreateGameScreen()
            {
                var gameState = new GameState();
                var eventSystem = new EventSystem();
                var timeSystem = new TimeSimulationSystem(eventSystem);
                var mapSystem = new WorldMapSystem();
                var explorationSystem = new ExplorationSystem(timeSystem, mapSystem);
                var furnitureSystem = new BaseFurnitureSystem(timeSystem);
                return new BaseScreen(
                    gameState,
                    timeSystem,
                    eventSystem,
                    explorationSystem,
                    mapSystem,
                    new CraftingSystem(),
                    new InventorySystem(timeSystem),
                    furnitureSystem,
                    () => SetScreen(CreateMainMenu()),
                    leaderboardStore,
                    audioManager);
            }

            currentScreen = CreateMainMenu();

            try
            {
                while (!exitRequested && !Raylib.WindowShouldClose())
                {
                    currentScreen.Update();
                    audioManager.Update();

                    Raylib.BeginDrawing();
                    Raylib.ClearBackground(new Color(18, 20, 28, 255));
                    currentScreen.Draw();
                    Raylib.EndDrawing();
                }
            }
            finally
            {
                audioManager.Unload();
                Raylib.CloseAudioDevice();
                ScenarioBackgrounds.Unload();
                GameAtlas.Unload();
                Raylib.CloseWindow();
            }
        }
    }
}