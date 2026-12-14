using System;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Arte de frente/dorso por mazo (ID GM de <c>runDeckSystem</c> / contentInit).
    /// El archivo se llama igual que el ScriptableObject (MonoScript primario).
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Deck Art Catalog", fileName = "DeckArtCatalog")]
    public sealed class DeckArtCatalog : ScriptableObject
    {
        [Tooltip("Mazo activo de la partida (hasta que exista run/deck select).")]
        public string ActiveDeckId = "aurora";
        public DeckArtEntry[] Decks;

        public Sprite ResolveBack(string deckId, Sprite fallback)
        {
            string id = string.IsNullOrEmpty(deckId) ? ActiveDeckId : deckId;
            if (Decks != null)
            {
                for (int i = 0; i < Decks.Length; i++)
                {
                    DeckArtEntry e = Decks[i];
                    if (e == null || string.IsNullOrEmpty(e.DeckId)) continue;
                    if (string.Equals(e.DeckId, id, StringComparison.OrdinalIgnoreCase) && e.CardBack != null)
                        return e.CardBack;
                }
            }
            return fallback;
        }

        public CardArtLibrary ResolveFaces(string deckId, CardArtLibrary fallback)
        {
            string id = string.IsNullOrEmpty(deckId) ? ActiveDeckId : deckId;
            if (Decks != null)
            {
                for (int i = 0; i < Decks.Length; i++)
                {
                    DeckArtEntry e = Decks[i];
                    if (e == null || string.IsNullOrEmpty(e.DeckId)) continue;
                    if (string.Equals(e.DeckId, id, StringComparison.OrdinalIgnoreCase) && e.Faces != null)
                        return e.Faces;
                }
            }
            return fallback;
        }
    }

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
