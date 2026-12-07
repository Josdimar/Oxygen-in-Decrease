using System;
using System.IO;
using System.Numerics;
using Raylib_cs;

namespace OxygenInDecrease.UI
{
    /// <summary>Escenarios con ilustraciones ambientales propias.</summary>
    public enum ScenarioBackground
    {
        Base,
        LevelSelection,
        Exploration,
        Combat,
        SecretRoom,
        LootCacheA,
        LootCacheB
    }

    /// <summary>Carga, muestra y libera las ilustraciones de fondo de las vistas de juego.</summary>
    public static class ScenarioBackgrounds
    {
        private static readonly string[] AssetNames =
        {
            "scenario_base.png",
            "scenario_map.png",
            "scenario_exploration.png",
            "scenario_combat.png",
            "scenario_secret.png",
            "scenario_loot_a.png",
            "scenario_loot_b.png"
        };

        private static readonly Texture2D[] Textures = new Texture2D[AssetNames.Length];
        private static bool _isLoaded;

        /// <summary>Carga todas las ilustraciones locales de la carpeta Assets.</summary>
        public static void Load()
        {
            if (_isLoaded)
                return;

            var paths = new string[AssetNames.Length];
            for (int i = 0; i < AssetNames.Length; i++)
            {
                paths[i] = Path.Combine(AppContext.BaseDirectory, "Assets", AssetNames[i]);
                if (!File.Exists(paths[i]))
                    throw new FileNotFoundException("No se encontró un fondo de escenario.", paths[i]);
            }

            for (int i = 0; i < paths.Length; i++)
            {
                Textures[i] = Raylib.LoadTexture(paths[i]);
                if (Textures[i].Id != 0)
                    continue;

                for (int loaded = 0; loaded < i; loaded++)
                    Raylib.UnloadTexture(Textures[loaded]);
                Array.Clear(Textures);
                throw new InvalidDataException($"No se pudo cargar el fondo de escenario: {paths[i]}");
            }

            _isLoaded = true;
        }

        /// <summary>Dibuja el fondo recortado para llenar la ventana y lo oscurece bajo la interfaz.</summary>
        public static void Draw(ScenarioBackground background)
        {
            if (!_isLoaded)
                throw new InvalidOperationException("Los fondos de escenario no se han cargado.");

            Texture2D texture = Textures[(int)background];
            int width = Raylib.GetScreenWidth();
            int height = Raylib.GetScreenHeight();
            float scale = Math.Max(width / (float)texture.Width, height / (float)texture.Height);
            float drawWidth = texture.Width * scale;
            float drawHeight = texture.Height * scale;
            var source = new Rectangle(0, 0, texture.Width, texture.Height);
            var destination = new Rectangle(
                (width - drawWidth) / 2f,
                (height - drawHeight) / 2f,
                drawWidth,
                drawHeight);

            Raylib.DrawTexturePro(texture, source, destination, Vector2.Zero, 0f, Color.White);
            Raylib.DrawRectangle(0, 0, width, height, new Color(3, 8, 15, 75));
            Raylib.DrawRectangleGradientV(
                0,
                0,
                width,
                height / 5,
                new Color(3, 8, 15, 150),
                new Color(3, 8, 15, 0));
        }

        /// <summary>Libera las texturas de fondo antes de cerrar la ventana.</summary>
        public static void Unload()
        {
            if (!_isLoaded)
                return;

            foreach (Texture2D texture in Textures)
                Raylib.UnloadTexture(texture);
            Array.Clear(Textures);
            _isLoaded = false;
        }
    }
}
