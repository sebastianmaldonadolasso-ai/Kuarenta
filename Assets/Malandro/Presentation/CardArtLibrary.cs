using System;
using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    [Serializable]
    public sealed class CardArtEntry
    {
        public Suit Suit;
        public int Rank;
        public Sprite Face;
    }

    [CreateAssetMenu(menuName = "Malandro/Card Art Library")]
    public sealed class CardArtLibrary : ScriptableObject
    {
        [Tooltip("ID de mazo GM por defecto para este set de caras (aurora/starter).")]
        public string DeckId = "aurora";
        public Sprite CardBack;
        public List<CardArtEntry> Cards = new List<CardArtEntry>();

        public Sprite GetFace(Card card)
        {
            if (card == null) return null;
            for (int i = 0; i < Cards.Count; i++)
                if (Cards[i].Suit == card.Suit && Cards[i].Rank == card.Rank)
                    return Cards[i].Face;
            return null;
        }

        public Sprite GetBack()
        {
            return CardBack;
        }
    }
}
