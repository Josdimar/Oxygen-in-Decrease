using System;
using System.Collections.Generic;
using System.IO;
using Raylib_cs;

namespace OxygenInDecrease.Systems
{
    /// <summary>Escena musical seleccionada para la ubicación y el tipo de encuentro actuales.</summary>
    public enum MusicScene
    {
        None,
        Base,
        Loot,
        Combat
    }

    /// <summary>Efectos breves que acompañan las acciones importantes de la partida.</summary>
    public enum AudioEffect
    {
        UiClick,
        LootPickup,
        LootFound,
        SecretFound,
        CombatStart,
        WeaponFire,
        MeleeImpact,
        EnemyHit,
        EnemyAttack,
        EnemyDown,
        Explosion,
        EventAlert,
        Craft,
        ItemUse,
        PlayerDeath
    }

    /// <summary>Carga, reproduce y mezcla música y efectos de sonido locales.</summary>
    public sealed class AudioManager
    {
        private const float MusicTransitionDurationSeconds = 0.3f;
        private readonly Dictionary<MusicScene, Music> _music = new();
        private readonly Dictionary<AudioEffect, Sound> _effects = new();
        private Music _eventAlarm;
        private MusicScene _currentScene;
        private MusicScene _fadingScene;
        private float _currentMusicFade;
        private float _fadingMusicFade;
        private float _fadingMusicFadeStart;
        private float _musicTransitionElapsed = MusicTransitionDurationSeconds;
        private bool _isEventAlarmActive;
        private bool _isUnloaded;

        /// <summary>Volumen general aplicado a música y efectos.</summary>
        public float MasterVolume { get; private set; } = 0.8f;
        /// <summary>Volumen de las tres bandas sonoras y la alarma de eventos.</summary>
        public float MusicVolume { get; private set; } = 0.65f;
        /// <summary>Volumen de los efectos de sonido.</summary>
        public float SfxVolume { get; private set; } = 0.75f;

        /// <summary>Inicializa el dispositivo de audio y carga todos los WAV del juego.</summary>
        public AudioManager()
        {
            if (!Raylib.IsAudioDeviceReady())
                Raylib.InitAudioDevice();
            if (!Raylib.IsAudioDeviceReady())
                throw new InvalidOperationException("No se pudo inicializar el dispositivo de audio.");

            _music[MusicScene.Base] = LoadMusic("music_base.wav");
            _music[MusicScene.Loot] = LoadMusic("music_loot.wav");
            _music[MusicScene.Combat] = LoadMusic("music_combat.wav");
            _eventAlarm = LoadMusic("event_alarm_loop.wav");

            _effects[AudioEffect.UiClick] = LoadEffect("ui_click.wav");
            _effects[AudioEffect.LootPickup] = LoadEffect("loot_pickup.wav");
            _effects[AudioEffect.LootFound] = LoadEffect("loot_found.wav");
            _effects[AudioEffect.SecretFound] = LoadEffect("secret_found.wav");
            _effects[AudioEffect.CombatStart] = LoadEffect("combat_start.wav");
            _effects[AudioEffect.WeaponFire] = LoadEffect("weapon_fire.wav");
            _effects[AudioEffect.MeleeImpact] = LoadEffect("melee_impact.wav");
            _effects[AudioEffect.EnemyHit] = LoadEffect("enemy_hit.wav");
            _effects[AudioEffect.EnemyAttack] = LoadEffect("enemy_attack.wav");
            _effects[AudioEffect.EnemyDown] = LoadEffect("enemy_down.wav");
            _effects[AudioEffect.Explosion] = LoadEffect("explosion.wav");
            _effects[AudioEffect.EventAlert] = LoadEffect("event_alert.wav");
            _effects[AudioEffect.Craft] = LoadEffect("craft.wav");
            _effects[AudioEffect.ItemUse] = LoadEffect("item_use.wav");
            _effects[AudioEffect.PlayerDeath] = LoadEffect("player_death.wav");
            ApplyVolumes();
        }

        /// <summary>Selecciona una banda sonora y suaviza el cambio durante unos instantes.</summary>
        public void SetMusicScene(MusicScene scene)
        {
            if (_isUnloaded || scene == _currentScene)
                return;

            if (_fadingScene != MusicScene.None && _fadingScene != _currentScene)
                Raylib.StopMusicStream(_music[_fadingScene]);

            _fadingScene = _currentScene;
            _fadingMusicFade = _currentMusicFade;
            _fadingMusicFadeStart = _fadingMusicFade;

            _currentScene = scene;
            _currentMusicFade = 0f;
            _musicTransitionElapsed = 0f;

            if (scene != MusicScene.None)
            {
                Music music = _music[scene];
                Raylib.SetMusicVolume(music, 0f);
                Raylib.PlayMusicStream(music);
            }
        }

        /// <summary>Activa la alarma ambiental mientras haya incidentes activos.</summary>
        public void SetEventAlarm(bool active)
        {
            if (_isUnloaded || active == _isEventAlarmActive)
                return;

            _isEventAlarmActive = active;
            if (active)
            {
                PlayEffect(AudioEffect.EventAlert);
                Raylib.SetMusicVolume(_eventAlarm, MusicVolume * 0.18f);
                Raylib.PlayMusicStream(_eventAlarm);
            }
            else
            {
                Raylib.StopMusicStream(_eventAlarm);
            }
        }

        /// <summary>Actualiza los búferes de las pistas que se están reproduciendo.</summary>
        public void Update()
        {
            if (_isUnloaded)
                return;

            UpdateMusicTransition();
            if (_currentScene != MusicScene.None)
                Raylib.UpdateMusicStream(_music[_currentScene]);
            if (_fadingScene != MusicScene.None)
                Raylib.UpdateMusicStream(_music[_fadingScene]);
            if (_isEventAlarmActive)
                Raylib.UpdateMusicStream(_eventAlarm);
        }

        /// <summary>Reproduce un efecto con su mezcla relativa al volumen global de efectos.</summary>
        public void PlayEffect(AudioEffect effect)
        {
            if (_isUnloaded)
                return;

            Sound sound = _effects[effect];
            Raylib.SetSoundVolume(sound, SfxVolume * GetEffectMix(effect));
            Raylib.PlaySound(sound);
        }

        /// <summary>Actualiza los tres niveles de mezcla desde los controles de configuración.</summary>
        public void SetVolumes(float master, float music, float sfx)
        {
            MasterVolume = ClampVolume(master);
            MusicVolume = ClampVolume(music);
            SfxVolume = ClampVolume(sfx);
            ApplyVolumes();
        }

        /// <summary>Detiene y libera todos los recursos de audio cargados.</summary>
        public void Unload()
        {
            if (_isUnloaded)
                return;

            foreach (Music music in _music.Values)
            {
                Raylib.StopMusicStream(music);
                Raylib.UnloadMusicStream(music);
            }
            Raylib.StopMusicStream(_eventAlarm);
            Raylib.UnloadMusicStream(_eventAlarm);
            foreach (Sound sound in _effects.Values)
                Raylib.UnloadSound(sound);

            _music.Clear();
            _effects.Clear();
            _isUnloaded = true;
        }

        private static Music LoadMusic(string fileName)
        {
            string path = GetAssetPath(fileName);
            Music music = Raylib.LoadMusicStream(path);
            if (!Raylib.IsMusicValid(music))
                throw new InvalidDataException($"No se pudo cargar la pista de audio: {path}");

            music.Looping = true;
            return music;
        }

        private static Sound LoadEffect(string fileName)
        {
            string path = GetAssetPath(fileName);
            Sound sound = Raylib.LoadSound(path);
            if (!Raylib.IsSoundValid(sound))
                throw new InvalidDataException($"No se pudo cargar el efecto de sonido: {path}");
            return sound;
        }

        private static string GetAssetPath(string fileName)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Audio", fileName);
            if (!File.Exists(path))
                throw new FileNotFoundException("No se encontró un recurso de audio.", path);
            return path;
        }

        private void ApplyVolumes()
        {
            if (!Raylib.IsAudioDeviceReady())
                return;

            Raylib.SetMasterVolume(MasterVolume);
            foreach (var track in _music)
            {
                float fade = track.Key == _currentScene
                    ? _currentMusicFade
                    : track.Key == _fadingScene
                        ? _fadingMusicFade
                        : 1f;
                Raylib.SetMusicVolume(track.Value, GetMusicTrackVolume(track.Key) * fade);
            }
            Raylib.SetMusicVolume(_eventAlarm, MusicVolume * 0.18f);
        }

        private void UpdateMusicTransition()
        {
            if (_musicTransitionElapsed >= MusicTransitionDurationSeconds)
                return;

            _musicTransitionElapsed = Math.Min(
                MusicTransitionDurationSeconds,
                _musicTransitionElapsed + Raylib.GetFrameTime());
            float progress = _musicTransitionElapsed / MusicTransitionDurationSeconds;

            if (_currentScene != MusicScene.None)
            {
                _currentMusicFade = progress;
                Raylib.SetMusicVolume(
                    _music[_currentScene],
                    GetMusicTrackVolume(_currentScene) * _currentMusicFade);
            }

            if (_fadingScene != MusicScene.None)
            {
                _fadingMusicFade = (1f - progress) * _fadingMusicFadeStart;
                Raylib.SetMusicVolume(
                    _music[_fadingScene],
                    GetMusicTrackVolume(_fadingScene) * _fadingMusicFade);
            }

            if (progress >= 1f)
            {
                if (_fadingScene != MusicScene.None)
                    Raylib.StopMusicStream(_music[_fadingScene]);
                _fadingScene = MusicScene.None;
                _fadingMusicFade = 0f;
                _currentMusicFade = _currentScene == MusicScene.None ? 0f : 1f;
            }
        }

        private float GetMusicTrackVolume(MusicScene scene) =>
            MusicVolume * (scene switch
            {
                MusicScene.Base => 0.52f,
                MusicScene.Loot => 0.46f,
                MusicScene.Combat => 0.48f,
                _ => 0f
            });

        private static float GetEffectMix(AudioEffect effect) =>
            effect switch
            {
                AudioEffect.UiClick => 0.28f,
                AudioEffect.EventAlert => 0.5f,
                AudioEffect.LootPickup => 0.62f,
                AudioEffect.PlayerDeath => 0.7f,
                _ => 0.58f
            };

        private static float ClampVolume(float volume) =>
            float.IsFinite(volume) ? Math.Clamp(volume, 0f, 1f) : 0f;
    }
}
