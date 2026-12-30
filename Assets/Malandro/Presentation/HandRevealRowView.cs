using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Fila de mini cartas bajo el retrato. Los nodos viven en el prefab / escena.
    /// </summary>
    public sealed class HandRevealRowView : MonoBehaviour
    {
        public SeatId Seat = SeatId.Partner;
        public MiniCardView[] Cards;

        private void OnEnable()
        {
            if (!Application.isPlaying)
                ShowEditPreview();
        }

        [Header("Arte mini (Assets/Items/mini_cards)")]
        public Sprite Clubs;
        public Sprite Hearts;
        public Sprite Spades;
        public Sprite Diamonds;
        public Sprite ClubsHold;
        public Sprite HeartsHold;
        public Sprite SpadesHold;
        public Sprite DiamondsHold;

        public void Hide()
        {
            if (Cards == null) return;
            for (int i = 0; i < Cards.Length; i++)
            {
                if (Cards[i] != null)
                    Cards[i].Hide();
            }

            gameObject.SetActive(false);
        }

        /// <param name="hiddenBack">Si no es null, las cartas se muestran boca abajo con ese dorso.</param>
        public void ShowHand(
            SeatState seat, MatchItemRuntime items = null, float darkening = 0f, Sprite hiddenBack = null)
        {
            gameObject.SetActive(true);
            DrawAboveSeatChrome();
            if (Cards == null) return;

            int shown = 0;
            if (seat != null && seat.Hand != null)
            {
                for (int i = 0; i < seat.Hand.Count && shown < Cards.Length; i++)
                {
                    Card card = seat.Hand[i];
                    if (card == null || Cards[shown] == null) continue;
                    if (hiddenBack != null) Cards[shown].ShowBack(hiddenBack);
                    else Cards[shown].Show(card, FaceFor(card.Suit, false), FaceFor(card.Suit, true));
                    Cards[shown].SetBlocked(items != null && items.IsCardBlocked(seat.Id, card.Id), darkening);
                    shown++;
                }
            }

            for (int i = shown; i < Cards.Length; i++)
            {
                if (Cards[i] != null)
                    Cards[i].Hide();
            }
        }

        public void ShowEditPreview()
        {
            gameObject.SetActive(true);
            DrawAboveSeatChrome();
            if (Cards == null) return;
            Suit[] suits = { Suit.S, Suit.H, Suit.D, Suit.C, Suit.S };
            int[] ranks = { 1, 7, 11, 12, 13 };
            for (int i = 0; i < Cards.Length; i++)
            {
                if (Cards[i] == null) continue;
                Card sample = new Card(suits[i % suits.Length], ranks[i % ranks.Length]);
                sample.InHold = i == Cards.Length - 1;
                Cards[i].Show(sample, FaceFor(sample.Suit, false), FaceFor(sample.Suit, true));
            }
        }

        /// <summary>
        /// Powerup y el retrato de Rival B se dibujan después del asiento y tapan
        /// la fila. Un Canvas propio deja las mini cartas encima, bajo el retrato.
        /// </summary>
        private void DrawAboveSeatChrome()
        {
            if (!Application.isPlaying) return;
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null)
                canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 40;
        }

        private Sprite FaceFor(Suit suit, bool hold)
        {
            switch (suit)
            {
                case Suit.H: return hold ? HeartsHold : Hearts;
                case Suit.D: return hold ? DiamondsHold : Diamonds;
                case Suit.C: return hold ? ClubsHold : Clubs;
                default: return hold ? SpadesHold : Spades;
            }
        }
    }
}
