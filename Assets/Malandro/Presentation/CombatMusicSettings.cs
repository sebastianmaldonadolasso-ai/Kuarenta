using System;
using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    [Serializable]
    public sealed class CombatMusicTrack
    {
        [Tooltip("Versión normal de la canción.")]
        public AudioClip Normal;

        [Tooltip("La misma canción para cuando queda poca vida. Debe tener la misma duración y empezar en el mismo punto. Vacío = siempre suena la normal.")]
        public AudioClip LowHealth;
    }

    /// <summary>Canciones y ajustes de la música de combate.</summary>
    [CreateAssetMenu(menuName = "Malandro/Combat Music Settings", fileName = "CombatMusicSettings")]
    public sealed class CombatMusicSettings : ScriptableObject
    {
        public const string ResourcePath = "Malandro/CombatMusicSettings";

        [Tooltip("Canciones de combate. En cada combate suena una al azar, en loop.")]
        public List<CombatMusicTrack> Tracks = new List<CombatMusicTrack>();

        [Tooltip("Volumen de la música de combate.")]
        [Range(0f, 1f)]
        public float Volume = 0.8f;

        [Header("Vida baja")]
        [Tooltip("Con esta vida o menos suena la versión Low Health. Al curarse por encima vuelve la normal.")]
        [Min(0)]
        public int LowHealthThreshold = CombatMusicMath.DefaultLowHealth;

        [Tooltip("Segundos que tarda el cambio entre la versión normal y la de vida baja.")]
        [Min(0f)]
        public float CrossfadeSeconds = CombatMusicMath.DefaultCrossfadeSeconds;

        [Header("Entrada y salida")]
        [Tooltip("Segundos que tarda en subir el volumen al empezar el combate.")]
        [Min(0f)]
        public float FadeInSeconds = 0.5f;

        [Tooltip("Segundos que tarda en apagarse al terminar el combate.")]
        [Min(0f)]
        public float FadeOutSeconds = 0.6f;
    }
}
