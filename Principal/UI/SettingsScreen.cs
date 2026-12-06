using System;
using Raylib_cs;

namespace OxygenInDecrease.UI
{
    /// <summary>Ofrece resoluciones de ventana predefinidas y el modo de pantalla completa.</summary>
    public class SettingsScreen : IGameScreen
    {
        /// <summary>Acción para volver a la pantalla que abrió la configuración.</summary>
        private readonly Action _goBack;
        /// <summary>Resoluciones de ventana disponibles; pantalla completa utiliza el modo nativo del monitor.</summary>
        private static readonly (int Width, int Height)[] WindowResolutions =
        {
            (960, 600),
            (1280, 720),
            (1600, 900)
        };

        /// <summary>Crea la configuración con una acción para cerrar esta pantalla.</summary>
        public SettingsScreen(Action goBack)
        {
            _goBack = goBack;
        }

        /// <summary>Procesa la configuración; las acciones se activan al dibujar los botones.</summary>
        public void Update()
        {
        }

        /// <summary>Dibuja las resoluciones, el cambio a pantalla completa y el botón para volver.</summary>
        public void Draw()
        {
            int screenWidth = Raylib.GetScreenWidth();
            int screenHeight = Raylib.GetScreenHeight();
            int buttonHeight = UIHelper.FontSize(42);
            int buttonGap = UIHelper.FontSize(12);
            DrawCenteredText("PANTALLA Y RESOLUCIÓN", screenHeight / 2 - UIHelper.FontSize(190), 30, Color.SkyBlue);
            DrawCenteredText("Elige un tamaño de ventana o usa la resolución nativa del monitor.", screenHeight / 2 - UIHelper.FontSize(145), 16, Color.LightGray);

            int buttonWidth = Math.Min(UIHelper.FontSize(360), screenWidth - UIHelper.FontSize(40));
            int x = (screenWidth - buttonWidth) / 2;
            int y = screenHeight / 2 - UIHelper.FontSize(100);
            foreach (var resolution in WindowResolutions)
            {
                string label = $"Ventana {resolution.Width} x {resolution.Height}";
                if (UIHelper.DrawButton(new Rectangle(x, y, buttonWidth, buttonHeight), label, Color.DarkBlue))
                    SetWindowedResolution(resolution.Width, resolution.Height);
                y += buttonHeight + buttonGap;
            }

            string fullscreenLabel = Raylib.IsWindowFullscreen()
                ? "Volver a ventana (960 x 600)"
                : "Activar pantalla completa";
            if (UIHelper.DrawButton(new Rectangle(x, y, buttonWidth, buttonHeight), fullscreenLabel, Color.DarkGreen))
            {
                if (Raylib.IsWindowFullscreen())
                    SetWindowedResolution(960, 600);
                else
                    Raylib.ToggleFullscreen();
            }

            if (UIHelper.DrawButton(new Rectangle(x, y + buttonHeight + buttonGap, buttonWidth, buttonHeight), "Volver", Color.DarkGray))
                _goBack();

            DrawCenteredText(
                Raylib.IsWindowFullscreen()
                    ? $"Pantalla completa: {Raylib.GetScreenWidth()} x {Raylib.GetScreenHeight()}"
                    : $"Resolución actual: {Raylib.GetScreenWidth()} x {Raylib.GetScreenHeight()}",
                screenHeight - UIHelper.FontSize(48), 15, Color.Gray);
        }

        /// <summary>Sale de pantalla completa si es necesario y aplica un tamaño de ventana.</summary>
        private static void SetWindowedResolution(int width, int height)
        {
            if (Raylib.IsWindowFullscreen())
                Raylib.ToggleFullscreen();
            Raylib.SetWindowSize(width, height);
        }

        /// <summary>Dibuja texto centrado en la ventana actual.</summary>
        private static void DrawCenteredText(string text, int y, int fontSize, Color color)
        {
            int x = (Raylib.GetScreenWidth() - UIHelper.MeasureText(text, fontSize)) / 2;
            UIHelper.DrawText(text, x, y, fontSize, color);
        }
    }
}
