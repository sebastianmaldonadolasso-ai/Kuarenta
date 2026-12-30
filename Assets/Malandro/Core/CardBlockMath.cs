using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>Reglas del bloqueo de cartas de la mano (Rosa Eterna).</summary>
    public static class CardBlockMath
    {
        public const int DefaultCount = 2;
        public const int MinCount = 1;
        /// <summary>Una mano tiene 5 cartas y siempre queda una libre.</summary>
        public const int MaxCount = 4;

        public const float DefaultBlockedDarkening = 0.65f;
        public const float DefaultOffTurnDarkening = 0.3f;

        /// <summary>Brillo de una carta de la mano. Si está bloqueada fuera de turno manda el más oscuro.</summary>
        public static float Brightness(bool offTurn, float offTurnDarkening, bool blocked, float blockedDarkening)
        {
            float darkening = 0f;
            if (offTurn) darkening = Math.Max(darkening, offTurnDarkening);
            if (blocked) darkening = Math.Max(darkening, blockedDarkening);
            return 1f - Math.Max(0f, Math.Min(1f, darkening));
        }

        public static int ClampCount(int count)
        {
            return Math.Max(MinCount, Math.Min(MaxCount, count));
        }

        /// <summary>Cartas que debe tener la mano, contando la de hold. Con 2 bloqueadas son 3.</summary>
        public static int MinHandCards(int count)
        {
            return ClampCount(count) + 1;
        }

        public static bool IsPlayable(Card card)
        {
            return card != null && (!card.InHold || card.HoldReady);
        }

        /// <summary>Elige hasta count cartas al azar y deja al menos una jugable.</summary>
        public static List<Guid> Pick(IList<Card> hand, int count, Random random)
        {
            var picked = new List<Guid>();
            if (hand == null) return picked;
            var pool = new List<Card>();
            int playable = 0;
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i] == null) continue;
                pool.Add(hand[i]);
                if (IsPlayable(hand[i])) playable++;
            }

            while (picked.Count < count && pool.Count > 0)
            {
                int index = random.Next(pool.Count);
                Card card = pool[index];
                pool.RemoveAt(index);
                if (IsPlayable(card))
                {
                    if (playable <= 1) continue;
                    playable--;
                }
                picked.Add(card.Id);
            }
            return picked;
        }

        public static string ResumenSpanish(int count)
        {
            int n = ClampCount(count);
            return "Resumen: bloquea " + n + (n == 1 ? " carta" : " cartas")
                + " al azar de la mano contraria. No se pueden lanzar hasta que termina el siguiente turno de esa mano. "
                + "Hacen falta " + MinHandCards(n) + " o más cartas, contando la de hold. "
                + "Una carta en hold puede quedar bloqueada y conserva el hold. Siempre queda una carta jugable. "
                + "El rival apunta al jugador; el jugador elige un rival que cumpla el mínimo y puede cancelar sin gastar el ítem. "
                + "Se usa en el propio turno, antes de lanzar la carta. El cooldown empieza al activarlo.";
        }
    }
}
