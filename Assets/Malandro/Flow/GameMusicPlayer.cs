using UnityEngine;

namespace Malandro.Flow
{
    /// <summary>
    /// Música de flujo. El clip, el loop, el stop y el volumen se editan en el Inspector.
    /// El objeto que arranca la canción persiste al cambiar de escena.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameMusicPlayer : MonoBehaviour
    {
        public static GameMusicPlayer Instance { get; private set; }

        [Tooltip("AudioSource de este objeto. Si queda vacío, se usa el del mismo GameObject.")]
        public AudioSource Source;

        [Tooltip("Canción de esta escena. Vacío = no cambia la que ya suena.")]
        public AudioClip Clip;

        [Tooltip("Volumen de esta música, editable a mano.")]
        [Range(0f, 1f)]
        public float Volume = 0.8f;

        [Tooltip("Si está activo, la canción se repite.")]
        public bool Loop = true;

        [Tooltip("Si está activo, pausa la música al entrar a esta escena (combate). Al salir sigue donde iba.")]
        public bool StopInstead;

        private bool suspended;
        private AudioClip suspendedClip;
        private int suspendedSample;
        private bool quitting;

        private void Awake()
        {
            if (Source == null)
                Source = GetComponent<AudioSource>();

            if (StopInstead)
            {
                if (Instance != null)
                    Instance.SuspendMusic();
                if (Instance != this)
                    Destroy(gameObject);
                return;
            }

            if (Instance != null && Instance != this)
            {
                Instance.ApplySceneRequest(Clip, Loop);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            ApplySourceSettings();
            PlayAssignedClip(true);
        }

        private void OnApplicationQuit()
        {
            quitting = true;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (Instance != this) return;
            ApplySourceSettings();
        }

        private void OnValidate()
        {
            if (Volume < 0f) Volume = 0f;
            if (Volume > 1f) Volume = 1f;
            if (Source == null)
                Source = GetComponent<AudioSource>();
            ApplySourceSettings();
        }

        public void ApplySceneRequest(AudioClip nextClip, bool nextLoop)
        {
            Loop = nextLoop;
            ApplySourceSettings();
            if (suspended)
            {
                if (nextClip == null || nextClip == suspendedClip)
                {
                    ResumeMusic();
                    return;
                }
                suspended = false;
                suspendedClip = null;
            }
            if (nextClip == null) return;
            Clip = nextClip;
            PlayAssignedClip(false);
        }

        /// <summary>Calla la música y recuerda en qué punto iba.</summary>
        public void SuspendMusic()
        {
            if (suspended || Source == null || Source.clip == null || !Source.isPlaying) return;
            suspended = true;
            suspendedClip = Source.clip;
            suspendedSample = Source.timeSamples;
            Source.Stop();
        }

        /// <summary>Retoma la música pausada desde donde se quedó.</summary>
        public void ResumeMusic()
        {
            if (!suspended) return;
            AudioClip clip = suspendedClip;
            suspended = false;
            suspendedClip = null;
            if (quitting || Source == null || clip == null) return;
            Source.clip = clip;
            Source.Play();
            if (suspendedSample > 0 && suspendedSample < clip.samples)
                Source.timeSamples = suspendedSample;
        }

        private void PlayAssignedClip(bool forceRestart)
        {
            if (Source == null || Clip == null) return;

            bool sameClipPlaying = Source.isPlaying && Source.clip == Clip;
            Source.clip = Clip;
            Source.loop = Loop;
            if (sameClipPlaying && !forceRestart) return;
            Source.Play();
        }

        private void ApplySourceSettings()
        {
            if (Source == null) return;
            Source.playOnAwake = false;
            Source.loop = Loop;
            Source.spatialBlend = 0f;
            Source.volume = Volume;
        }
    }
}
