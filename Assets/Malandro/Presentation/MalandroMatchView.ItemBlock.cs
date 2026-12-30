using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>Bloqueo de ítems (Helado de Salcedo). Por ahora solo lo usa el rival.</summary>
    public sealed partial class MalandroMatchView
    {
        [Header("Bloqueo de ítems")]
        [Tooltip("Aviso cuando el rival bloquea tus ítems. {0} = personaje, {1} = ítem.")]
        public LocalizedText4 ItemBlockUsedText = new LocalizedText4
        {
            Spanish = "{0} usa {1}: tus ítems están bloqueados.",
            English = "{0} uses {1}: your items are blocked.",
            French = "{0} utilise {1} : tes objets sont bloqués.",
            Portuguese = "{0} usa {1}: seus itens estão bloqueados."
        };
        [Tooltip("Aviso al hacer click en un ítem bloqueado.")]
        public LocalizedText4 ItemBlockedClickText = new LocalizedText4
        {
            Spanish = "Tus ítems están bloqueados.",
            English = "Your items are blocked.",
            French = "Tes objets sont bloqués.",
            Portuguese = "Seus itens estão bloqueados."
        };
        [Tooltip("Aviso al hacer click en este ítem cuando lo tiene el jugador.")]
        public LocalizedText4 ItemBlockRivalOnlyText = new LocalizedText4
        {
            Spanish = "Por ahora solo los rivales usan este ítem.",
            English = "For now only rivals use this item.",
            French = "Pour l'instant, seuls les rivaux utilisent cet objet.",
            Portuguese = "Por enquanto só os rivais usam este item."
        };

        /// <summary>Rival cuya jugada se está animando y que puede bloquear al terminar.</summary>
        private SeatId? itemBlockSeat;
        /// <summary>La simulación ya soltó el bloqueo, pero la jugada que lo cierra sigue en pantalla.</summary>
        private bool itemBlockHeldOnScreen;

        private bool ShowsItemBlock(ItemSlotView slot)
        {
            if (simulation == null || simulation.Items == null) return false;
            if (TeamForItemSlot(slot) != TeamId.Us) return false;
            if (!itemBlockHeldOnScreen && !simulation.Items.IsTeamBlocked(TeamId.Us)) return false;
            return PlayerItemAt((int)ItemMath.ClampSlot(slot.SlotId)) != null;
        }

        private bool PlayerHoldsItemBlock(int slot)
        {
            ItemDefinition item = PlayerItemAt(slot);
            return item != null && item.HasItemBlockEffect;
        }

        /// <summary>Click en un ítem bloqueado o en el bloqueo del jugador. False = seguir con el flujo normal.</summary>
        private bool HandleItemBlockClick(ItemSlotView slot)
        {
            if (paused || resolving || ui == null || TeamForItemSlot(slot) != TeamId.Us) return false;
            if (simulation.Items.IsAwaitingTarget || !PlayerHasTurnForItems) return false;
            int index = (int)ItemMath.ClampSlot(slot.SlotId);
            if (PlayerItemAt(index) == null) return false;

            if (simulation.Items.IsTeamBlocked(TeamId.Us))
                feedback = TableFlipText(ItemBlockedClickText);
            else if (PlayerHoldsItemBlock(index))
                feedback = TableFlipText(ItemBlockRivalOnlyText);
            else
                return false;
            RefreshUI();
            return true;
        }

        private void BeforeItemBlockPlay()
        {
            itemBlockSeat = null;
            itemBlockHeldOnScreen = simulation.Items.IsTeamBlocked(TeamId.Us);
        }

        private void AfterItemBlockPlay(SeatId actor, List<MatchEvent> events)
        {
            bool played = false;
            bool roundEnded = false;
            for (int i = 0; i < events.Count; i++)
            {
                string kind = events[i].Kind;
                if (kind == "CardWentToTable" || kind == "CaptureStarted") played = true;
                else if (kind == "RoundEnded") roundEnded = true;
            }

            if (!played || simulation.State.MatchOver) itemBlockHeldOnScreen = false;
            // La última jugada de la ronda ya abre la siguiente: ahí no se bloquea.
            if (played && !roundEnded && !simulation.State.MatchOver
                && simulation.State.GetSeat(actor).Team == TeamId.Them)
                itemBlockSeat = actor;
        }

        private void OnItemBlockPlayResolved()
        {
            itemBlockHeldOnScreen = false;
            if (!itemBlockSeat.HasValue) return;
            SeatId seat = itemBlockSeat.Value;
            itemBlockSeat = null;
            TryAiItemBlock(simulation.State.GetSeat(seat));
        }

        /// <summary>Slot con el que la IA rival bloquearía ahora. -1 = ninguno.</summary>
        private int AiItemBlockSlot(SeatState actor)
        {
            if (actor == null || actor.Team != TeamId.Them || rivalTeam == null) return -1;
            if (simulation.Items.IsAwaitingTarget || !simulation.CanBlockItems(actor.Team)) return -1;

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (item == null || !item.HasItemBlockEffect) continue;
                if (!RivalSeatMayUse(item, actor.Id)) continue;
                if (!simulation.Items.IsAvailable(actor.Team, slot)) continue;
                if (!PlayerHasItemToBlock(item.AiBlockOnlyUsableItems)) continue;
                return slot;
            }
            return -1;
        }

        private bool PlayerHasItemToBlock(bool onlyUsable)
        {
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = PlayerItemAt(slot);
                if (item == null || item.PassiveAmulet) continue;
                if (!onlyUsable) return true;
                if (item.HasItemBlockEffect || !simulation.Items.IsAvailable(TeamId.Us, slot)) continue;
                if (item.HasHpRecoverEffect
                    && simulation.State.GetHp(TeamId.Us) >= simulation.State.MaxHp) continue;
                if (item.HasCartonStrikeEffect
                    && simulation.State.GetCarton(TeamId.Us).Count < item.ResolvedCartonCardsRequired) continue;
                return true;
            }
            return false;
        }

        private void TryAiItemBlock(SeatState actor)
        {
            int slot = AiItemBlockSlot(actor);
            if (slot < 0) return;
            ItemDefinition item = RivalItemAt(slot);
            List<MatchEvent> used = simulation.Apply(
                new UseItemCommand(
                    actor.Team,
                    slot,
                    item.ResolvedEffectKind,
                    item.ResolvedEffectDurationTurns,
                    0,
                    item.HasCooldown,
                    item.ResolvedCooldownKind,
                    item.ResolvedCooldownCount)
                    .WithActivatingSeat(actor.Id)
                    .WithBlockDuration(item.BlockDuration));
            if (used.Count == 0 || used.Exists(e => e.Kind == "IllegalCommand")) return;
            ReadEvents(used, deferFx: false);

            string text = TableFlipText(ItemBlockUsedText);
            if (!string.IsNullOrEmpty(text))
                feedback = text.Replace("{0}", actor.DisplayName).Replace("{1}", item.ResolvedDisplayName);
            RefreshItemSlotUseVisuals();
        }

        private void ResetItemBlock()
        {
            itemBlockSeat = null;
            itemBlockHeldOnScreen = false;
        }
    }
}
