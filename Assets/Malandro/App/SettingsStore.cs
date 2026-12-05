using System;
using UnityEngine;

namespace Malandro.App
{
    [Serializable]
    public sealed class ControlSettings
    {
        public string HoldButton = "right";
        public bool QuickVideoKeys = true;
        public int CursorHoldDelayMs = 150;
    }

    [Serializable]
    public sealed class GameplaySettings
    {
        public bool HoldPreview = true;
        public bool PlayAssist = true;
        /// <summary>
        /// Equivale a GM <c>mostrar_debug</c>: muestra el panel de historial/debug.
        /// Por defecto oculto; se activa desde el menú de pausa.
        /// </summary>
        public bool ShowMatchHistory = false;
        /// <summary>Legacy GM frames at 60fps; presentation converts to seconds.</summary>
        public int CpuTurnDelay = 50;
    }

    [Serializable]
    public sealed class VideoSettings
    {
        public bool Fullscreen = true;
        public int TargetFps = 60;
    }

    [Serializable]
    public sealed class AudioSettings
    {
        public float MasterVolume = 1f;
        public float MusicVolume = 0.8f;
        public float SfxVolume = 1f;
    }

    [Serializable]
    public sealed class LocaleSettings
    {
        public string Language = "es-419";
    }

    [Serializable]
    public sealed class AppSettings
    {
        public ControlSettings Controls = new ControlSettings();
        public GameplaySettings Gameplay = new GameplaySettings();
        public VideoSettings Video = new VideoSettings();
        public AudioSettings Audio = new AudioSettings();
        public LocaleSettings Locale = new LocaleSettings();
    }

    /// <summary>
    /// Fase A: settings mínimos persistidos en PlayerPrefs (JSON).
    /// </summary>
    public static class SettingsStore
    {
        private const string PrefsKey = "malandro.app_settings.v1";
        private static AppSettings cached;

        public static AppSettings Current
        {
            get
            {
                if (cached == null) cached = Load();
                return cached;
            }
        }

        public static AppSettings Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                cached = new AppSettings();
                return cached;
            }

            try
            {
                cached = JsonUtility.FromJson<AppSettings>(json) ?? new AppSettings();
            }
            catch
            {
                cached = new AppSettings();
            }

            if (cached.Controls == null) cached.Controls = new ControlSettings();
            if (cached.Gameplay == null) cached.Gameplay = new GameplaySettings();
            if (cached.Video == null) cached.Video = new VideoSettings();
            if (cached.Audio == null) cached.Audio = new AudioSettings();
            if (cached.Locale == null) cached.Locale = new LocaleSettings();
            if (string.IsNullOrEmpty(cached.Locale.Language)) cached.Locale.Language = "es-419";
            return cached;
        }

        public static void Save()
        {
            if (cached == null) cached = new AppSettings();
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(cached));
            PlayerPrefs.Save();
        }

        public static float CpuTurnDelaySeconds
        {
            get { return Current.Gameplay.CpuTurnDelay / 60f; }
        }
    }
}
