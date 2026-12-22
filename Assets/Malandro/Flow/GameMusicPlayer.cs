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

        [Tooltip("Si está activo, detiene la música al entrar a esta escena (combate).")]
        public bool StopInstead;

        private void Awake()
        {
            if (Source == null)
                Source = GetComponent<AudioSource>();

            if (StopInstead)
            {
                if (Instance != null)
                    Instance.StopMusic();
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
            if (nextClip == null) return;
            Clip = nextClip;
            PlayAssignedClip(false);
        }

        public void StopMusic()
        {
            if (Source == null) return;
            Source.Stop();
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
