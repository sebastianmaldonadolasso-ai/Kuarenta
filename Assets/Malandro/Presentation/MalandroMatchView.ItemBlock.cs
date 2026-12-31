using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>Bloqueo de ítems (Helado de Salcedo). Lo usan el rival y el jugador.</summary>
    public sealed partial class MalandroMatchView
    {
        [Header("Bloqueo de ítems")]
        [Tooltip("Segundos que espera el rival entre activar el bloqueo y lanzar su carta.")]
        [Range(0f, 5f)] public float RivalItemBlockDelaySec = 1f;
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
        [Tooltip("Aviso cuando bloqueás los ítems del rival. {0} = ítem.")]
        public LocalizedText4 PlayerItemBlockUsedText = new LocalizedText4
        {
            Spanish = "{0}: los ítems del rival están bloqueados.",
            English = "{0}: the rivals' items are blocked.",
            French = "{0} : les objets des rivaux sont bloqués.",
            Portuguese = "{0}: os itens dos rivais estão bloqueados."
        };
        [Tooltip("Aviso cuando el rival no tiene ítems o ya no juega en esta ronda.")]
        public LocalizedText4 ItemBlockUnavailableText = new LocalizedText4
        {
            Spanish = "No hay ítems rivales para bloquear ahora. El ítem no se gasta.",
            English = "No rival items to block right now. The item isn't used.",
            French = "Aucun objet rival à bloquer maintenant. L'objet n'est pas utilisé.",
            Portuguese = "Não há itens rivais para bloquear agora. O item não é gasto."
        };

        /// <summary>Aviso del bloqueo recién activado. Vuelve cuando aterriza la carta del rival.</summary>
        private string itemBlockNotice;
        /// <summary>La simulación ya soltó el bloqueo, pero la jugada que lo cierra sigue en pantalla.</summary>
        private bool itemBlockHeldOnScreen;
        /// <summary>Igual para el bloqueo sobre el rival. Dura hasta la entrega del turno.</summary>
        private bool rivalBlockHeldOnScreen;
        private int playerBlockingSlotHeld = -1;

        private bool TeamLooksBlocked(TeamId team)
        {
            return (team == TeamId.Us ? itemBlockHeldOnScreen : rivalBlockHeldOnScreen)
                || simulation.Items.IsTeamBlocked(team);
        }

        private ItemDefinition TeamItemAt(TeamId team, int slot)
        {
            return team == TeamId.Them ? RivalItemAt(slot) : PlayerItemAt(slot);
        }

        private bool ShowsItemBlock(ItemSlotView slot)
        {
            if (simulation == null || simulation.Items == null) return false;
            TeamId team = TeamForItemSlot(slot);
            if (!TeamLooksBlocked(team)) return false;
            return TeamItemAt(team, (int)ItemMath.ClampSlot(slot.SlotId)) != null;
        }

        /// <summary>El ítem que bloqueó se ve activo mientras dura su bloqueo.</summary>
        private bool ShowsBlocking(TeamId team, int slot)
        {
            if (simulation.Items.BlockingSlot(team) == slot) return true;
            return team == TeamId.Us && playerBlockingSlotHeld == slot;
        }

        private bool TeamHasItemToBlock(TeamId team)
        {
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = TeamItemAt(team, slot);
                if (item != null && !item.PassiveAmulet) return true;
            }
            return false;
        }

        private bool CanUseItemBlock(TeamId team)
        {
            return simulation.CanBlockItems(team)
                && TeamHasItemToBlock(team == TeamId.Us ? TeamId.Them : TeamId.Us);
        }

        private bool ItemBlockLooksUnavailable(TeamId team, ItemDefinition item)
        {
            return item != null && item.HasItemBlockEffect && !CanUseItemBlock(team);
        }

        /// <summary>Click en un ítem bloqueado o en el bloqueo del jugador. False = seguir con el flujo normal.</summary>
        private bool HandleItemBlockClick(ItemSlotView slot)
        {
            if (paused || resolving || ui == null || TeamForItemSlot(slot) != TeamId.Us) return false;
            if (simulation.Items.IsAwaitingTarget || !PlayerHasTurnForItems) return false;
            int index = (int)ItemMath.ClampSlot(slot.SlotId);
            ItemDefinition item = PlayerItemAt(index);
            if (item == null) return false;

            if (simulation.Items.IsTeamBlocked(TeamId.Us))
                feedback = TableFlipText(ItemBlockedClickText);
            else if (item.HasItemBlockEffect && simulation.Items.IsAvailable(TeamId.Us, index))
                UsePlayerItemBlock(item, index);
            else
                return false;
            RefreshUI();
            return true;
        }

        private void UsePlayerItemBlock(ItemDefinition item, int slot)
        {
            if (CanUseItemBlock(TeamId.Us) && UseItemBlock(item, TeamId.Us, slot, SeatId.Player))
            {
                string text = TableFlipText(PlayerItemBlockUsedText);
                feedback = string.IsNullOrEmpty(text)
                    ? item.ResolvedDisplayName + " activado."
                    : text.Replace("{0}", item.ResolvedDisplayName);
                history.Add(item.ResolvedDisplayName + " — usado.");
                while (history.Count > 40) history.RemoveAt(0);
            }
            else
                feedback = TableFlipText(ItemBlockUnavailableText);
            RefreshItemSlotUseVisuals();
        }

        private bool UseItemBlock(ItemDefinition item, TeamId team, int slot, SeatId seat)
        {
            List<MatchEvent> used = simulation.Apply(
                new UseItemCommand(
                    team,
                    slot,
                    item.ResolvedEffectKind,
                    item.ResolvedEffectDurationTurns,
                    0,
                    item.HasCooldown,
                    item.ResolvedCooldownKind,
                    item.ResolvedCooldownCount)
                    .WithActivatingSeat(seat));
            if (used.Count == 0 || used.Exists(e => e.Kind == "IllegalCommand")) return false;
            ReadEvents(used, deferFx: false);
            return true;
        }

        private void BeforeItemBlockPlay()
        {
            itemBlockHeldOnScreen = simulation.Items.IsTeamBlocked(TeamId.Us);
            rivalBlockHeldOnScreen = simulation.Items.IsTeamBlocked(TeamId.Them);
            playerBlockingSlotHeld = simulation.Items.BlockingSlot(TeamId.Us);
        }

        /// <summary>Devuelve true si la jugada cierra el turno.</summary>
        private bool AfterItemBlockPlay(List<MatchEvent> events)
        {
            bool played = false;
            for (int i = 0; i < events.Count; i++)
            {
                string kind = events[i].Kind;
                if (kind == "CardWentToTable" || kind == "CaptureStarted") played = true;
            }

            if (!played || simulation.State.MatchOver)
            {
                itemBlockHeldOnScreen = false;
                rivalBlockHeldOnScreen = false;
                playerBlockingSlotHeld = -1;
            }
            return played;
        }

        private void OnItemBlockPlayResolved()
        {
            itemBlockHeldOnScreen = false;
            OnCardBlockPlayResolved();
            if (string.IsNullOrEmpty(itemBlockNotice)) return;
            if (simulation != null && !simulation.State.MatchOver && simulation.Items.IsTeamBlocked(TeamId.Us))
                feedback = itemBlockNotice;
            itemBlockNotice = null;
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
                if (!simulation.Items.IsAvailable(TeamId.Us, slot)) continue;
                if (item.HasItemBlockEffect && !CanUseItemBlock(TeamId.Us)) continue;
                if (CardBlockLooksUnavailable(TeamId.Us, item)) continue;
                if ((item.HasHpRecoverEffect || CleanseWouldHeal(item, TeamId.Us))
                    && simulation.State.GetHp(TeamId.Us) >= simulation.State.MaxHp) continue;
                if (item.HasCartonStrikeEffect
                    && simulation.State.GetCarton(TeamId.Us).Count < item.ResolvedCartonCardsRequired) continue;
                return true;
            }
            return false;
        }

        /// <summary>El rival bloquea en su turno, antes de lanzar su carta.</summary>
        private bool TryAiItemBlock(SeatState actor)
        {
            int slot = AiItemBlockSlot(actor);
            if (slot < 0) return false;
            ItemDefinition item = RivalItemAt(slot);
            if (!UseItemBlock(item, actor.Team, slot, actor.Id)) return false;

            string text = TableFlipText(ItemBlockUsedText);
            if (!string.IsNullOrEmpty(text))
                feedback = text.Replace("{0}", actor.DisplayName).Replace("{1}", item.ResolvedDisplayName);
            itemBlockNotice = feedback;
            RefreshItemSlotUseVisuals();
            RefreshUI();
            return true;
        }

        private void ResetItemBlock()
        {
            itemBlockNotice = null;
            cardBlockNotice = null;
            itemBlockHeldOnScreen = false;
        }
    }
}
