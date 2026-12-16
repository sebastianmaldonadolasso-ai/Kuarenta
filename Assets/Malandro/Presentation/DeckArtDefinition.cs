using System;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Arte de frente/dorso por mazo (ID GM de <c>runDeckSystem</c> / contentInit).
    /// </summary>
    [Serializable]
    public sealed class DeckArtEntry
    {
        [Tooltip("ID de mazo GM: aurora/starter, gallo, …")]
        public string DeckId = "aurora";
        public Sprite CardBack;
        [Tooltip("Opcional: library de caras de este mazo. Null = usar CardArtLibrary global.")]
        public CardArtLibrary Faces;
    }
}
