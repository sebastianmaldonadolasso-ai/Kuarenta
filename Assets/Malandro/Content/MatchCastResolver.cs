using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Resuelve ficha por asiento a partir del equipo Us / Them configurado en Inspector.
    /// </summary>
    public static class MatchCastResolver
    {
        public static CharacterDefinition CharacterForSeat(
            TeamDefinition playerTeam,
            TeamDefinition rivalTeam,
            SeatId seat,
            CharacterDefinition testPartnerOverride = null)
        {
            if (MatchCastMath.UseTestPartnerOverride(seat, testPartnerOverride != null))
                return testPartnerOverride;

            TeamId side = MatchCastMath.SideForSeat(seat);
            TeamSlot slot = MatchCastMath.SlotForSeat(seat);
            TeamDefinition team = side == TeamId.Us ? playerTeam : rivalTeam;
            if (team == null) return null;
            return team.GetSlot(slot);
        }

        public static void ApplyToSimulation(
            MatchSimulation simulation,
            TeamDefinition playerTeam,
            TeamDefinition rivalTeam,
            CharacterDefinition testPartnerOverride = null)
        {
            if (simulation == null) return;
            ApplySeat(simulation, playerTeam, rivalTeam, SeatId.Player, testPartnerOverride);
            ApplySeat(simulation, playerTeam, rivalTeam, SeatId.Partner, testPartnerOverride);
            ApplySeat(simulation, playerTeam, rivalTeam, SeatId.RivalA, testPartnerOverride);
            ApplySeat(simulation, playerTeam, rivalTeam, SeatId.RivalB, testPartnerOverride);
        }

        private static void ApplySeat(
            MatchSimulation simulation,
            TeamDefinition playerTeam,
            TeamDefinition rivalTeam,
            SeatId seat,
            CharacterDefinition testPartnerOverride)
        {
            CharacterDefinition character = CharacterForSeat(
                playerTeam, rivalTeam, seat, testPartnerOverride);
            if (character == null)
            {
                // Sin ficha: conservar SuperCaída default del StartNewMatch.
                return;
            }

            simulation.ApplySeatLoadout(seat, character.ResolvedDisplayName, character.SuperCaida);
        }
    }
}
