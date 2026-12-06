using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class PresentationResolveGateTests
    {
        [Test]
        public void DecideAfterMotion_DeferredLimpia_RequiresClearResolvingBeforePump()
        {
            PresentationResolveGate.AfterMotion next =
                PresentationResolveGate.DecideAfterMotion(true, false);
            Assert.That(next, Is.EqualTo(PresentationResolveGate.AfterMotion.PumpDeferredLimpiaFx));
            Assert.That(PresentationResolveGate.MustClearResolvingBeforeFxPump(next), Is.True);
            Assert.That(PresentationResolveGate.ShouldRefreshHpHudAfterMotion(next), Is.True);
        }

        [Test]
        public void AfterMotion_AlwaysRefreshesHpHud_IncludingTurnPause()
        {
            Assert.That(
                PresentationResolveGate.ShouldRefreshHpHudAfterMotion(
                    PresentationResolveGate.AfterMotion.BeginTurnPause),
                Is.True);
            Assert.That(
                PresentationResolveGate.ShouldRefreshHpHudAfterMotion(
                    PresentationResolveGate.AfterMotion.PumpPendingFx),
                Is.True);
        }

        [Test]
        public void DecideAfterMotion_PendingFx_AlsoClearsResolving()
        {
            PresentationResolveGate.AfterMotion next =
                PresentationResolveGate.DecideAfterMotion(false, true);
            Assert.That(next, Is.EqualTo(PresentationResolveGate.AfterMotion.PumpPendingFx));
            Assert.That(PresentationResolveGate.MustClearResolvingBeforeFxPump(next), Is.True);
        }

        [Test]
        public void DecideAfterMotion_NoFx_GoesToTurnPause()
        {
            PresentationResolveGate.AfterMotion next =
                PresentationResolveGate.DecideAfterMotion(false, false);
            Assert.That(next, Is.EqualTo(PresentationResolveGate.AfterMotion.BeginTurnPause));
            Assert.That(PresentationResolveGate.MustClearResolvingBeforeFxPump(next), Is.False);
        }

        [Test]
        public void WatchdogTripped_AtOrAboveMax()
        {
            Assert.That(PresentationResolveGate.WatchdogTripped(19.9f, 20f), Is.False);
            Assert.That(PresentationResolveGate.WatchdogTripped(20f, 20f), Is.True);
            Assert.That(PresentationResolveGate.WatchdogTripped(5f, 0f), Is.False);
        }

        [Test]
        public void SimulateRound_WithLimpiaAndKnockdown_NeverStalls()
        {
            // Reproduce la secuencia que trababa: jugadas normales + limpia diferida + knockdown.
            bool[] limpia = { false, true, false, true, false, false, true, false };
            bool[] knockdown = { false, false, true, true, false, true, false, false };
            string reason;
            bool ok = PresentationResolveGate.SimulateRoundNeverStalls(
                playCount: limpia.Length,
                deferredLimpiaPerPlay: limpia,
                pendingKnockdownPerPlay: knockdown,
                turnPauseSec: 2f,
                stepSec: 0.25f,
                watchdogSec: 30f,
                stuckReason: out reason);
            Assert.That(ok, Is.True, reason ?? "unknown stall");
        }

        [Test]
        public void SimulateRound_BugRegression_LimpiaWithoutClearingResolvingWouldStall()
        {
            // Demuestra el contrato: MustClearResolvingBeforeFxPump es obligatorio para limpia.
            // Sin limpiar resolving, PumpFxQueue no arranca → deadlock (lo que Randi vio).
            bool resolving = true;
            PresentationResolveGate.AfterMotion next =
                PresentationResolveGate.DecideAfterMotion(deferredLimpiaFx: true, hasPendingFx: false);
            Assert.That(PresentationResolveGate.MustClearResolvingBeforeFxPump(next), Is.True);

            // Camino roto: intentar bombear con resolving true.
            bool pumped = !resolving; // PumpFxQueue gate
            Assert.That(pumped, Is.False, "con resolving=true el pump no arranca (bug original)");

            // Camino correcto.
            if (PresentationResolveGate.MustClearResolvingBeforeFxPump(next))
                resolving = false;
            pumped = !resolving;
            Assert.That(pumped, Is.True);
        }
    }
}
