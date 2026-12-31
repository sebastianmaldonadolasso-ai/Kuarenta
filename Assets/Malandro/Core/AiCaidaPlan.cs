using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Caída que la IA se compromete a hacer después de activar un ítem de Estado en caída.
    /// Mientras está pendiente, la IA no decide otra jugada ni usa otros ítems.
    /// </summary>
    public sealed class AiCaidaPlan
    {
        private PlayCardCommand planned;
        private int slot;

        public void Clear()
        {
            planned = null;
        }

        /// <summary>Jugada que hace caída ahora. Prefiere la carta en hold (supercaída). Null si no hay.</summary>
        public static PlayCardCommand FindCaida(MatchSimulation sim, SeatId seatId)
        {
            if (sim == null || sim.State == null) return null;
            SeatState seat = sim.State.GetSeat(seatId);
            if (seat == null) return null;

            Card held = seat.Hold.Card;
            PlayCardCommand fromHold = held != null ? CaidaWith(sim, seat, held) : null;
            if (fromHold != null) return fromHold;

            for (int i = 0; i < seat.Hand.Count; i++)
            {
                PlayCardCommand play = CaidaWith(sim, seat, seat.Hand[i]);
                if (play != null) return play;
            }
            return null;
        }

        private static PlayCardCommand CaidaWith(MatchSimulation sim, SeatState seat, Card card)
        {
            if (!sim.CanPlay(seat.Id, card.Id)) return null;
            List<CaptureOption> options = sim.GetVisibleCaptureOptions(card, seat.Team);
            for (int i = 0; i < options.Count; i++)
                if (options[i].IsKnockdown) return new PlayCardCommand(seat.Id, card.Id, i);
            return null;
        }

        /// <summary>
        /// Activa el ítem. Con <paramref name="onlyOnCaida"/> solo lo hace si hay caída
        /// y deja esa jugada comprometida.
        /// </summary>
        public List<MatchEvent> TryArm(MatchSimulation sim, SeatId seatId, UseItemCommand use, bool onlyOnCaida)
        {
            PlayCardCommand caida = planned ?? FindCaida(sim, seatId);
            if (onlyOnCaida && caida == null) return null;

            List<MatchEvent> events = sim.Apply(use);
            if (!sim.Items.IsStatusWindowOpen(use.Team, use.SlotIndex)
                || events.Exists(e => e.Kind == "IllegalCommand"))
                return null;

            if (caida != null)
            {
                planned = caida;
                slot = use.SlotIndex;
            }
            return events;
        }

        /// <summary>Devuelve y olvida la caída comprometida, si sigue siendo válida.</summary>
        public PlayCardCommand Take(MatchSimulation sim, SeatId seatId)
        {
            PlayCardCommand play = planned;
            planned = null;
            if (play == null || sim == null || play.Seat != seatId) return null;
            SeatState seat = sim.State.GetSeat(seatId);
            if (!sim.Items.IsStatusWindowOpen(seat.Team, slot)) return null;
            Card card = seat.Hand.Find(c => c.Id == play.CardId);
            return card != null ? CaidaWith(sim, seat, card) : null;
        }
    }
}
