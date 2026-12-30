using Malandro.Core;

namespace Malandro.Presentation
{
    /// <summary>Los ítems del jugador se apagan fuera de su propio turno.</summary>
    public sealed partial class MalandroMatchView
    {
        /// <summary>
        /// La jugada de otro asiento todavía se está mostrando. La simulación ya
        /// pasó el turno, pero en pantalla el jugador aún no lo tiene.
        /// </summary>
        private bool itemsWaitForTurnHandoff;

        private bool PlayerHasTurnForItems
        {
            get
            {
                return ItemCooldownMath.PlayerHasTurnForItems(
                    simulation.State.CurrentSeat, itemsWaitForTurnHandoff);
            }
        }

        private void HoldItemsForTurnHandoff(SeatId actor)
        {
            if (actor == SeatId.Player) return;
            itemsWaitForTurnHandoff = true;
            RefreshItemSlotUseVisuals();
        }

        /// <summary>Devuelve los ítems cuando el jugador ya puede actuar.</summary>
        private void ReleaseItemsAfterTurnHandoff()
        {
            if (!itemsWaitForTurnHandoff || resolving) return;
            itemsWaitForTurnHandoff = false;
            RefreshItemSlotUseVisuals();
        }
    }
}
