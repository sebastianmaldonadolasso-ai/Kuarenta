using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>El rival activa sus ítems de Estado en caída justo antes de hacer caída.</summary>
    public sealed partial class MalandroMatchView
    {
        [Header("Estado en caída del rival")]
        [Tooltip("Segundos que espera el rival entre activar el ítem y lanzar su carta.")]
        [Range(0f, 5f)] public float RivalStatusOnCaidaDelaySec = 1f;
        [Tooltip("Aviso cuando el rival activa un ítem de Estado en caída. {0} = personaje, {1} = ítem, {2} = estado.")]
        public LocalizedText4 RivalStatusOnCaidaText = new LocalizedText4
        {
            Spanish = "{0} usa {1}: su caída aplica {2}.",
            English = "{0} uses {1}: their caída applies {2}.",
            French = "{0} utilise {1} : sa caída applique {2}.",
            Portuguese = "{0} usa {1}: sua caída aplica {2}."
        };

        private readonly AiCaidaPlan aiCaidaPlan = new AiCaidaPlan();

        /// <summary>Juega la caída comprometida. False si no había ninguna.</summary>
        private bool PlayAiPlannedCaida(SeatState actor)
        {
            PlayCardCommand play = aiCaidaPlan.Take(simulation, actor.Id);
            if (play == null) return false;
            ApplyCommandWithMotion(play);
            aiTimer = 0f;
            return true;
        }

        private bool TryAiStatusOnCaida(SeatState actor)
        {
            if (actor == null || actor.Team != TeamId.Them || simulation.Items == null) return false;
            bool armed = false;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (item == null || item.PassiveAmulet || !item.HasStatusOnCaidaEffect) continue;
                if (item.ResolvedEstado == TeamStatusKind.None) continue;
                if (!RivalSeatMayUse(item, actor.Id)) continue;
                if (!simulation.Items.IsAvailable(actor.Team, slot)) continue;

                UseItemCommand use = new UseItemCommand(
                        actor.Team,
                        slot,
                        item.ResolvedEffectKind,
                        item.ResolvedEffectDurationTurns,
                        item.ResolvedExtraCaidaDamage,
                        item.HasCooldown,
                        item.ResolvedCooldownKind,
                        item.ResolvedCooldownCount,
                        item.ResolvedCaidaMultiplier,
                        item.ResolvedEffectDurationUnit)
                    .WithActivatingSeat(actor.Id)
                    .WithStatus(item.ResolvedEstado, item.ResolvedPoisonDamagePerTurn, item.ResolvedPoisonAmount)
                    .WithPoisonDuration(item.ResolvedPoisonDurationRounds);

                List<MatchEvent> used = aiCaidaPlan.TryArm(simulation, actor.Id, use, item.AiStatusOnlyOnCaida);
                if (used == null) continue;

                armed = true;
                ReadEvents(used, deferFx: false);
                MarkRivalItemUsed(slot);
                string text = TableFlipText(RivalStatusOnCaidaText);
                if (!string.IsNullOrEmpty(text))
                    feedback = text.Replace("{0}", actor.DisplayName)
                        .Replace("{1}", item.ResolvedDisplayName)
                        .Replace("{2}", TeamStatusMath.DisplaySpanish(item.ResolvedEstado));
            }

            if (!armed) return false;
            RefreshItemSlotUseVisuals();
            RefreshUI();
            aiTimer = Mathf.Max(0.05f, RivalStatusOnCaidaDelaySec);
            return true;
        }
    }
}
