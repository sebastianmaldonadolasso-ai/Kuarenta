namespace Malandro.Core
{
    /// <summary>
    /// Transiciones de la cola de presentación (motion → FX → pausa de turno).
    /// Evita deadlocks: PumpFxQueue no arranca si <c>resolving</c> sigue true.
    /// </summary>
    public static class PresentationResolveGate
    {
        public const float DefaultWatchdogSec = 20f;

        public enum AfterMotion
        {
            PumpDeferredLimpiaFx,
            PumpPendingFx,
            BeginTurnPause
        }

        public static AfterMotion DecideAfterMotion(bool deferredLimpiaFx, bool hasPendingFx)
        {
            if (deferredLimpiaFx) return AfterMotion.PumpDeferredLimpiaFx;
            if (hasPendingFx) return AfterMotion.PumpPendingFx;
            return AfterMotion.BeginTurnPause;
        }

        /// <summary>
        /// True si hay que bajar <c>resolving</c> antes de llamar PumpFxQueue
        /// (PumpFxQueue aborta cuando resolving == true).
        /// </summary>
        public static bool MustClearResolvingBeforeFxPump(AfterMotion next)
        {
            return next == AfterMotion.PumpDeferredLimpiaFx
                   || next == AfterMotion.PumpPendingFx;
        }

        /// <summary>
        /// Paridad con <c>MalandroMatchView.FinishMotion</c>: tras motion, el HUD de vida (40)
        /// se refresca en limpia diferida, FX pendiente o al entrar en pausa de turno.
        /// El daño de limpia ya está en el estado; este flag marca cuándo pintar los labels.
        /// </summary>
        public static bool ShouldRefreshHpHudAfterMotion(AfterMotion next)
        {
            return next == AfterMotion.PumpDeferredLimpiaFx
                   || next == AfterMotion.PumpPendingFx
                   || next == AfterMotion.BeginTurnPause;
        }

        public static AfterMotion DecideAfterEmptyCaptureStart(bool deferredLimpiaFx, bool hasPendingFx)
        {
            return DecideAfterMotion(deferredLimpiaFx, hasPendingFx);
        }

        public static bool WatchdogTripped(float resolvingElapsedSec, float maxSec)
        {
            if (maxSec <= 0f) return false;
            return resolvingElapsedSec >= maxSec;
        }

        /// <summary>
        /// Simula N jugadas (motion + opcional limpia diferida + FX instantáneo + pausa)
        /// y comprueba que resolving siempre vuelve a false.
        /// </summary>
        public static bool SimulateRoundNeverStalls(
            int playCount,
            bool[] deferredLimpiaPerPlay,
            bool[] pendingKnockdownPerPlay,
            float turnPauseSec,
            float stepSec,
            float watchdogSec,
            out string stuckReason)
        {
            stuckReason = null;
            if (playCount <= 0)
            {
                stuckReason = "playCount<=0";
                return false;
            }

            bool resolving = false;
            float turnPause = 0f;
            float resolvingElapsed = 0f;
            bool pendingFx = false;
            bool deferredLimpia = false;

            for (int play = 0; play < playCount; play++)
            {
                // Inicio de jugada bloqueada por pausa/resolving.
                float waitBudget = watchdogSec > 0f ? watchdogSec : 60f;
                float waited = 0f;
                while ((resolving || turnPause > 0f) && waited < waitBudget)
                {
                    waited += stepSec;
                    if (turnPause > 0f)
                    {
                        turnPause -= stepSec;
                        if (turnPause <= 0f)
                        {
                            turnPause = 0f;
                            resolving = false;
                            resolvingElapsed = 0f;
                        }
                    }
                    else if (resolving)
                    {
                        resolvingElapsed += stepSec;
                        if (WatchdogTripped(resolvingElapsed, watchdogSec))
                        {
                            stuckReason = "watchdog before play " + play;
                            return false;
                        }
                    }
                }

                if (resolving || turnPause > 0f)
                {
                    stuckReason = "blocked entering play " + play;
                    return false;
                }

                // Motion de la jugada.
                resolving = true;
                resolvingElapsed = 0f;
                deferredLimpia = deferredLimpiaPerPlay != null
                                 && play < deferredLimpiaPerPlay.Length
                                 && deferredLimpiaPerPlay[play];
                pendingFx = pendingKnockdownPerPlay != null
                            && play < pendingKnockdownPerPlay.Length
                            && pendingKnockdownPerPlay[play];

                // Si hay knockdown pre-captura: FX primero (resolving ya true → hay que bajar para bombear).
                if (pendingFx)
                {
                    resolving = false;
                    // FX "instantáneo" en la simulación.
                    pendingFx = false;
                    resolving = true; // capture motion
                }

                // Fin de motion.
                AfterMotion next = DecideAfterMotion(deferredLimpia, pendingFx);
                deferredLimpia = false;
                if (MustClearResolvingBeforeFxPump(next))
                {
                    resolving = false;
                    // Pump FX
                    resolving = true;
                    // FX done
                    pendingFx = false;
                }

                // Pausa de turno.
                turnPause = turnPauseSec > 0f ? turnPauseSec : 0f;
                if (turnPause > 0f) resolving = true;
                else
                {
                    resolving = false;
                    resolvingElapsed = 0f;
                }
            }

            // Drenar última pausa.
            float drain = 0f;
            float drainBudget = watchdogSec > 0f ? watchdogSec : 60f;
            while ((resolving || turnPause > 0f) && drain < drainBudget)
            {
                drain += stepSec;
                if (turnPause > 0f)
                {
                    turnPause -= stepSec;
                    if (turnPause <= 0f)
                    {
                        turnPause = 0f;
                        resolving = false;
                    }
                }
            }

            if (resolving || turnPause > 0f)
            {
                stuckReason = "stuck after last play";
                return false;
            }

            stuckReason = null;
            return true;
        }
    }
}
