using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Fase B IA fácil: hold ocasional en carta sin captura; prioriza caída;
    /// si no, primera captura disponible o carta de menor rango.
    /// </summary>
    public static class EasyAiAgent
    {
        /// <param name="rivalAAutoCartonPower">Si true, Rival A usa el poder apenas pueda (≥20) antes de jugar.</param>
        /// <param name="holdRollOverride">
        /// Si no es null, reemplaza <c>random.NextDouble()</c> solo para el roll de hold (tests).
        /// </param>
        /// <param name="aiAlwaysHold">
        /// Debug: si true, Partner/Rivales intentan HOLD siempre que MayAttemptHold lo permita
        /// (una vez por ronda; no fuerza si Used / sin candidatos).
        /// </param>
        public static MatchCommand Decide(
            MatchSimulation simulation,
            SeatId seatId,
            Random random,
            bool rivalAAutoCartonPower = true,
            double? holdRollOverride = null,
            bool aiAlwaysHold = false)
        {
            if (simulation == null || random == null) return null;
            MatchState state = simulation.State;
            if (state == null || state.MatchOver || state.Phase != MatchPhase.AwaitingPlay) return null;
            if (state.CurrentSeat != seatId) return null;

            SeatState seat = state.GetSeat(seatId);
            if (seat == null || seat.Controller != ControllerKind.Ai || seat.Hand.Count == 0) return null;

            // Flag editable: cualquier asiento AI con SuperCaída + umbral (cast default = RivalA).
            if (CartonPowerMath.AiShouldUseNow(
                    rivalAAutoCartonPower,
                    simulation.CanUseCartonPower(seatId)))
                return new UseCartonPowerCommand(seatId);

            // Mesa boca abajo: juega a ciegas una carta legal al azar.
            if (simulation.Items.IsTableFaceDownFor(seatId))
            {
                List<Card> blind = new List<Card>();
                for (int i = 0; i < seat.Hand.Count; i++)
                    if (simulation.CanPlay(seat.Id, seat.Hand[i].Id)) blind.Add(seat.Hand[i]);
                if (blind.Count == 0) return null;
                return new PlayCardCommand(seat.Id, blind[random.Next(blind.Count)].Id);
            }

            Card held = seat.Hold.Card;
            if (held != null && held.HoldReady)
            {
                List<CaptureOption> holdOptions = simulation.GetCaptureOptions(held, seat.Team);
                bool knockdown = HasKnockdown(holdOptions);
                bool otherCard = false;
                for (int i = 0; i < seat.Hand.Count; i++)
                    if (!seat.Hand[i].InHold) otherCard = true;
                if (knockdown || !otherCard)
                    return new PlayCardCommand(seat.Id, held.Id);
            }

            bool mayHold = EasyAiHoldMath.MayAttemptHold(
                seat.Hold.Used, seat.Hold.Card != null, seat.Hand.Count);
            double holdRoll = holdRollOverride.HasValue ? holdRollOverride.Value : random.NextDouble();
            if (EasyAiHoldMath.ShouldAttemptHold(mayHold, holdRoll, aiAlwaysHold))
            {
                List<Card> holdCandidates = new List<Card>();
                for (int i = 0; i < seat.Hand.Count; i++)
                {
                    Card card = seat.Hand[i];
                    if (card.InHold) continue;
                    int options = simulation.GetCaptureOptions(card, seat.Team).Count;
                    if (EasyAiHoldMath.CardIsHoldCandidate(options, aiAlwaysHold))
                        holdCandidates.Add(card);
                }
                if (holdCandidates.Count > 0)
                {
                    Card candidate = holdCandidates[random.Next(holdCandidates.Count)];
                    return new PlaceHoldCommand(seat.Id, candidate.Id);
                }
            }

            List<Card> legal = new List<Card>();
            for (int i = 0; i < seat.Hand.Count; i++)
            {
                Card card = seat.Hand[i];
                if (simulation.CanPlay(seat.Id, card.Id)) legal.Add(card);
            }
            if (legal.Count == 0) return null;

            Card chosen = null;
            for (int i = 0; i < legal.Count; i++)
            {
                List<CaptureOption> options = simulation.GetCaptureOptions(legal[i], seat.Team);
                if (HasKnockdown(options))
                {
                    chosen = legal[i];
                    break;
                }
            }

            if (chosen == null)
            {
                for (int i = 0; i < legal.Count; i++)
                {
                    if (simulation.GetCaptureOptions(legal[i], seat.Team).Count > 0)
                    {
                        chosen = legal[i];
                        break;
                    }
                }
            }

            if (chosen == null)
            {
                chosen = legal[0];
                for (int i = 1; i < legal.Count; i++)
                    if (legal[i].Rank < chosen.Rank) chosen = legal[i];
            }

            return new PlayCardCommand(seat.Id, chosen.Id);
        }

        private static bool HasKnockdown(IList<CaptureOption> options)
        {
            if (options == null) return false;
            for (int i = 0; i < options.Count; i++)
                if (options[i].IsKnockdown) return true;
            return false;
        }
    }
}
