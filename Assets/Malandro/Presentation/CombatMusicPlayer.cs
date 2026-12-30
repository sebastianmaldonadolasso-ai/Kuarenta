using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Reproduce a la vez la versión normal y la de vida baja de una canción de combate.
    /// El cambio entre ambas solo mueve volúmenes, así la canción sigue en el mismo punto.
    /// </summary>
    public sealed class CombatMusicPlayer : MonoBehaviour
    {
        private const double StartDelaySeconds = 0.1;
        private const int DriftFramesBeforeResync = 3;

        private static int lastTrack = -1;
        private static readonly System.Random picker = new System.Random();

        private CombatMusicSettings settings;
        private int health;
        private float fade;
        private bool fadingOut;
        private bool stopped;
        private double startTime;
        private int driftFrames;

        public AudioSource NormalSource { get; private set; }
        public AudioSource LowSource { get; private set; }
        /// <summary>0 = versión normal, 1 = versión de vida baja.</summary>
        public float LowMix { get; private set; }

        private bool HasLow { get { return LowSource != null && LowSource.clip != null; } }

        private float TargetMix
        {
            get { return HasLow && CombatMusicMath.IsLowHealth(health, settings.LowHealthThreshold) ? 1f : 0f; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForNewPlay()
        {
            lastTrack = -1;
        }

        /// <summary>Crea el reproductor y arranca una canción. Null si no hay canciones.</summary>
        public static CombatMusicPlayer Create(Transform parent, CombatMusicSettings settings, int hp)
        {
            if (settings == null || settings.Tracks == null) return null;
            var valid = new List<CombatMusicTrack>();
            foreach (CombatMusicTrack track in settings.Tracks)
                if (track != null && track.Normal != null) valid.Add(track);

            int index = CombatMusicMath.PickTrack(valid.Count, lastTrack, picker.Next());
            if (index < 0) return null;
            lastTrack = index;

            var host = new GameObject("Combat Music");
            host.transform.SetParent(parent, false);
            CombatMusicPlayer player = host.AddComponent<CombatMusicPlayer>();
            player.Begin(settings, valid[index], hp);
            return player;
        }

        private void Begin(CombatMusicSettings config, CombatMusicTrack track, int hp)
        {
            settings = config;
            health = hp;
            NormalSource = CreateSource(track.Normal);
            if (track.LowHealth != null) LowSource = CreateSource(track.LowHealth);
            LowMix = TargetMix;
            fade = settings.FadeInSeconds > 0f ? 0f : 1f;
            ApplyVolumes();

            startTime = AudioSettings.dspTime + StartDelaySeconds;
            NormalSource.PlayScheduled(startTime);
            if (HasLow) LowSource.PlayScheduled(startTime);
        }

        private AudioSource CreateSource(AudioClip clip)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = true;
            source.spatialBlend = 0f;
            // Prioridad máxima para que los efectos no silencien la versión en espera.
            source.priority = 0;
            return source;
        }

        public void SetHealth(int hp)
        {
            health = hp;
        }

        public void FadeOut()
        {
            fadingOut = true;
        }

        public void Stop()
        {
            stopped = true;
            if (NormalSource != null) NormalSource.Stop();
            if (LowSource != null) LowSource.Stop();
        }

        public void Tick(float deltaTime)
        {
            if (stopped || settings == null || NormalSource == null) return;
            LowMix = CombatMusicMath.MoveTowards(LowMix, TargetMix, settings.CrossfadeSeconds, deltaTime);
            fade = fadingOut
                ? CombatMusicMath.MoveTowards(fade, 0f, settings.FadeOutSeconds, deltaTime)
                : CombatMusicMath.MoveTowards(fade, 1f, settings.FadeInSeconds, deltaTime);
            KeepInSync();
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float normal, low;
            CombatMusicMath.Gains(LowMix, out normal, out low);
            float volume = Mathf.Clamp01(settings.Volume) * fade;
            NormalSource.volume = volume * normal;
            if (HasLow) LowSource.volume = volume * low;
        }

        /// <summary>Si los archivos difieren en duración, realinea la versión que no se oye.</summary>
        private void KeepInSync()
        {
            if (!HasLow || AudioSettings.dspTime < startTime) return;
            if (!NormalSource.isPlaying || !LowSource.isPlaying) return;

            bool lowLeads = LowMix >= 0.5f;
            AudioSource leader = lowLeads ? LowSource : NormalSource;
            AudioSource follower = lowLeads ? NormalSource : LowSource;

            double target;
            if (!CombatMusicMath.TryResync(Position(leader), Length(leader.clip),
                    Position(follower), Length(follower.clip), out target))
            {
                driftFrames = 0;
                return;
            }
            if (++driftFrames < DriftFramesBeforeResync) return;
            driftFrames = 0;
            follower.timeSamples = Mathf.Clamp(
                (int)(target * follower.clip.frequency), 0, follower.clip.samples - 1);
        }

        private static double Position(AudioSource source)
        {
            return (double)source.timeSamples / source.clip.frequency;
        }

        private static double Length(AudioClip clip)
        {
            return (double)clip.samples / clip.frequency;
        }
    }
}
