// UI/UIHelper.cs
using System.Numerics;
using System.Collections.Generic;
using Raylib_cs;
using OxygenInDecrease.Systems;

namespace OxygenInDecrease.UI
{
    /// <summary>Utilidades comunes para dibujar, escalar, ajustar texto y mostrar ayudas emergentes.</summary>
    public static class UIHelper
    {
        /// <summary>Ayuda emergente de mayor prioridad solicitada durante el fotograma actual.</summary>
        private static string? _pendingTooltip;
        /// <summary>Posición del cursor usada para colocar la ayuda emergente.</summary>
        private static Vector2 _pendingTooltipPosition;
        /// <summary>Impide que un elemento de baja prioridad reemplace una ayuda más relevante.</summary>
        private static int _pendingTooltipPriority;
        /// <summary>Reproduce el efecto de confirmación común a todos los botones.</summary>
        private static AudioManager? _audioManager;

        /// <summary>Escala de fuente y diseño según la altura de ventana, limitada para conservar legibilidad.</summary>
        public static float Scale => Math.Clamp(Raylib.GetScreenHeight() / 600f, 0.8f, 2.2f);

        /// <summary>Escala un tamaño de fuente de diseño y aplica un mínimo legible.</summary>
        public static int FontSize(int baseSize) => Math.Max(10, (int)MathF.Round(baseSize * Scale));

        /// <summary>Dibuja texto con un tamaño de diseño adaptado a la pantalla actual.</summary>
        public static void DrawText(string text, int x, int y, int baseSize, Color color) =>
            Raylib.DrawText(text, x, y, FontSize(baseSize), color);

        /// <summary>Mide el texto con el mismo tamaño escalado que <see cref="DrawText"/>.</summary>
        public static int MeasureText(string text, int baseSize) =>
            Raylib.MeasureText(text, FontSize(baseSize));

        /// <summary>Conecta el reproductor común de efectos de interfaz.</summary>
        public static void SetAudioManager(AudioManager audioManager) =>
            _audioManager = audioManager;

        /// <summary>Dibuja un botón pulsable sin ayuda emergente.</summary>
        public static bool DrawButton(Rectangle rect, string text, Color baseColor)
            => DrawButton(rect, text, baseColor, null);

        /// <summary>Dibuja un botón recortado, muestra su ayuda al pasar el cursor e informa si se pulsa.</summary>
        public static bool DrawButton(Rectangle rect, string text, Color baseColor, string? tooltip)
        {
            Vector2 mouse = Raylib.GetMousePosition();
            bool isHovered = Raylib.CheckCollisionPointRec(mouse, rect);
            Color drawColor = isHovered ? Raylib.ColorBrightness(baseColor, 0.25f) : baseColor;

            Raylib.DrawRectangleRec(rect, drawColor);
            Raylib.DrawRectangleLines((int)rect.X, (int)rect.Y, (int)rect.Width, (int)rect.Height, Color.LightGray);
            int fontSize = Math.Min(
                FontSize(18),
                Math.Min(
                    (int)rect.Height - FontSize(6),
                    (int)rect.Width - FontSize(16)));
            fontSize = Math.Max(10, fontSize);
            int textY = (int)rect.Y + ((int)rect.Height - fontSize) / 2;
            int textX = (int)rect.X + ((int)rect.Width - Raylib.MeasureText(text, fontSize)) / 2;
            Raylib.BeginScissorMode(
                (int)rect.X + 2,
                (int)rect.Y + 2,
                Math.Max(0, (int)rect.Width - 4),
                Math.Max(0, (int)rect.Height - 4));
            Raylib.DrawText(text, textX, textY, fontSize, Color.RayWhite);
            Raylib.EndScissorMode();

            if (isHovered && !string.IsNullOrWhiteSpace(tooltip))
                RegisterTooltip(tooltip, mouse, 1);

            bool isClicked = isHovered && Raylib.IsMouseButtonPressed(MouseButton.Left);
            if (isClicked)
                _audioManager?.PlayEffect(AudioEffect.UiClick);
            return isClicked;
        }

        /// <summary>Dibuja una barra porcentual y muestra su explicación al pasar el cursor.</summary>
        public static void DrawStatBar(
            int x,
            int y,
            int width,
            string label,
            float value,
            Color barColor,
            string description)
        {
            DrawText($"{label}: {value:0}%", x, y - FontSize(20), 16, Color.RayWhite);
            int barHeight = FontSize(18);
            Raylib.DrawRectangle(x, y, width, barHeight, Color.DarkGray);
            Raylib.DrawRectangle(x, y, (int)(width * (value / 100f)), barHeight, barColor);
            Raylib.DrawRectangleLines(x, y, width, barHeight, Color.Gray);

            var hoverArea = new Rectangle(x - FontSize(4), y - FontSize(23), width + FontSize(8), FontSize(45));
            if (!Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), hoverArea)) return;

            RegisterTooltip(description, Raylib.GetMousePosition(), 2);
        }

        /// <summary>Limpia las ayudas pendientes del fotograma anterior.</summary>
        public static void BeginFrame()
        {
            _pendingTooltip = null;
            _pendingTooltipPriority = 0;
        }

        /// <summary>Dibuja y limpia la ayuda de mayor prioridad solicitada este fotograma.</summary>
        public static void DrawPendingTooltip()
        {
            if (_pendingTooltip == null) return;

            int tooltipWidth = FontSize(290);
            int lineHeight = FontSize(19);
            var lines = WrapText(_pendingTooltip, tooltipWidth - FontSize(20), 14);
            int tooltipHeight = lines.Count * lineHeight + 16;
            int tooltipX = (int)_pendingTooltipPosition.X + FontSize(14);
            int tooltipY = (int)_pendingTooltipPosition.Y + FontSize(14);
            if (tooltipX + tooltipWidth > Raylib.GetScreenWidth())
                tooltipX = (int)_pendingTooltipPosition.X - tooltipWidth - FontSize(14);
            if (tooltipY + tooltipHeight > Raylib.GetScreenHeight())
                tooltipY = Raylib.GetScreenHeight() - tooltipHeight - 8;

            Raylib.DrawRectangle(tooltipX, tooltipY, tooltipWidth, tooltipHeight, new Color(12, 16, 24, 245));
            Raylib.DrawRectangleLines(tooltipX, tooltipY, tooltipWidth, tooltipHeight, Color.SkyBlue);
            for (int i = 0; i < lines.Count; i++)
                DrawText(lines[i], tooltipX + FontSize(10), tooltipY + FontSize(8) + i * lineHeight, 14, Color.RayWhite);

            _pendingTooltip = null;
            _pendingTooltipPriority = 0;
        }

        /// <summary>Guarda la ayuda de mayor prioridad y la posición del cursor.</summary>
        private static void RegisterTooltip(string text, Vector2 position, int priority)
        {
            if (priority < _pendingTooltipPriority) return;
            _pendingTooltip = text;
            _pendingTooltipPosition = position;
            _pendingTooltipPriority = priority;
        }

        /// <summary>Registra una ayuda para cualquier región interactiva bajo el cursor.</summary>
        public static void RegisterHoverTooltip(string text, Vector2 position, int priority) =>
            RegisterTooltip(text, position, priority);

        /// <summary>Divide el texto en líneas que caben dentro del ancho máximo escalado.</summary>
        public static List<string> WrapText(string text, int maxWidth, int baseFontSize)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in text.Split(' '))
            {
                string candidate = line.Length == 0 ? word : $"{line} {word}";
                if (line.Length > 0 && MeasureText(candidate, baseFontSize) > maxWidth)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = candidate;
                }
            }

            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        /// <summary>Ajusta el texto, lo recorta al panel y devuelve la siguiente posición vertical.</summary>
        public static int DrawWrappedText(
            string text,
            int x,
            int y,
            int maxWidth,
            int maxHeight,
            int baseFontSize,
            Color color,
            int maxLines = int.MaxValue)
        {
            if (maxWidth <= 0 || maxHeight <= 0) return y;

            var lines = WrapText(text, maxWidth, baseFontSize);
            int lineHeight = FontSize(baseFontSize + 3);
            int renderedLines = Math.Min(
                Math.Min(lines.Count, maxLines),
                Math.Max(0, maxHeight / Math.Max(1, lineHeight)));
            Raylib.BeginScissorMode(x, y, maxWidth, maxHeight);
            for (int i = 0; i < renderedLines; i++)
                DrawText(lines[i], x, y + i * lineHeight, baseFontSize, color);
            Raylib.EndScissorMode();
            return y + renderedLines * lineHeight;
        }
    }
}