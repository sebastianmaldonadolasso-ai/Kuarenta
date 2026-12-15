using System;

namespace Malandro.Core
{
    /// <summary>
    /// Mapea eventos de captura/caída → asiento que dispara el banner FX.
    /// CardPlayed usa DisplayName del asiento (p. ej. "Dante"), no las etiquetas fijas "Jugador".
    /// </summary>
    public static class MatchKnockdownSeatMath
    {
        public static SeatId InferActingSeatFromEvents(
            string[] cardPlayedMessages,
            string playerDisplayName,
            string partnerDisplayName,
            string rivalADisplayName,
            string rivalBDisplayName)
        {
            if (cardPlayedMessages == null) return SeatId.Player;
            for (int i = 0; i < cardPlayedMessages.Length; i++)
            {
                SeatId seat;
                if (TryInferSeatFromCardPlayed(
                    cardPlayedMessages[i],
                    playerDisplayName,
                    partnerDisplayName,
                    rivalADisplayName,
                    rivalBDisplayName,
                    out seat))
                    return seat;
            }

            return SeatId.Player;
        }

        /// <summary>
        /// Equipo que captura: debe coincidir con el asiento del CardPlayed.
        /// Bug: InferActingTeam solo miraba prefijo "Rival" → con DisplayName de ficha
        /// ("Tio borracho…") devolvía Us y el VFX de caída iba al ThrowOrigin del portrait.
        /// </summary>
        public static TeamId InferActingTeamFromEvents(
            string[] cardPlayedMessages,
            string playerDisplayName,
            string partnerDisplayName,
            string rivalADisplayName,
            string rivalBDisplayName)
        {
            SeatId seat = InferActingSeatFromEvents(
                cardPlayedMessages,
                playerDisplayName,
                partnerDisplayName,
                rivalADisplayName,
                rivalBDisplayName);
            return CartonPowerMath.TeamForSeat(seat);
        }

        /// <summary>
        /// True si el objetivo de impacto de caída debe usar la carta de mesa (stops),
        /// no el ThrowOrigin del asiento (portrait).
        /// </summary>
        public static bool KnockdownImpactUsesTableCard(bool hasTableStopPose)
        {
            return hasTableStopPose;
        }

        /// <summary>
        /// Cartón de captura = equipo del asiento que jugó (comando), no el parseo del mensaje.
        /// Si InferActingTeamFromEvents falla (DisplayName), stops quedan vacíos y el VFX
        /// cae en ThrowOrigin → efecto sobre el portrait en vez de la carta.
        /// </summary>
        public static TeamId CaptureTeamForActingSeat(SeatId actingSeat)
        {
            return CartonPowerMath.TeamForSeat(actingSeat);
        }

        /// <summary>
        /// Elige posición de impacto del VFX: stop de mesa &gt; lead real &gt; sin ThrowOrigin.
        /// </summary>
        public static bool TryResolveKnockdownImpactPos(
            bool hasTableStop,
            float tableStopX,
            float tableStopY,
            bool hasLeadPose,
            float leadX,
            float leadY,
            bool leadIsThrowOriginFallback,
            out float x,
            out float y)
        {
            if (hasTableStop)
            {
                x = tableStopX;
                y = tableStopY;
                return true;
            }

            if (hasLeadPose && !leadIsThrowOriginFallback)
            {
                x = leadX;
                y = leadY;
                return true;
            }

            x = 0f;
            y = 0f;
            return false;
        }

        public static bool TryInferSeatFromCardPlayed(
            string cardPlayedMessage,
            string playerDisplayName,
            string partnerDisplayName,
            string rivalADisplayName,
            string rivalBDisplayName,
            out SeatId seat)
        {
            seat = SeatId.Player;
            if (string.IsNullOrEmpty(cardPlayedMessage)) return false;

            // Preferir el DisplayName más largo (evita prefijos ambiguos).
            SeatId best = SeatId.Player;
            int bestLen = -1;
            TryName(cardPlayedMessage, playerDisplayName, SeatId.Player, ref best, ref bestLen);
            TryName(cardPlayedMessage, partnerDisplayName, SeatId.Partner, ref best, ref bestLen);
            TryName(cardPlayedMessage, rivalADisplayName, SeatId.RivalA, ref best, ref bestLen);
            TryName(cardPlayedMessage, rivalBDisplayName, SeatId.RivalB, ref best, ref bestLen);
            if (bestLen >= 0)
            {
                seat = best;
                return true;
            }

            // Etiquetas default de StartNewMatch (antes de ApplySeatLoadout).
            if (StartsWithActor(cardPlayedMessage, "Jugador"))
            {
                seat = SeatId.Player;
                return true;
            }

            if (StartsWithActor(cardPlayedMessage, "Compañero")
                || StartsWithActor(cardPlayedMessage, "Companero"))
            {
                seat = SeatId.Partner;
                return true;
            }

            if (StartsWithActor(cardPlayedMessage, "Rival A"))
            {
                seat = SeatId.RivalA;
                return true;
            }

            if (StartsWithActor(cardPlayedMessage, "Rival B"))
            {
                seat = SeatId.RivalB;
                return true;
            }

            return false;
        }

        private static void TryName(
            string message,
            string displayName,
            SeatId seatId,
            ref SeatId best,
            ref int bestLen)
        {
            if (string.IsNullOrWhiteSpace(displayName)) return;
            string name = displayName.Trim();
            if (!StartsWithActor(message, name)) return;
            if (name.Length <= bestLen) return;
            bestLen = name.Length;
            best = seatId;
        }

        public static bool StartsWithActor(string message, string actorName)
        {
            if (string.IsNullOrEmpty(message) || string.IsNullOrEmpty(actorName)) return false;
            if (!message.StartsWith(actorName, StringComparison.OrdinalIgnoreCase)) return false;
            if (message.Length == actorName.Length) return true;
            char next = message[actorName.Length];
            return next == ' ' || next == '\t' || next == ':' || next == ',';
        }

        /// <summary>
        /// True si el DamageDealt debe encolar banner Super caída (fromHold).
        /// </summary>
        public static bool DamageMessageIsSuperKnockdown(string damageMessage)
        {
            if (string.IsNullOrEmpty(damageMessage)) return false;
            return damageMessage.IndexOf("supercaída", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool DamageMessageIsNormalKnockdown(string damageMessage)
        {
            if (string.IsNullOrEmpty(damageMessage)) return false;
            if (DamageMessageIsSuperKnockdown(damageMessage)) return false;
            return damageMessage.IndexOf("caída", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
