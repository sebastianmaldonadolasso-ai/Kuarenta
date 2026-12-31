using System.Collections.Generic;
using Malandro.Core;

namespace Malandro.Presentation
{
    /// <summary>
    /// Transición entre rondas. La simulación ya repartió, pero la vista retiene
    /// las cartas nuevas hasta que termina el aviso "Nueva Ronda".
    /// </summary>
    public sealed partial class MalandroMatchView
    {
        private NewRoundBannerView newRoundBanner;
        /// <summary>True desde la jugada que cierra la ronda hasta que empieza el reparto.</summary>
        private bool newRoundPending;
        /// <summary>Mesa de la ronda que terminó. Se sigue dibujando hasta que la pantalla se oscurece.</summary>
        private List<Card> endedRoundTable;
        private List<Card> tableBeforePlay;
        private Card cardBeforePlay;

        /// <summary>Las cartas de la ronda nueva están entrando.</summary>
        private bool newRoundDealing;

        private List<Card> ShownTable
        {
            get { return endedRoundTable ?? simulation.State.Table; }
        }

        private void BindNewRoundBanner()
        {
            newRoundBanner = ui.NewRoundBanner != null
                ? ui.NewRoundBanner
                : ui.GetComponentInChildren<NewRoundBannerView>(true);
            if (newRoundBanner != null) newRoundBanner.Hide();
        }

        private void BeforeNewRoundPlay(MatchCommand command)
        {
            tableBeforePlay = null;
            cardBeforePlay = null;
            if (newRoundBanner == null || simulation.State.Deck.Count > 0) return;
            tableBeforePlay = new List<Card>(simulation.State.Table);
            PlayCardCommand play = command as PlayCardCommand;
            cardBeforePlay = play != null
                ? FindInHand(simulation.State.GetSeat(play.Seat), play.CardId)
                : simulation.State.PendingPlayedCard;
        }

        private void AfterNewRoundPlay(List<MatchEvent> events)
        {
            List<Card> table = tableBeforePlay;
            Card played = cardBeforePlay;
            tableBeforePlay = null;
            cardBeforePlay = null;
            if (table == null || !newRoundBanner.CanShow) return;
            if (!NewRoundBannerMath.ShouldShow(events, simulation.State.MatchOver)) return;

            if (played != null && played.GridIndex.HasValue && events.Exists(e => e.Kind == "CardWentToTable"))
                table.Add(played);
            endedRoundTable = table;
            newRoundPending = true;
            itemsWaitForTurnHandoff = true;
        }

        /// <summary>Arranca el aviso al terminar la pausa de la última jugada.</summary>
        private bool TryBeginNewRoundBanner()
        {
            if (!newRoundPending) return false;
            if (newRoundBanner == null || simulation.State.MatchOver)
            {
                ResetNewRound();
                return false;
            }
            if (newRoundBanner.IsPlaying) return true;
            SetResolving(true, "new-round-banner");
            if (ui != null && ui.AmuletTooltip != null) ui.AmuletTooltip.Hide();
            newRoundBanner.Play();
            ClearRivalTurnOnScreen();
            RefreshItemSlotUseVisuals();
            return true;
        }

        private void TickNewRoundBanner(float dt)
        {
            if (!newRoundPending || newRoundBanner == null || !newRoundBanner.IsPlaying) return;
            resolvingElapsedSec = 0f;
            if (simulation.State.MatchOver)
            {
                ResetNewRound();
                SetResolving(false, "new-round-cancelled");
                return;
            }
            if (paused) return;

            bool done = newRoundBanner.Tick(dt);
            if (endedRoundTable != null && (done || newRoundBanner.FullyDimmed))
            {
                endedRoundTable = null;
                RefreshTable();
                RefreshPoisonStatus();
            }
            if (done) DealNewRound();
        }

        private void DealNewRound()
        {
            ResetNewRound();
            lastPlaySeat = simulation.State.CurrentSeat;
            handFingerprint = "";
            if (sfx != null) sfx.PlayDeal();

            newRoundDealing = true;
            // La animación secuencial solo libera el turno al llegar la última carta.
            if (newRoundBanner.AnimateDeal && (DealUnlockOnArrive || !DealSequential))
                QueueDealMotion();
            else
                TryFinishNewRoundDeal();
        }

        /// <summary>Entrega el turno apenas termina el reparto, sin otra pausa.</summary>
        private bool TryFinishNewRoundDeal()
        {
            if (!newRoundDealing) return false;
            newRoundDealing = false;
            aiTimer = TurnPaceMath.ResolveAiHandoffDelaySec(
                Malandro.App.SettingsStore.CpuTurnDelaySeconds, AiHandoffDelaySeconds);
            SetResolving(false, "new-round-dealt");
            RefreshUI();
            return true;
        }

        private void ResetNewRound()
        {
            newRoundPending = false;
            newRoundDealing = false;
            endedRoundTable = null;
            if (newRoundBanner != null) newRoundBanner.Hide();
        }
    }
}
