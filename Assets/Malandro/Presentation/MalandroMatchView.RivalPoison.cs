using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>Decisiones del rival cuando su equipo tiene Poison. El compañero no entra aquí.</summary>
    public sealed partial class MalandroMatchView
    {
        [Header("Rival_poison")]
        [Tooltip("Regla 1: si el rival tiene Poison y no puede usar ahora un ítem que lo quite, y puede hacer limpia, juega esa limpia antes que una caída u otra captura.")]
        public bool RivalPoisonLimpiaSinColada = true;
        [Tooltip("Regla 2: si el rival tiene Poison y puede quitarlo con un ítem, y en la mesa hay limpia, hace la limpia y se guarda el ítem.")]
        public bool RivalPoisonGuardarColadaSiLimpia = true;
        [Tooltip("Regla 3: si el rival tiene Poison, puede quitarlo con un ítem y no hay limpia, usa ese ítem.")]
        public bool RivalPoisonUsarColadaSinLimpia = true;
        [Tooltip("Regla 4: la limpia del rival le quita el Poison antes de que esa carta lo cobre. Desmarcado = esa limpia sí recibe el daño de Poison. El jugador no cambia.")]
        public bool RivalPoisonLimpiaSinDano = true;
        [Tooltip("Segundos extra antes de que el rival juegue la limpia que cura Poison. 0 = el ritmo de siempre.")]
        [Range(0f, 5f)] public float RivalPoisonDelaySec = 0f;

        private PlayCardCommand pendingRivalPoisonLimpia;

        /// <summary>Copia la casilla de la regla 4 a la partida en curso.</summary>
        private void SyncRivalPoisonRules()
        {
            if (simulation != null) simulation.RivalLimpiaClearsPoison = RivalPoisonLimpiaSinDano;
        }

        /// <summary>True si este rival va a curarse con una limpia en vez de su jugada normal.</summary>
        private bool RivalPoisonPrefersLimpia(SeatState current)
        {
            SyncRivalPoisonRules();
            if (current == null || current.Team != TeamId.Them || simulation == null || simulation.Statuses == null)
                return false;
            bool poisoned = simulation.Statuses.Has(TeamId.Them, TeamStatusKind.Poison);
            AiLimpiaPlay limpia = poisoned ? AiPoisonMath.FindLimpia(simulation, current.Id) : null;
            return AiPoisonMath.PrefersLimpia(
                poisoned,
                RivalHasUsablePoisonCleanse(current),
                RivalPoisonLimpiaSinColada,
                RivalPoisonGuardarColadaSiLimpia,
                limpia != null);
        }

        /// <summary>Limpia que este rival debe jugar ahora. Null si las reglas no la piden.</summary>
        private PlayCardCommand RivalPoisonLimpiaCommand(SeatState current)
        {
            if (!RivalPoisonPrefersLimpia(current)) return null;
            AiLimpiaPlay limpia = AiPoisonMath.FindLimpia(simulation, current.Id);
            return limpia != null ? limpia.ToCommand(current.Id) : null;
        }

        /// <summary>
        /// Espera la pausa de Rival_poison y luego juega la limpia guardada.
        /// True si este tick ya quedó resuelto.
        /// </summary>
        private bool PlayPendingRivalPoisonLimpia()
        {
            if (pendingRivalPoisonLimpia == null) return false;
            PlayCardCommand play = pendingRivalPoisonLimpia;
            pendingRivalPoisonLimpia = null;
            if (simulation == null || simulation.State == null || simulation.State.CurrentSeat != play.Seat)
                return false;
            ApplyCommandWithMotion(play);
            aiTimer = 0f;
            return true;
        }

        /// <summary>True si la limpia quedó en pausa y todavía no se juega.</summary>
        private bool HoldRivalPoisonLimpia(PlayCardCommand play)
        {
            if (play == null || RivalPoisonDelaySec <= 0f) return false;
            pendingRivalPoisonLimpia = play;
            aiTimer = RivalPoisonDelaySec;
            return true;
        }

        /// <summary>True si este asiento puede usar ahora un ítem rival que quite Poison.</summary>
        private bool RivalHasUsablePoisonCleanse(SeatState current)
        {
            if (current == null || simulation == null || simulation.Items == null) return false;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (item == null || !item.HasStatusCleanseEffect) continue;
                if (item.ResolvedEstado != TeamStatusKind.Poison) continue;
                if (!RivalSeatMayUse(item, current.Id)) continue;
                if (!simulation.Items.IsAvailable(current.Team, slot)) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// True si este ítem de quitar Poison no debe usarse ahora por las reglas de Rival_poison.
        /// La cura de vida, cuando el equipo no tiene Poison, no cambia.
        /// </summary>
        private bool RivalPoisonBlocksCleanse(SeatState current, ItemDefinition item)
        {
            if (current == null || item == null || current.Team != TeamId.Them) return false;
            if (item.ResolvedEstado != TeamStatusKind.Poison) return false;
            if (simulation == null || simulation.Statuses == null) return false;
            if (!simulation.Statuses.Has(current.Team, TeamStatusKind.Poison)) return false;
            bool canLimpia = AiPoisonMath.FindLimpia(simulation, current.Id) != null;
            if (AiPoisonMath.SavesCleanseForLimpia(true, canLimpia, RivalPoisonGuardarColadaSiLimpia)) return true;
            return !AiPoisonMath.UsesCleanseWithoutLimpia(true, canLimpia, RivalPoisonUsarColadaSinLimpia);
        }
    }
}
