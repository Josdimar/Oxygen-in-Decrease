using System;
using System.Numerics;
using Raylib_cs;
using OxygenInDecrease.Systems;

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
        /// <summary>Proporciona las puntuaciones locales ordenadas.</summary>
        private readonly LeaderboardStore _leaderboardStore;
        /// <summary>Reproduce música ambiental y efectos de interfaz.</summary>
        private readonly AudioManager _audioManager;
        /// <summary>Indica si se muestra la tabla de resultados en lugar del menú principal.</summary>
        private bool _showLeaderboard;

        /// <summary>Crea el menú con las acciones proporcionadas por el bucle principal.</summary>
        public MainMenuScreen(
            Action<IGameScreen> setScreen,
            Func<IGameScreen> createGameScreen,
            Action exitApplication,
            LeaderboardStore leaderboardStore,
            AudioManager audioManager)
        {
            _setScreen = setScreen;
            _createGameScreen = createGameScreen;
            _exitApplication = exitApplication;
            _leaderboardStore = leaderboardStore;
            _audioManager = audioManager;
        }

        /// <summary>Procesa el menú; las acciones de sus botones se detectan al dibujarlos.</summary>
        public void Update()
        {
            _audioManager.SetEventAlarm(false);
            _audioManager.SetMusicScene(MusicScene.Base);
        }

        /// <summary>Dibuja el fondo de la estación, el panel de inicio y sus opciones.</summary>
        public void Draw()
        {
            int width = Raylib.GetScreenWidth();
            int height = Raylib.GetScreenHeight();
            DrawStationBackground(width, height);

            if (_showLeaderboard)
            {
                DrawLeaderboard(width, height);
                return;
            }

            int panelWidth = Math.Min(UIHelper.FontSize(560), width - UIHelper.FontSize(32));
            int panelHeight = Math.Min(UIHelper.FontSize(500), height - UIHelper.FontSize(40));
            int panelX = (width - panelWidth) / 2;
            int panelY = (height - panelHeight) / 2;
            var panel = new Rectangle(panelX, panelY, panelWidth, panelHeight);
            Raylib.DrawRectangleRec(panel, new Color(7, 13, 23, 228));
            Raylib.DrawRectangleLinesEx(panel, 2f, new Color(83, 133, 153, 255));
            Raylib.DrawRectangle(
                panelX + UIHelper.FontSize(12),
                panelY + UIHelper.FontSize(12),
                panelWidth - UIHelper.FontSize(24),
                ScaleLength(2),
                new Color(58, 137, 160, 255));

            DrawCenteredText("Oxygen in Decrease", panelY + UIHelper.FontSize(48), 38, Color.SkyBlue);
            DrawCenteredText("Supervivencia en un espacio hostil", panelY + UIHelper.FontSize(96), 16, Color.LightGray);
            DrawCenteredText(
                "SECTOR HABITABLE  |  CASCO COMPROMETIDO",
                panelY + UIHelper.FontSize(137),
                10,
                new Color(239, 177, 91, 255));

            int buttonWidth = Math.Min(UIHelper.FontSize(320), panelWidth - UIHelper.FontSize(64));
            int buttonHeight = UIHelper.FontSize(46);
            int buttonX = (width - buttonWidth) / 2;
            int buttonY = panelY + UIHelper.FontSize(184);
            int buttonGap = UIHelper.FontSize(12);
            if (UIHelper.DrawButton(new Rectangle(buttonX, buttonY, buttonWidth, buttonHeight), "Comenzar partida", Color.DarkGreen))
                _setScreen(_createGameScreen());
            if (UIHelper.DrawButton(
                    new Rectangle(buttonX, buttonY + buttonHeight + buttonGap, buttonWidth, buttonHeight),
                    "Clasificación",
                    Color.DarkPurple,
                    "Consulta los mejores puntajes y tiempos de supervivencia guardados en este equipo."))
                _showLeaderboard = true;
            if (UIHelper.DrawButton(new Rectangle(buttonX, buttonY + (buttonHeight + buttonGap) * 2, buttonWidth, buttonHeight), "Resolución y pantalla", Color.DarkBlue))
                _setScreen(new SettingsScreen(() => _setScreen(this), _audioManager));
            if (UIHelper.DrawButton(new Rectangle(buttonX, buttonY + (buttonHeight + buttonGap) * 3, buttonWidth, buttonHeight), "Salir", Color.Maroon))
                _exitApplication();

            DrawCenteredText(
                Raylib.IsWindowFullscreen() ? "Modo actual: pantalla completa" : $"Ventana: {width} x {height}",
                panelY + panelHeight - UIHelper.FontSize(34),
                11,
                new Color(164, 183, 190, 255));
        }

        /// <summary>Dibuja los diez mejores resultados y permite volver al menú principal.</summary>
        private void DrawLeaderboard(int width, int height)
        {
            int panelWidth = Math.Min(UIHelper.FontSize(760), width - UIHelper.FontSize(32));
            int panelHeight = Math.Min(UIHelper.FontSize(520), height - UIHelper.FontSize(48));
            int panelX = (width - panelWidth) / 2;
            int panelY = (height - panelHeight) / 2;
            var panel = new Rectangle(panelX, panelY, panelWidth, panelHeight);
            Raylib.DrawRectangleRec(panel, new Color(7, 13, 23, 238));
            Raylib.DrawRectangleLinesEx(panel, 2f, new Color(83, 133, 153, 255));
            DrawCenteredText("CLASIFICACIÓN LOCAL", panelY + UIHelper.FontSize(24), 28, Color.SkyBlue);
            DrawCenteredText("Mejores resultados guardados en este equipo", panelY + UIHelper.FontSize(62), 13, Color.LightGray);

            int left = panelX + UIHelper.FontSize(28);
            int headerY = panelY + UIHelper.FontSize(100);
            int rowHeight = UIHelper.FontSize(29);
            int rankX = left;
            int nameX = left + UIHelper.FontSize(54);
            int scoreX = panelX + (int)(panelWidth * 0.62f);
            int timeX = panelX + (int)(panelWidth * 0.80f);
            UIHelper.DrawText("#", rankX, headerY, 13, Color.Gold);
            UIHelper.DrawText("NOMBRE", nameX, headerY, 13, Color.Gold);
            UIHelper.DrawText("PUNTOS", scoreX, headerY, 13, Color.Gold);
            UIHelper.DrawText("TIEMPO", timeX, headerY, 13, Color.Gold);

            var entries = _leaderboardStore.GetTopEntries(10);
            if (entries.Count == 0)
            {
                DrawCenteredText("Aún no hay resultados. Sobrevive y registra tu primera partida.", headerY + rowHeight * 3, 14, Color.RayWhite);
            }
            else
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    int rowY = headerY + rowHeight * (i + 1);
                    Raylib.DrawLine(left, rowY - UIHelper.FontSize(4), panelX + panelWidth - UIHelper.FontSize(28), rowY - UIHelper.FontSize(4), new Color(83, 104, 119, 150));
                    var entry = entries[i];
                    UIHelper.DrawText((i + 1).ToString(), rankX, rowY, 13, Color.LightGray);
                    UIHelper.DrawText(entry.PlayerName, nameX, rowY, 13, Color.RayWhite);
                    UIHelper.DrawText(entry.Score.ToString(), scoreX, rowY, 13, Color.Gold);
                    UIHelper.DrawText($"{entry.SurvivedHours / 24}d {entry.SurvivedHours % 24:00}h", timeX, rowY, 13, Color.LightGray);
                }
            }

            int buttonWidth = Math.Min(UIHelper.FontSize(250), panelWidth - UIHelper.FontSize(40));
            int buttonHeight = UIHelper.FontSize(42);
            int buttonX = (width - buttonWidth) / 2;
            int buttonY = panelY + panelHeight - buttonHeight - UIHelper.FontSize(20);
            if (UIHelper.DrawButton(new Rectangle(buttonX, buttonY, buttonWidth, buttonHeight), "Volver", Color.DarkBlue))
                _showLeaderboard = false;
        }

        /// <summary>Dibuja un corredor orbital con una escotilla al espacio y daños en el casco.</summary>
        private static void DrawStationBackground(int width, int height)
        {
            Raylib.DrawRectangleGradientV(
                0,
                0,
                width,
                height,
                new Color(12, 24, 38, 255),
                new Color(3, 7, 15, 255));

            for (int i = 0; i < 72; i++)
            {
                int starX = (i * 197 + 43) % width;
                int starY = (i * 83 + 29) % height;
                int starSize = i % 9 == 0 ? 2 : 1;
                var starColor = i % 4 == 0
                    ? new Color(111, 185, 213, 170)
                    : new Color(188, 210, 221, 130);
                Raylib.DrawCircle(starX, starY, starSize, starColor);
            }

            DrawViewport(width, height);
            DrawDamagedWall(width, height);

            int beamHeight = Math.Max(ScaleLength(28), height / 12);
            Raylib.DrawRectangleGradientV(
                0,
                0,
                width,
                beamHeight,
                new Color(34, 48, 57, 245),
                new Color(15, 25, 34, 235));
            Raylib.DrawRectangleGradientV(
                0,
                height - beamHeight,
                width,
                beamHeight,
                new Color(14, 23, 31, 220),
                new Color(4, 8, 15, 250));
            Raylib.DrawLine(0, beamHeight, width, beamHeight, new Color(101, 125, 132, 150));
            Raylib.DrawLine(0, height - beamHeight, width, height - beamHeight, new Color(75, 96, 105, 150));

            int warningY = beamHeight + ScaleLength(12);
            for (int i = 0; i < 7; i++)
            {
                int warningX = width - UIHelper.FontSize(170) + i * UIHelper.FontSize(19);
                Raylib.DrawRectangle(
                    warningX,
                    warningY,
                    ScaleLength(10),
                    ScaleLength(3),
                    i % 2 == 0 ? new Color(227, 95, 55, 190) : new Color(219, 171, 75, 160));
            }
        }

        /// <summary>Dibuja una escotilla reforzada con el planeta y los restos de la estación.</summary>
        private static void DrawViewport(int width, int height)
        {
            int centerX = (int)(width * 0.79f);
            int centerY = (int)(height * 0.43f);
            float radius = Math.Min(width * 0.22f, height * 0.31f);
            Raylib.DrawCircle(centerX, centerY, radius + ScaleLength(20), new Color(10, 17, 26, 245));
            Raylib.DrawCircleLines(centerX, centerY, radius + ScaleLength(20), new Color(115, 137, 143, 255));
            Raylib.DrawCircle(centerX, centerY, radius + ScaleLength(12), new Color(53, 70, 79, 255));
            Raylib.DrawCircle(centerX, centerY, radius + ScaleLength(6), new Color(121, 142, 143, 255));
            Raylib.DrawCircle(centerX, centerY, radius, new Color(13, 35, 57, 255));

            for (int i = 0; i < 34; i++)
            {
                float offsetX = ((i * 73) % 181 - 90) / 100f * radius;
                float offsetY = ((i * 47 + 31) % 181 - 90) / 100f * radius;
                if (offsetX * offsetX + offsetY * offsetY > radius * radius * 0.78f)
                    continue;

                int starSize = i % 8 == 0 ? 2 : 1;
                Raylib.DrawCircle(
                    (int)(centerX + offsetX),
                    (int)(centerY + offsetY),
                    starSize,
                    i % 3 == 0 ? new Color(132, 213, 236, 220) : new Color(221, 231, 228, 185));
            }

            int planetX = centerX + (int)(radius * 0.19f);
            int planetY = centerY + (int)(radius * 0.1f);
            float planetRadius = radius * 0.37f;
            Raylib.DrawCircle((int)(planetX - planetRadius * 0.16f), planetY, planetRadius, new Color(43, 107, 133, 255));
            Raylib.DrawCircle(planetX, planetY, planetRadius * 0.9f, new Color(86, 165, 177, 255));
            Raylib.DrawCircle(
                (int)(planetX + planetRadius * 0.5f),
                (int)(planetY - planetRadius * 0.2f),
                planetRadius * 0.75f,
                new Color(20, 54, 80, 255));
            Raylib.DrawLine(
                centerX - (int)(radius * 0.15f),
                centerY + (int)(radius * 0.52f),
                centerX + (int)(radius * 0.62f),
                centerY + (int)(radius * 0.52f),
                new Color(96, 177, 183, 150));

            var wreckColor = new Color(41, 52, 59, 255);
            Raylib.DrawTriangle(
                new Vector2(centerX - radius * 0.72f, centerY - radius * 0.38f),
                new Vector2(centerX - radius * 0.29f, centerY - radius * 0.48f),
                new Vector2(centerX - radius * 0.44f, centerY - radius * 0.19f),
                wreckColor);
            Raylib.DrawLine(
                (int)(centerX - radius * 0.59f),
                (int)(centerY - radius * 0.35f),
                (int)(centerX - radius * 0.26f),
                (int)(centerY - radius * 0.23f),
                new Color(224, 120, 67, 220));
            Raylib.DrawCircleLines(centerX, centerY, radius + ScaleLength(7), new Color(187, 200, 190, 255));
        }

        /// <summary>Dibuja paneles abiertos, cableado expuesto y chispas en el interior.</summary>
        private static void DrawDamagedWall(int width, int height)
        {
            int scale = ScaleLength(1);
            int panelWidth = (int)(width * 0.2f);
            Raylib.DrawRectangleGradientV(
                0,
                height / 5,
                panelWidth,
                height * 3 / 5,
                new Color(37, 49, 56, 225),
                new Color(13, 20, 28, 240));

            for (int i = 0; i < 4; i++)
            {
                int panelY = height / 5 + i * height / 8;
                Raylib.DrawRectangle(
                    ScaleLength(10),
                    panelY,
                    panelWidth - ScaleLength(20),
                    Math.Max(ScaleLength(3), height / 180),
                    new Color(85, 105, 110, 150));
            }

            int damageX = panelWidth - ScaleLength(18);
            int damageY = height / 3;
            Raylib.DrawRectangle(damageX, damageY, ScaleLength(19), height / 5, new Color(5, 9, 15, 250));
            Raylib.DrawRectangleLines(
                damageX,
                damageY,
                ScaleLength(19),
                height / 5,
                new Color(123, 80, 61, 255));
            for (int i = 0; i < 5; i++)
            {
                int cableX = damageX + ScaleLength(4 + i * 2);
                Raylib.DrawLine(
                    cableX,
                    damageY + ScaleLength(2),
                    cableX + (i % 2 == 0 ? ScaleLength(5) : -ScaleLength(4)),
                    damageY + height / 7,
                    i % 2 == 0 ? new Color(205, 103, 63, 255) : new Color(59, 175, 187, 255));
            }

            Raylib.DrawTriangle(
                new Vector2(damageX - ScaleLength(8), damageY),
                new Vector2(damageX + ScaleLength(8), damageY + ScaleLength(5)),
                new Vector2(damageX - ScaleLength(4), damageY + ScaleLength(11)),
                new Color(239, 123, 59, 230));
            Raylib.DrawCircle(
                damageX + ScaleLength(2),
                damageY + ScaleLength(13),
                Math.Max(2, scale),
                new Color(255, 207, 101, 255));
            Raylib.DrawRectangle(
                ScaleLength(12),
                height * 2 / 3,
                ScaleLength(90),
                ScaleLength(12),
                new Color(92, 48, 42, 235));
            for (int i = 0; i < 8; i++)
            {
                int stripeX = ScaleLength(14 + i * 11);
                Raylib.DrawLine(
                    stripeX,
                    height * 2 / 3,
                    stripeX + ScaleLength(8),
                    height * 2 / 3 + ScaleLength(12),
                    new Color(236, 177, 74, 235));
            }
        }

        /// <summary>Escala medidas gráficas sin aplicar el tamaño mínimo destinado a las fuentes.</summary>
        private static int ScaleLength(int designSize) =>
            Math.Max(1, (int)MathF.Round(designSize * UIHelper.Scale));

        /// <summary>Dibuja texto centrado con la escala actual de la interfaz.</summary>
        private static void DrawCenteredText(string text, int y, int fontSize, Color color)
        {
            int x = (Raylib.GetScreenWidth() - UIHelper.MeasureText(text, fontSize)) / 2;
            UIHelper.DrawText(text, x, y, fontSize, color);
        }
    }
}
