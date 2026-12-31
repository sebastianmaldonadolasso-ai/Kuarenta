using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Limpia que el asiento puede hacer ahora: la carta y la captura, como índice de
    /// GetVisibleCaptureOptions. Solo cuenta lo que el equipo ve boca arriba.
    /// </summary>
    public sealed class AiLimpiaPlay
    {
        public readonly Guid CardId;
        public readonly int OptionIndex;

        public AiLimpiaPlay(Guid cardId, int optionIndex)
        {
            CardId = cardId;
            OptionIndex = optionIndex;
        }

        public PlayCardCommand ToCommand(SeatId seat)
        {
            return new PlayCardCommand(seat, CardId, OptionIndex);
        }
    }

    /// <summary>
    /// Reglas del rival con Poison. Sin Poison, o con la casilla apagada, no cambian la jugada.
    /// El compañero no usa estas reglas: las llama solo el asiento rival.
    /// </summary>
    public static class AiPoisonMath
    {
        /// <summary>
        /// Limpia posible ahora. Prefiere una que además sea caída, y si no, la carta en hold.
        /// Null si no hay limpia.
        /// </summary>
        public static AiLimpiaPlay FindLimpia(MatchSimulation sim, SeatId seatId)
        {
            if (sim == null || sim.State == null) return null;
            SeatState seat = sim.State.GetSeat(seatId);
            if (seat == null) return null;

            AiLimpiaPlay best = null;
            Card held = seat.Hold.Card;
            if (held != null)
            {
                best = LimpiaWith(sim, seat, held, best);
                if (best != null && IsKnockdown(sim, seat, held, best.OptionIndex) && best.CardId == held.Id)
                    return best;
            }
            for (int i = 0; i < seat.Hand.Count; i++)
            {
                Card card = seat.Hand[i];
                if (card.InHold) continue;
                best = LimpiaWith(sim, seat, card, best);
                if (best != null && best.CardId == card.Id && IsKnockdown(sim, seat, card, best.OptionIndex))
                    return best;
            }
            return best;
        }

        /// <summary>
        /// True si este asiento debe jugar la limpia en vez de su elección normal.
        /// </summary>
        public static bool PrefersLimpia(bool poisoned, bool canCleanse, bool limpiaWithoutCleanse, bool saveCleanseWhenLimpia, bool canLimpia)
        {
            if (!poisoned || !canLimpia) return false;
            return canCleanse ? saveCleanseWhenLimpia : limpiaWithoutCleanse;
        }

        /// <summary>
        /// True si el rival debe saltarse la Colada este turno porque puede curarse con una limpia.
        /// </summary>
        public static bool SavesCleanseForLimpia(bool poisoned, bool canLimpia, bool saveCleanseWhenLimpia)
        {
            return poisoned && canLimpia && saveCleanseWhenLimpia;
        }

        /// <summary>
        /// True si, estando infectado y sin limpia, la regla deja usar la Colada.
        /// Fuera de Poison no decide: la cura de vida sigue igual.
        /// </summary>
        public static bool UsesCleanseWithoutLimpia(bool poisoned, bool canLimpia, bool useCleanseWhenNoLimpia)
        {
            if (!poisoned || canLimpia) return true;
            return useCleanseWhenNoLimpia;
        }

        /// <summary>La primera limpia de esa carta, salvo que ya haya una que además es caída.</summary>
        private static AiLimpiaPlay LimpiaWith(MatchSimulation sim, SeatState seat, Card card, AiLimpiaPlay current)
        {
            if (!sim.CanPlay(seat.Id, card.Id)) return current;
            List<CaptureOption> options = sim.GetVisibleCaptureOptions(card, seat.Team);
            for (int i = 0; i < options.Count; i++)
            {
                if (!ClearsTable(sim, card, options[i])) continue;
                if (options[i].IsKnockdown) return new AiLimpiaPlay(card.Id, i);
                if (current == null) current = new AiLimpiaPlay(card.Id, i);
            }
            return current;
        }

        private static bool IsKnockdown(MatchSimulation sim, SeatState seat, Card card, int optionIndex)
        {
            List<CaptureOption> options = sim.GetVisibleCaptureOptions(card, seat.Team);
            return optionIndex >= 0 && optionIndex < options.Count && options[optionIndex].IsKnockdown;
        }

        /// <summary>True si tras esa captura la mesa queda vacía, contando el arrastre y las cartas boca abajo.</summary>
        private static bool ClearsTable(MatchSimulation sim, Card card, CaptureOption option)
        {
            var rest = new List<Card>(sim.State.Table);
            for (int i = 0; i < option.TableCards.Count; i++)
                if (!rest.Remove(option.TableCards[i])) return false;
            CaptureRules.TakeChain(rest, card.Rank);
            return rest.Count == 0;
        }
    }
}
