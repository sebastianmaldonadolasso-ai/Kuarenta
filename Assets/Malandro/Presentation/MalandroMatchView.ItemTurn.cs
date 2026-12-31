using Malandro.Content;
using Malandro.Core;

namespace Malandro.Presentation
{
    /// <summary>Los ítems de cada lado se apagan fuera de su propio turno.</summary>
    public sealed partial class MalandroMatchView
    {
        /// <summary>
        /// La jugada de otro asiento todavía se está mostrando. La simulación ya
        /// pasó el turno, pero en pantalla el jugador aún no lo tiene.
        /// </summary>
        private bool itemsWaitForTurnHandoff;
        /// <summary>Quien jugó conserva el turno en pantalla hasta la entrega.</summary>
        private bool shownTurnHeld;
        private SeatId shownTurnSeat;
        private bool shownTurnEnds;
        /// <summary>Ítems que el rival usó en el turno que se ve en pantalla.</summary>
        private readonly bool[] rivalItemUsedThisTurn = new bool[ItemMath.SlotsPerTeam];
        /// <summary>Ítems usados en el turno que la simulación ya cerró pero sigue en pantalla.</summary>
        private readonly bool[] itemUseHeldOnScreen = new bool[ItemMath.SlotsPerTeam * 2];
        /// <summary>Ventanas de Estado en caída abiertas antes de la jugada que se está mostrando.</summary>
        private readonly bool[] statusWindowHeldOnScreen = new bool[ItemMath.SlotsPerTeam * 2];

        private static int ItemUseIndex(TeamId team, int slot)
        {
            return (team == TeamId.Them ? ItemMath.SlotsPerTeam : 0) + slot;
        }

        private bool ItemUsedInShownTurn(TeamId team, int slot)
        {
            return itemUseHeldOnScreen[ItemUseIndex(team, slot)] || simulation.Items.WasUsedThisTurn(team, slot);
        }

        /// <summary>La ventana sigue abierta en pantalla hasta que el turno vuelve a quien la abrió.</summary>
        private bool StatusWindowHeld(TeamId team, int slot)
        {
            return statusWindowHeldOnScreen[ItemUseIndex(team, slot)] && !simulation.State.MatchOver;
        }

        private void HoldItemUsesBeforePlay()
        {
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                statusWindowHeldOnScreen[ItemUseIndex(TeamId.Us, slot)] |= simulation.Items.IsStatusWindowOpen(TeamId.Us, slot);
                statusWindowHeldOnScreen[ItemUseIndex(TeamId.Them, slot)] |= simulation.Items.IsStatusWindowOpen(TeamId.Them, slot);
                itemUseHeldOnScreen[ItemUseIndex(TeamId.Us, slot)] |= simulation.Items.WasUsedThisTurn(TeamId.Us, slot);
                itemUseHeldOnScreen[ItemUseIndex(TeamId.Them, slot)] |= simulation.Items.WasUsedThisTurn(TeamId.Them, slot);
            }
        }

        private void HoldItemUseAfterPlay(TeamId team, int slot)
        {
            simulation.Items.EndUseTurn(team, slot);
            if (shownTurnHeld) itemUseHeldOnScreen[ItemUseIndex(team, slot)] = true;
        }

        private bool PlayerHasTurnForItems
        {
            get
            {
                return ItemCooldownMath.PlayerHasTurnForItems(
                    simulation.State.CurrentSeat, itemsWaitForTurnHandoff);
            }
        }

        private bool RivalHasTurnForItems(ItemDefinition item)
        {
            SeatId seat = shownTurnHeld ? shownTurnSeat : simulation.State.CurrentSeat;
            bool betweenRounds = newRoundDealing
                || (newRoundPending && newRoundBanner != null && newRoundBanner.IsPlaying);
            if (!ItemCooldownMath.RivalHasTurnForItems(seat, betweenRounds)) return false;
            return !ui.RivalItemOnlyOnOwnerTurn || RivalSeatMayUse(item, seat);
        }

        private void MarkRivalItemUsed(int slot)
        {
            if (ItemMath.IsValidSlotIndex(slot)) rivalItemUsedThisTurn[slot] = true;
        }

        private bool ShowsRivalItemUse(TeamId team, int slot)
        {
            return team == TeamId.Them && ui.RivalItemShowsUseColor && rivalItemUsedThisTurn[slot];
        }

        private void HoldItemsForTurnHandoff(SeatId actor, bool endsTurn)
        {
            shownTurnHeld = true;
            shownTurnSeat = actor;
            shownTurnEnds |= endsTurn;
            if (actor != SeatId.Player) itemsWaitForTurnHandoff = true;
            RefreshItemSlotUseVisuals();
        }

        /// <summary>Devuelve los ítems cuando el jugador ya puede actuar.</summary>
        private void ReleaseItemsAfterTurnHandoff()
        {
            if ((!itemsWaitForTurnHandoff && !shownTurnHeld) || resolving) return;
            itemsWaitForTurnHandoff = false;
            // Un hold deja el turno en el mismo asiento: lo usado sigue a la vista.
            if (shownTurnEnds) ClearRivalTurnOnScreen();
            System.Array.Clear(itemUseHeldOnScreen, 0, itemUseHeldOnScreen.Length);
            System.Array.Clear(statusWindowHeldOnScreen, 0, statusWindowHeldOnScreen.Length);
            shownTurnHeld = false;
            RefreshItemSlotUseVisuals();
        }

        private void ClearRivalTurnOnScreen()
        {
            shownTurnEnds = false;
            for (int i = 0; i < rivalItemUsedThisTurn.Length; i++) rivalItemUsedThisTurn[i] = false;
            System.Array.Clear(itemUseHeldOnScreen, 0, itemUseHeldOnScreen.Length);
            System.Array.Clear(statusWindowHeldOnScreen, 0, statusWindowHeldOnScreen.Length);
            rivalBlockHeldOnScreen = false;
            playerBlockingSlotHeld = -1;
        }

        private void ResetItemTurn()
        {
            itemsWaitForTurnHandoff = false;
            shownTurnHeld = false;
            aiCaidaPlan.Clear();
            ClearRivalTurnOnScreen();
        }
    }
}
