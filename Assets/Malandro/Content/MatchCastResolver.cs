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
            SeatId testSeat = SeatId.RivalA,
            CharacterDefinition testSeatCharacter = null)
        {
            if (MatchCastMath.UseTestSeatOverride(seat, testSeat, testSeatCharacter != null))
                return testSeatCharacter;

            return CharacterFromTeamCast(playerTeam, rivalTeam, seat);
        }

        /// <summary>
        /// Cast real del equipo (sin TestSeatCharacter). Usar en banner de caída/supercaída:
        /// si TestSeat=Player y TestSeatCharacter=Lombriz, CharacterForSeat(Player) devolvería
        /// Lombriz y el banner de Dante mostraría el arte equivocado.
        /// </summary>
        public static CharacterDefinition CharacterFromTeamCast(
            TeamDefinition playerTeam,
            TeamDefinition rivalTeam,
            SeatId seat)
        {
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
            SeatId testSeat = SeatId.RivalA,
            CharacterDefinition testSeatCharacter = null)
        {
            if (simulation == null) return;
            ApplySeat(simulation, playerTeam, rivalTeam, SeatId.Player, testSeat, testSeatCharacter);
            ApplySeat(simulation, playerTeam, rivalTeam, SeatId.Partner, testSeat, testSeatCharacter);
            ApplySeat(simulation, playerTeam, rivalTeam, SeatId.RivalA, testSeat, testSeatCharacter);
            ApplySeat(simulation, playerTeam, rivalTeam, SeatId.RivalB, testSeat, testSeatCharacter);
        }

        private static void ApplySeat(
            MatchSimulation simulation,
            TeamDefinition playerTeam,
            TeamDefinition rivalTeam,
            SeatId seat,
            SeatId testSeat,
            CharacterDefinition testSeatCharacter)
        {
            CharacterDefinition character = CharacterForSeat(
                playerTeam, rivalTeam, seat, testSeat, testSeatCharacter);
            if (character == null)
            {
                // Sin ficha: conservar SuperCaída default del StartNewMatch.
                return;
            }

            simulation.ApplySeatLoadout(seat, character.ResolvedDisplayName, character.SuperCaida);
        }
    }
}
