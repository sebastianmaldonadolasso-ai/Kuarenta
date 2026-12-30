using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Amuletos pasivos. El efecto dura mientras el amuleto está equipado.
    /// Tortilla: caída del jugador arma el doble; la siguiente caída del compañero lo cobra.
    /// </summary>
    public sealed class MatchAmuletRuntime
    {
        private readonly bool[] partnerCaidaDouble = new bool[2];
        private readonly bool[] evenCaidaRankBase = new bool[2];
        private readonly bool[] captureThreeHeal = new bool[2];
        private readonly bool[] firstHandRankBias = new bool[2];
        private readonly bool[] rankSevenKnockdownBonus = new bool[2];
        private readonly bool[] firstIncomingKnockdownBlock = new bool[2];
        private readonly bool[] firstIncomingKnockdownUsed = new bool[2];
        private readonly bool[] partnerRankEcho = new bool[2];
        private readonly bool[] itemSpreadToPartner = new bool[2];
        private double partnerRankEchoChance = PartnerRankEchoChance;

        public const double PartnerRankEchoChance = 0.30;

        public const int RankSevenKnockdownBonusAmount = 7;
        public const int RankSevenKnockdownRank = 7;

        public const double FirstHandNewRankWeight = 1.6;
        public const double FirstHandSeenRankWeight = 1.0;

        public const int CaptureThreeHealThreshold = 3;
        public const int CaptureThreeHealAmount = 3;
        private readonly bool[] armed = new bool[2];

        public void ResetMatchState()
        {
            armed[0] = false;
            armed[1] = false;
            ResetRoundState();
        }

        public void ResetRoundState()
        {
            firstIncomingKnockdownUsed[0] = false;
            firstIncomingKnockdownUsed[1] = false;
        }

        public void SetPartnerCaidaDouble(TeamId team, bool equipped)
        {
            int i = Index(team);
            partnerCaidaDouble[i] = equipped;
            if (!equipped)
                armed[i] = false;
        }

        public bool IsPartnerCaidaDoubleEquipped(TeamId team)
        {
            return partnerCaidaDouble[Index(team)];
        }

        public void SetEvenCaidaRankBase(TeamId team, bool equipped)
        {
            evenCaidaRankBase[Index(team)] = equipped;
        }

        public bool IsEvenCaidaRankBaseEquipped(TeamId team)
        {
            return evenCaidaRankBase[Index(team)];
        }

        public void SetCaptureThreeHeal(TeamId team, bool equipped)
        {
            captureThreeHeal[Index(team)] = equipped;
        }

        public bool IsCaptureThreeHealEquipped(TeamId team)
        {
            return captureThreeHeal[Index(team)];
        }

        public void SetFirstHandRankBias(TeamId team, bool equipped)
        {
            firstHandRankBias[Index(team)] = equipped;
        }

        public bool IsFirstHandRankBiasEquipped(TeamId team)
        {
            return firstHandRankBias[Index(team)];
        }

        public void SetRankSevenKnockdownBonus(TeamId team, bool equipped)
        {
            rankSevenKnockdownBonus[Index(team)] = equipped;
        }

        public bool IsRankSevenKnockdownBonusEquipped(TeamId team)
        {
            return rankSevenKnockdownBonus[Index(team)];
        }

        /// <summary>
        /// +7 si el amuleto está equipado y la caída es sobre un 7. Entra después del daño base.
        /// </summary>
        public int RankSevenBonus(TeamId team, int rank)
        {
            if (!rankSevenKnockdownBonus[Index(team)]) return 0;
            if (rank != RankSevenKnockdownRank) return 0;
            return RankSevenKnockdownBonusAmount;
        }

        public void SetFirstIncomingKnockdownBlock(TeamId team, bool equipped)
        {
            firstIncomingKnockdownBlock[Index(team)] = equipped;
        }

        public bool IsFirstIncomingKnockdownBlockEquipped(TeamId team)
        {
            return firstIncomingKnockdownBlock[Index(team)];
        }

        /// <summary>
        /// La primera caída o supercaída de la ronda contra el portador no hace daño de caída.
        /// La limpia de esa jugada no se anula.
        /// </summary>
        public bool TryBlockIncomingKnockdown(TeamId defender)
        {
            int i = Index(defender);
            if (!firstIncomingKnockdownBlock[i] || firstIncomingKnockdownUsed[i]) return false;
            firstIncomingKnockdownUsed[i] = true;
            return true;
        }

        public void SetPartnerRankEcho(TeamId team, bool equipped)
        {
            partnerRankEcho[Index(team)] = equipped;
        }

        public bool IsPartnerRankEchoEquipped(TeamId team)
        {
            return partnerRankEcho[Index(team)];
        }

        /// <summary>Tests pueden forzar la tirada. El juego usa 30%.</summary>
        public void SetPartnerRankEchoChance(double chance)
        {
            if (chance < 0) chance = 0;
            if (chance > 1) chance = 1;
            partnerRankEchoChance = chance;
        }

        public bool RollPartnerRankEcho(Random random)
        {
            if (random == null) return false;
            return random.NextDouble() < partnerRankEchoChance;
        }

        public void SetItemSpreadToPartner(TeamId team, bool equipped)
        {
            itemSpreadToPartner[Index(team)] = equipped;
        }

        public bool IsItemSpreadToPartnerEquipped(TeamId team)
        {
            return itemSpreadToPartner[Index(team)];
        }

        /// <summary>
        /// Compañero del rival al que apunta un ítem de ese equipo. False sin el amuleto
        /// o si el objetivo es del propio equipo.
        /// </summary>
        public bool TryGetItemSpreadSeat(TeamId team, SeatId target, out SeatId spread)
        {
            spread = TeammateOf(target);
            return IsItemSpreadToPartnerEquipped(team) && TeamForSeat(target) != team;
        }

        public static SeatId TeammateOf(SeatId seat)
        {
            TeamId team = TeamForSeat(seat);
            return IsPlayerSeat(team, seat) ? PartnerSeat(team) : LeadSeat(team);
        }

        public static SeatId PartnerSeat(TeamId team)
        {
            return team == TeamId.Them ? SeatId.RivalB : SeatId.Partner;
        }

        public static SeatId LeadSeat(TeamId team)
        {
            return team == TeamId.Them ? SeatId.RivalA : SeatId.Player;
        }

        /// <summary>
        /// Elige una carta del mazo. Un rango ausente en la mano pesa 1.6; uno ya presente, 1.
        /// El mismo número con otro palo cuenta como repetido.
        /// </summary>
        public static int PickFirstHandRankIndex(IList<Card> deck, IList<Card> hand, Random random)
        {
            if (deck == null || deck.Count == 0) return 0;
            if (random == null) return 0;

            double total = 0;
            double[] weights = new double[deck.Count];
            for (int i = 0; i < deck.Count; i++)
            {
                weights[i] = HandHasRank(hand, deck[i].Rank)
                    ? FirstHandSeenRankWeight
                    : FirstHandNewRankWeight;
                total += weights[i];
            }

            double roll = random.NextDouble() * total;
            double cursor = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                cursor += weights[i];
                if (roll < cursor) return i;
            }

            return weights.Length - 1;
        }

        private static bool HandHasRank(IList<Card> hand, int rank)
        {
            if (hand == null) return false;
            for (int i = 0; i < hand.Count; i++)
                if (hand[i] != null && hand[i].Rank == rank) return true;
            return false;
        }

        /// <summary>
        /// Cartas de la jugada: la jugada, las de la mesa de esa captura y el arrastre.
        /// </summary>
        public int CaptureHealAmount(TeamId team, int cardsCollected)
        {
            if (!captureThreeHeal[Index(team)]) return 0;
            if (cardsCollected < CaptureThreeHealThreshold) return 0;
            return CaptureThreeHealAmount;
        }

        /// <summary>
        /// Si el amuleto está equipado y el rango es 2, 4 o 6, el daño base pasa a ese valor.
        /// </summary>
        public int ReplaceKnockdownBaseDamage(TeamId team, int rank, int baseDamage)
        {
            if (!evenCaidaRankBase[Index(team)]) return baseDamage;
            if (rank == 2 || rank == 4 || rank == 6) return rank;
            return baseDamage;
        }

        public bool IsArmed(TeamId team)
        {
            return armed[Index(team)];
        }

        /// <summary>True si esta caída del compañero debe duplicarse.</summary>
        public bool ShouldDoublePartnerCaida(TeamId team, SeatId seat)
        {
            int i = Index(team);
            return partnerCaidaDouble[i] && armed[i] && IsPartnerSeat(team, seat);
        }

        public void OnKnockdown(TeamId team, SeatId seat)
        {
            int i = Index(team);
            if (!partnerCaidaDouble[i]) return;

            if (IsPlayerSeat(team, seat))
            {
                armed[i] = true;
                return;
            }

            if (IsPartnerSeat(team, seat) && armed[i])
                armed[i] = false;
        }

        /// <summary>
        /// El turno del compañero terminó o se saltó. Si no cobró el doble, se pierde.
        /// </summary>
        public void OnSeatTurnEnded(SeatId seat)
        {
            TeamId team = TeamForSeat(seat);
            if (!IsPartnerSeat(team, seat)) return;
            armed[Index(team)] = false;
        }

        public static bool IsPlayerSeat(TeamId team, SeatId seat)
        {
            return team == TeamId.Us ? seat == SeatId.Player : seat == SeatId.RivalA;
        }

        public static bool IsPartnerSeat(TeamId team, SeatId seat)
        {
            return team == TeamId.Us ? seat == SeatId.Partner : seat == SeatId.RivalB;
        }

        public static TeamId TeamForSeat(SeatId seat)
        {
            return seat == SeatId.RivalA || seat == SeatId.RivalB ? TeamId.Them : TeamId.Us;
        }

        private static int Index(TeamId team)
        {
            return team == TeamId.Them ? 1 : 0;
        }
    }
}
