using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OxygenInDecrease.Models;

namespace OxygenInDecrease.Systems
{
    /// <summary>Persiste y ordena los resultados de partidas en el perfil local del usuario.</summary>
    public sealed class LeaderboardStore
    {
        /// <summary>Longitud máxima admitida para el nombre mostrado en la tabla.</summary>
        public const int MaximumPlayerNameLength = 18;
        private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };
        private readonly string _filePath;
        private List<LeaderboardEntry> _entries;

        /// <summary>Carga los resultados existentes o inicia una clasificación vacía.</summary>
        public LeaderboardStore()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData))
                throw new InvalidOperationException("No se pudo determinar la carpeta local del usuario.");

            string dataDirectory = Path.Combine(
                localAppData,
                "Oxygen in Decrease");
            _filePath = Path.Combine(dataDirectory, "leaderboard.json");

            if (!File.Exists(_filePath))
            {
                _entries = new List<LeaderboardEntry>();
                return;
            }

            _entries = JsonSerializer.Deserialize<List<LeaderboardEntry>>(File.ReadAllText(_filePath))
                ?? throw new InvalidDataException("El archivo de puntuaciones está vacío o no es válido.");
            if (_entries.Any(entry =>
                    entry == null ||
                    string.IsNullOrWhiteSpace(entry.PlayerName) ||
                    entry.PlayerName.Length > MaximumPlayerNameLength ||
                    entry.Score < 0 ||
                    entry.SurvivedHours < 0))
                throw new InvalidDataException("El archivo de puntuaciones contiene resultados no válidos.");
        }

        /// <summary>Devuelve los mejores resultados, primero por puntuación y después por supervivencia.</summary>
        public IReadOnlyList<LeaderboardEntry> GetTopEntries(int count)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            return _entries
                .OrderByDescending(entry => entry.Score)
                .ThenByDescending(entry => entry.SurvivedHours)
                .Take(count)
                .ToArray();
        }

        /// <summary>Agrega el resultado y lo guarda antes de actualizar la lista en memoria.</summary>
        public void Add(string playerName, long score, int survivedHours)
        {
            string normalizedName = playerName.Trim();
            if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > MaximumPlayerNameLength)
                throw new ArgumentException($"El nombre debe tener entre 1 y {MaximumPlayerNameLength} caracteres.", nameof(playerName));
            if (score < 0)
                throw new ArgumentOutOfRangeException(nameof(score));
            if (survivedHours < 0)
                throw new ArgumentOutOfRangeException(nameof(survivedHours));

            var updatedEntries = new List<LeaderboardEntry>(_entries)
            {
                new LeaderboardEntry
                {
                    PlayerName = normalizedName,
                    Score = score,
                    SurvivedHours = survivedHours
                }
            };

            string dataDirectory = Path.GetDirectoryName(_filePath)
                ?? throw new InvalidOperationException("No se pudo determinar la carpeta de puntuaciones.");
            Directory.CreateDirectory(dataDirectory);
            string temporaryPath = _filePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(updatedEntries, SerializerOptions));
            File.Move(temporaryPath, _filePath, true);
            _entries = updatedEntries;
        }
    }
}
