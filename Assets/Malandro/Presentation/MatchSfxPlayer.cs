using UnityEngine;

namespace Malandro.Presentation
{
    public sealed class MatchSfxPlayer : MonoBehaviour
    {
        private AudioSource source;
        private MatchPresentationLibrary library;

        public void Initialize(MatchPresentationLibrary lib)
        {
            library = lib;
            source = gameObject.GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = false;
        }

        public void Play(AudioClip clip)
        {
            if (clip == null || source == null) return;
            source.PlayOneShot(clip);
        }

        public void PlayCardPlay() { Play(library != null ? library.SfxCardPlay : null); }
        public void PlayHold() { Play(library != null ? library.SfxCardHold : null); }
        public void PlayCapture() { Play(library != null ? library.SfxCapture : null); }
        public void PlayDamage() { Play(library != null ? library.SfxDamage : null); }
        public void PlayDeal() { Play(library != null ? library.SfxDeal : null); }
        public void PlayHover() { Play(library != null ? library.SfxCardHover : null); }
        public void PlayClick() { Play(library != null ? library.SfxClick : null); }
        public void PlayBanner() { Play(library != null ? library.SfxBanner : null); }
    }
}
