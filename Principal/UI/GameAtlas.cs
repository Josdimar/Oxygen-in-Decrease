using System;
using System.IO;
using System.Numerics;
using OxygenInDecrease.Models;
using Raylib_cs;

namespace OxygenInDecrease.UI
{
    /// <summary>Carga el atlas local de sprites y dibuja iconos de objetos, enemigos, muebles y eventos.</summary>
    public static class GameAtlas
    {
        /// <summary>Ancho y alto, en píxeles, de cada celda del atlas.</summary>
        private const int TileSize = 16;
        /// <summary>Cantidad de celdas que contiene cada fila del atlas.</summary>
        private const int Columns = 8;
        /// <summary>Textura de GPU con todos los iconos del juego.</summary>
        private static Texture2D _texture;
        /// <summary>Indica si la textura debe liberarse al cerrar el juego.</summary>
        private static bool _isLoaded;

        /// <summary>Carga Assets/game_atlas.png desde la carpeta de salida de la aplicación.</summary>
        public static void Load()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Assets", "game_atlas.png");
            if (!File.Exists(path))
                throw new FileNotFoundException("No se encontró el atlas gráfico del juego.", path);

            _texture = Raylib.LoadTexture(path);
            _isLoaded = true;
        }

        /// <summary>Libera la textura del atlas si estaba cargada.</summary>
        public static void Unload()
        {
            if (!_isLoaded) return;
            Raylib.UnloadTexture(_texture);
            _isLoaded = false;
        }

        /// <summary>Dibuja el icono asociado a un tipo de objeto.</summary>
        public static void DrawItem(ResourceItem item, int x, int y, int size) =>
            DrawTile((int)item, x, y, size);

        /// <summary>Dibuja el sprite propio de cada arquetipo enemigo.</summary>
        public static void DrawEnemy(string enemyId, int x, int y, int size)
        {
            int tile = enemyId switch
            {
                "crawler" => 28,
                "infected" => 29,
                "drone" => 30,
                "spitter" => 31,
                "bruiser" => 32,
                "stalker" => 33,
                "sentinel" => 34,
                "broodmother" => 35,
                _ => 28
            };
            DrawTile(tile, x, y, size);
        }

        /// <summary>Dibuja el icono asociado a un tipo de mueble.</summary>
        public static void DrawFurniture(BaseFurniture furniture, int x, int y, int size) =>
            DrawTile(36 + (int)furniture, x, y, size);

        /// <summary>Dibuja un icono de evento y limita su índice al rango del atlas.</summary>
        public static void DrawEventIcon(int eventIcon, int x, int y, int size) =>
            DrawTile(42 + Math.Clamp(eventIcon, 0, 7), x, y, size);

        /// <summary>Dibuja una celda del atlas dentro del cuadrado solicitado en pantalla.</summary>
        private static void DrawTile(int tile, int x, int y, int size)
        {
            if (!_isLoaded || size <= 0) return;
            int column = tile % Columns;
            int row = tile / Columns;
            var source = new Rectangle(column * TileSize, row * TileSize, TileSize, TileSize);
            var destination = new Rectangle(x, y, size, size);
            Raylib.DrawTexturePro(_texture, source, destination, Vector2.Zero, 0f, Color.White);
        }
    }
}
