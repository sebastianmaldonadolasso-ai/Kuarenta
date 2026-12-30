using System;
using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>Bloqueo de cartas de la mano (Rosa Eterna). Lo usan el rival y el jugador.</summary>
    public sealed partial class MalandroMatchView
    {
        [Header("Bloqueo de cartas")]
        // El oscurecido y la X se ajustan en el prefab HandCard.
        [Tooltip("Marcado = mientras dura el bloqueo se ve la mano del rival afectado boca abajo, con sus cartas bloqueadas marcadas.")]
        public bool ShowBlockedRivalHand = true;
        [Tooltip("Segundos que espera el rival entre bloquear tus cartas y lanzar la suya.")]
        [Range(0f, 5f)] public float RivalCardBlockDelaySec = 1f;
        [Tooltip("Aviso cuando el rival bloquea tus cartas. {0} = personaje, {1} = ítem, {2} = cantidad.")]
        public LocalizedText4 CardBlockUsedText = new LocalizedText4
        {
            Spanish = "{0} usa {1}: {2} de tus cartas están bloqueadas.",
            English = "{0} uses {1}: {2} of your cards are blocked.",
            French = "{0} utilise {1} : {2} de tes cartes sont bloquées.",
            Portuguese = "{0} usa {1}: {2} das suas cartas estão bloqueadas."
        };
        [Tooltip("Aviso cuando bloqueás cartas de un rival. {0} = rival, {1} = ítem, {2} = cantidad.")]
        public LocalizedText4 PlayerCardBlockUsedText = new LocalizedText4
        {
            Spanish = "{1}: {2} cartas de {0} están bloqueadas.",
            English = "{1}: {2} of {0}'s cards are blocked.",
            French = "{1} : {2} cartes de {0} sont bloquées.",
            Portuguese = "{1}: {2} cartas de {0} estão bloqueadas."
        };
        [Tooltip("Aviso cuando el bloqueo alcanza a los dos rivales. {0} = rival elegido, {1} = ítem, {2} = cantidad en el rival elegido, {3} = su compañero.")]
        public LocalizedText4 PlayerCardBlockSpreadText = new LocalizedText4
        {
            Spanish = "{1}: {0} y {3} tienen cartas bloqueadas.",
            English = "{1}: {0} and {3} have blocked cards.",
            French = "{1} : {0} et {3} ont des cartes bloquées.",
            Portuguese = "{1}: {0} e {3} têm cartas bloqueadas."
        };
        [Tooltip("Aviso al activar el ítem, mientras elegís rival. {0} = mínimo de cartas.")]
        public LocalizedText4 CardBlockChooseText = new LocalizedText4
        {
            Spanish = "Elegí un rival con {0} o más cartas para bloquearle.",
            English = "Choose a rival with {0} or more cards to block.",
            French = "Choisis un rival avec {0} cartes ou plus à bloquer.",
            Portuguese = "Escolha um rival com {0} ou mais cartas para bloquear."
        };
        [Tooltip("Aviso al hacer click en un personaje que no se puede bloquear. {0} = mínimo de cartas.")]
        public LocalizedText4 CardBlockInvalidTargetText = new LocalizedText4
        {
            Spanish = "Solo podés elegir un rival con {0} o más cartas libres.",
            English = "You can only choose a rival with {0} or more available cards.",
            French = "Tu ne peux choisir qu'un rival avec {0} cartes disponibles ou plus.",
            Portuguese = "Você só pode escolher um rival com {0} ou mais cartas disponíveis."
        };
        [Tooltip("Aviso cuando ningún rival tiene cartas suficientes. {0} = mínimo de cartas.")]
        public LocalizedText4 CardBlockUnavailableText = new LocalizedText4
        {
            Spanish = "Ningún rival tiene {0} cartas libres para bloquear. El ítem no se gasta.",
            English = "No rival has {0} cards available to block. The item isn't used.",
            French = "Aucun rival n'a {0} cartes disponibles à bloquer. L'objet n'est pas utilisé.",
            Portuguese = "Nenhum rival tem {0} cartas disponíveis para bloquear. O item não é gasto."
        };
        [Tooltip("Aviso al hacer click en una carta bloqueada.")]
        public LocalizedText4 CardBlockedClickText = new LocalizedText4
        {
            Spanish = "Esa carta está bloqueada este turno.",
            English = "That card is blocked this turn.",
            French = "Cette carte est bloquée ce tour-ci.",
            Portuguese = "Essa carta está bloqueada neste turno."
        };

        /// <summary>Aviso del bloqueo recién activado. Vuelve cuando aterriza la carta del rival.</summary>
        private string cardBlockNotice;

        private bool IsPlayerCardBlocked(Guid cardId)
        {
            return simulation != null && simulation.Items != null
                && simulation.Items.IsCardBlocked(SeatId.Player, cardId);
        }

        private float BlockedCardDarkening
        {
            get
            {
                HandCardView view = handCardPrefab != null ? handCardPrefab.GetComponent<HandCardView>() : null;
                return view != null ? view.BlockedDarkening : CardBlockMath.DefaultBlockedDarkening;
            }
        }

        /// <summary>Las cartas se atenúan oscureciendo toda la imagen, siempre con opacidad completa.</summary>
        private void ApplyHandCardShade(HandCardView view, HandCardVisual visual, bool offTurn)
        {
            visual.Blocked = IsPlayerCardBlocked(visual.CardId);
            if (view.BlockedMark != null) view.BlockedMark.SetActive(visual.Blocked);
            float k = CardBlockMath.Brightness(offTurn, view.OffTurnDarkening, visual.Blocked, view.BlockedDarkening);
            visual.HoldGlowColor = visual.Blocked ? new Color(k, k, k, 1f) : Color.white;
            if (visual.Image == null) return;
            Color c = visual.Image.color;
            visual.Image.color = new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        private void ShowBlockedCardNotice()
        {
            string text = TableFlipText(CardBlockedClickText);
            if (string.IsNullOrEmpty(text)) return;
            feedback = text;
            RefreshUI();
        }

        private bool CanUseCardBlock(TeamId team, ItemDefinition item)
        {
            SeatId target;
            return simulation.TryFindCardBlockTarget(team, item.ResolvedCardBlockCount, out target);
        }

        private bool CardBlockLooksUnavailable(TeamId team, ItemDefinition item)
        {
            return item != null && item.HasCardBlockEffect && !CanUseCardBlock(team, item);
        }

        private bool ShowsCardBlocking(TeamId team, int slot)
        {
            return simulation.Items.CardBlockingSlot(team) == slot;
        }

        private bool StartCardBlock(ItemDefinition item, TeamId team, int slot, SeatId seat)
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
                    .WithActivatingSeat(seat)
                    .WithCardBlockCount(item.ResolvedCardBlockCount));
            if (used.Count == 0 || used.Exists(e => e.Kind == "IllegalCommand")) return false;
            ReadEvents(used, deferFx: false);
            return true;
        }

        private string CardBlockUsedNotice(ItemDefinition item, TeamId team, SeatId seat, SeatId target)
        {
            bool mine = team == TeamId.Us;
            string name = item != null ? item.ResolvedDisplayName : string.Empty;
            string text = TableFlipText(mine ? PlayerCardBlockUsedText : CardBlockUsedText);
            if (string.IsNullOrEmpty(text)) return name + " activado.";
            return text
                .Replace("{0}", simulation.State.GetSeat(mine ? target : seat).DisplayName)
                .Replace("{1}", name)
                .Replace("{2}", simulation.Items.BlockedCardCount(target).ToString());
        }

        private static string CardBlockMinimumNotice(LocalizedText4 text, int count)
        {
            return (TableFlipText(text) ?? string.Empty)
                .Replace("{0}", CardBlockMath.MinHandCards(count).ToString());
        }

        private bool ChoosingCardBlockTarget
        {
            get { return simulation != null && simulation.Items != null && simulation.Items.IsAwaitingCardBlockTarget; }
        }

        /// <summary>
        /// Click del jugador en el ítem: abre la misma elección de asiento que el Licor de Serpiente.
        /// False = seguir con el flujo normal, que también cancela la elección.
        /// </summary>
        private bool HandleCardBlockClick(ItemSlotView slot)
        {
            if (paused || resolving || ui == null || TeamForItemSlot(slot) != TeamId.Us) return false;
            if (simulation.Items.IsAwaitingTarget || !PlayerHasTurnForItems) return false;
            int index = (int)ItemMath.ClampSlot(slot.SlotId);
            ItemDefinition item = PlayerItemAt(index);
            if (item == null || !item.HasCardBlockEffect) return false;
            if (!simulation.Items.IsAvailable(TeamId.Us, index)) return false;

            bool choosing = StartCardBlock(item, TeamId.Us, index, SeatId.Player) && ChoosingCardBlockTarget;
            feedback = CardBlockMinimumNotice(
                choosing ? CardBlockChooseText : CardBlockUnavailableText, item.ResolvedCardBlockCount);
            RefreshItemSlotUseVisuals();
            RefreshUI();
            return true;
        }

        /// <summary>Confirma el rival elegido. Un personaje no válido deja la elección abierta.</summary>
        private void ChooseCardBlockTarget(SeatId seat)
        {
            ItemDefinition item = PlayerItemAt(simulation.Items.PendingSlot);
            int count = simulation.PendingSeatUse.Command.CardBlockCount;
            SeatId teammate = MatchAmuletRuntime.TeammateOf(seat);
            bool teammateWasBlocked = simulation.Items.BlockedCardCount(teammate) > 0;
            List<MatchEvent> events = simulation.Apply(new ChooseItemTargetCommand(seat));
            if (events.Exists(e => e.Kind == "IllegalCommand"))
            {
                feedback = CardBlockMinimumNotice(CardBlockInvalidTargetText, count);
                RefreshUI();
                return;
            }

            ReadEvents(events, deferFx: false);
            feedback = CardBlockUsedNotice(item, TeamId.Us, SeatId.Player, seat);
            string spread = TableFlipText(PlayerCardBlockSpreadText);
            if (!teammateWasBlocked && simulation.Items.BlockedCardCount(teammate) > 0
                && !string.IsNullOrEmpty(spread))
                feedback = spread
                    .Replace("{0}", simulation.State.GetSeat(seat).DisplayName)
                    .Replace("{1}", item != null ? item.ResolvedDisplayName : string.Empty)
                    .Replace("{2}", simulation.Items.BlockedCardCount(seat).ToString())
                    .Replace("{3}", simulation.State.GetSeat(teammate).DisplayName);
            if (item != null)
            {
                history.Add(item.ResolvedDisplayName + " — usado.");
                while (history.Count > 40) history.RemoveAt(0);
            }
            RefreshItemSlotUseVisuals();
            RefreshUI();
        }

        /// <summary>El rival bloquea cartas del jugador en su turno, antes de lanzar.</summary>
        private bool TryAiCardBlock(SeatState actor)
        {
            if (actor == null || actor.Team != TeamId.Them || rivalTeam == null) return false;
            if (simulation.Items.IsAwaitingTarget) return false;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (item == null || !item.HasCardBlockEffect) continue;
                if (!RivalSeatMayUse(item, actor.Id)) continue;
                if (!simulation.Items.IsAvailable(actor.Team, slot)) continue;
                if (!StartCardBlock(item, actor.Team, slot, actor.Id)) continue;
                feedback = cardBlockNotice = CardBlockUsedNotice(item, actor.Team, actor.Id, SeatId.Player);
                RefreshItemSlotUseVisuals();
                RefreshUI();
                return true;
            }
            return false;
        }

        private void OnCardBlockPlayResolved()
        {
            if (string.IsNullOrEmpty(cardBlockNotice)) return;
            if (simulation != null && !simulation.State.MatchOver
                && simulation.Items.BlockedCardCount(SeatId.Player) > 0)
                feedback = cardBlockNotice;
            cardBlockNotice = null;
        }
    }
}
