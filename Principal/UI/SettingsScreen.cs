using System;
using System.Numerics;
using Raylib_cs;
using OxygenInDecrease.Systems;

namespace OxygenInDecrease.UI
{
    /// <summary>Ofrece resoluciones de ventana predefinidas y el modo de pantalla completa.</summary>
    public class SettingsScreen : IGameScreen
    {
        /// <summary>Acción para volver a la pantalla que abrió la configuración.</summary>
        private readonly Action _goBack;
        /// <summary>Aplica los niveles generales, musicales y de efectos.</summary>
        private readonly AudioManager _audioManager;
        /// <summary>Indica si se muestran los controles de volumen.</summary>
        private bool _showSoundOptions;
        /// <summary>Resoluciones de ventana disponibles; pantalla completa utiliza el modo nativo del monitor.</summary>
        private static readonly (int Width, int Height)[] WindowResolutions =
        {
            (960, 600),
            (1280, 720),
            (1600, 900)
        };

        /// <summary>Crea la configuración con acciones para volver y modificar el audio.</summary>
        public SettingsScreen(Action goBack, AudioManager audioManager)
        {
            _goBack = goBack;
            _audioManager = audioManager;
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
            if (_showSoundOptions)
            {
                DrawSoundOptions(screenWidth, screenHeight);
                return;
            }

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
            y += buttonHeight + buttonGap;

            if (UIHelper.DrawButton(
                    new Rectangle(x, y, buttonWidth, buttonHeight),
                    "Opciones de sonido",
                    Color.DarkPurple,
                    "Ajusta por separado el volumen maestro, la música y los efectos."))
                _showSoundOptions = true;
            y += buttonHeight + buttonGap;

            if (UIHelper.DrawButton(new Rectangle(x, y, buttonWidth, buttonHeight), "Volver", Color.DarkGray))
                _goBack();

            DrawCenteredText(
                Raylib.IsWindowFullscreen()
                    ? $"Pantalla completa: {Raylib.GetScreenWidth()} x {Raylib.GetScreenHeight()}"
                    : $"Resolución actual: {Raylib.GetScreenWidth()} x {Raylib.GetScreenHeight()}",
                screenHeight - UIHelper.FontSize(48), 15, Color.Gray);
        }

        /// <summary>Dibuja controles arrastrables para los tres niveles de volumen.</summary>
        private void DrawSoundOptions(int screenWidth, int screenHeight)
        {
            DrawCenteredText("OPCIONES DE SONIDO", screenHeight / 2 - UIHelper.FontSize(175), 30, Color.SkyBlue);
            DrawCenteredText(
                "Ajusta cada mezcla; el volumen maestro afecta a todo el audio.",
                screenHeight / 2 - UIHelper.FontSize(132),
                14,
                Color.LightGray);

            int sliderWidth = Math.Min(UIHelper.FontSize(480), screenWidth - UIHelper.FontSize(64));
            int sliderX = (screenWidth - sliderWidth) / 2;
            int firstY = screenHeight / 2 - UIHelper.FontSize(88);
            int sliderGap = UIHelper.FontSize(78);
            DrawVolumeSlider(
                "Volumen maestro",
                _audioManager.MasterVolume,
                sliderX,
                firstY,
                sliderWidth,
                value => _audioManager.SetVolumes(value, _audioManager.MusicVolume, _audioManager.SfxVolume));
            DrawVolumeSlider(
                "Música",
                _audioManager.MusicVolume,
                sliderX,
                firstY + sliderGap,
                sliderWidth,
                value => _audioManager.SetVolumes(_audioManager.MasterVolume, value, _audioManager.SfxVolume));
            DrawVolumeSlider(
                "Efectos de sonido",
                _audioManager.SfxVolume,
                sliderX,
                firstY + sliderGap * 2,
                sliderWidth,
                value => _audioManager.SetVolumes(_audioManager.MasterVolume, _audioManager.MusicVolume, value));

            int buttonWidth = Math.Min(UIHelper.FontSize(300), screenWidth - UIHelper.FontSize(40));
            int buttonHeight = UIHelper.FontSize(42);
            int buttonX = (screenWidth - buttonWidth) / 2;
            int buttonY = screenHeight / 2 + UIHelper.FontSize(153);
            if (UIHelper.DrawButton(new Rectangle(buttonX, buttonY, buttonWidth, buttonHeight), "Volver a configuración", Color.DarkGray))
                _showSoundOptions = false;
        }

        /// <summary>Dibuja una barra que actualiza su nivel mientras se arrastra el cursor.</summary>
        private static void DrawVolumeSlider(
            string label,
            float value,
            int x,
            int y,
            int width,
            Action<float> setValue)
        {
            UIHelper.DrawText($"{label}: {Math.Round(value * 100)}%", x, y, 16, Color.RayWhite);
            int barY = y + UIHelper.FontSize(28);
            int barHeight = UIHelper.FontSize(14);
            var bar = new Rectangle(x, barY, width, barHeight);
            Vector2 mouse = Raylib.GetMousePosition();
            if (Raylib.IsMouseButtonDown(MouseButton.Left) && Raylib.CheckCollisionPointRec(mouse, bar))
            {
                value = Math.Clamp((mouse.X - x) / width, 0f, 1f);
                setValue(value);
            }

            Raylib.DrawRectangleRec(bar, Color.DarkGray);
            Raylib.DrawRectangle(x, barY, (int)(width * value), barHeight, new Color(58, 137, 160, 255));
            Raylib.DrawRectangleLines((int)bar.X, (int)bar.Y, (int)bar.Width, (int)bar.Height, Color.LightGray);
            Raylib.DrawCircle((int)(x + width * value), barY + barHeight / 2, UIHelper.FontSize(9), Color.RayWhite);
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
