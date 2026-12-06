using System;
using Raylib_cs;

namespace OxygenInDecrease.UI
{
    /// <summary>Muestra el menú inicial para empezar una partida, cambiar la pantalla o salir.</summary>
    public class MainMenuScreen : IGameScreen
    {
        /// <summary>Cambia la pantalla activa de la aplicación.</summary>
        private readonly Action<IGameScreen> _setScreen;
        /// <summary>Crea una partida nueva.</summary>
        private readonly Func<IGameScreen> _createGameScreen;
        /// <summary>Solicita cerrar la aplicación.</summary>
        private readonly Action _exitApplication;

        /// <summary>Crea el menú con las acciones proporcionadas por el bucle principal.</summary>
        public MainMenuScreen(
            Action<IGameScreen> setScreen,
            Func<IGameScreen> createGameScreen,
            Action exitApplication)
        {
            _setScreen = setScreen;
            _createGameScreen = createGameScreen;
            _exitApplication = exitApplication;
        }

        /// <summary>Procesa el menú; las acciones de sus botones se detectan al dibujarlos.</summary>
        public void Update()
        {
        }

        /// <summary>Dibuja el título y los botones para comenzar, configurar o salir.</summary>
        public void Draw()
        {
            int width = Raylib.GetScreenWidth();
            int height = Raylib.GetScreenHeight();
            DrawCenteredText("ESTACIÓN SEPULTADA", height / 2 - UIHelper.FontSize(150), 38, Color.SkyBlue);
            DrawCenteredText("Supervivencia en un entorno hostil", height / 2 - UIHelper.FontSize(100), 18, Color.LightGray);

            int buttonWidth = Math.Min(UIHelper.FontSize(300), width - UIHelper.FontSize(40));
            int buttonHeight = UIHelper.FontSize(46);
            int buttonX = (width - buttonWidth) / 2;
            int buttonY = height / 2 - UIHelper.FontSize(35);
            int buttonGap = UIHelper.FontSize(16);
            if (UIHelper.DrawButton(new Rectangle(buttonX, buttonY, buttonWidth, buttonHeight), "Comenzar partida", Color.DarkGreen))
                _setScreen(_createGameScreen());
            if (UIHelper.DrawButton(new Rectangle(buttonX, buttonY + buttonHeight + buttonGap, buttonWidth, buttonHeight), "Resolución y pantalla", Color.DarkBlue))
                _setScreen(new SettingsScreen(() => _setScreen(this)));
            if (UIHelper.DrawButton(new Rectangle(buttonX, buttonY + (buttonHeight + buttonGap) * 2, buttonWidth, buttonHeight), "Salir", Color.Maroon))
                _exitApplication();

            DrawCenteredText(
                Raylib.IsWindowFullscreen() ? "Modo actual: pantalla completa" : $"Ventana: {width} x {height}",
                height - UIHelper.FontSize(50), 15, Color.Gray);
        }

        /// <summary>Dibuja texto centrado con la escala actual de la interfaz.</summary>
        private static void DrawCenteredText(string text, int y, int fontSize, Color color)
        {
            int x = (Raylib.GetScreenWidth() - UIHelper.MeasureText(text, fontSize)) / 2;
            UIHelper.DrawText(text, x, y, fontSize, color);
        }
    }
}
