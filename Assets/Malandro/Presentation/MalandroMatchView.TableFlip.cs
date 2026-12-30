using System;
using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>Ítems propios de rivales y mesa boca abajo (Anillo del abuelo).</summary>
    public sealed partial class MalandroMatchView
    {
        [Header("Mesa boca abajo")]
        [Tooltip("Texto que acompaña al mensaje de abajo mientras hay cartas ocultas para los rivales.")]
        public LocalizedText4 BlindRivalCueText = new LocalizedText4
        {
            Spanish = "Los rivales juegan a ciegas",
            English = "Rivals are playing blind",
            French = "Les rivaux jouent à l'aveugle",
            Portuguese = "Os rivais jogam às cegas"
        };
        [Tooltip("Texto que acompaña al mensaje de abajo mientras hay cartas boca abajo para vos.")]
        public LocalizedText4 FaceDownCueText = new LocalizedText4
        {
            Spanish = "Mesa boca abajo",
            English = "Table face down",
            French = "Table face cachée",
            Portuguese = "Mesa virada para baixo"
        };
        [Tooltip("Aviso cuando preparás el ítem antes de jugar tu carta.")]
        public LocalizedText4 TableFlipArmedText = new LocalizedText4
        {
            Spanish = "Jugá una carta: la mesa se voltea después. Otro click en el ítem cancela.",
            English = "Play a card: the table flips right after. Click the item again to cancel.",
            French = "Joue une carte : la table se retourne juste après. Reclique sur l'objet pour annuler.",
            Portuguese = "Jogue uma carta: a mesa vira logo depois. Clique no item de novo para cancelar."
        };
        [Tooltip("Aviso cuando no hay nada que voltear.")]
        public LocalizedText4 TableFlipUnavailableText = new LocalizedText4
        {
            Spanish = "No hay cartas para voltear ahora. El ítem no se gasta.",
            English = "No cards to flip right now. The item isn't used.",
            French = "Aucune carte à retourner maintenant. L'objet n'est pas utilisé.",
            Portuguese = "Não há cartas para virar agora. O item não é gasto."
        };
        [Tooltip("Segundos mínimos, desde que termina tu jugada, en los que todavía podés usar el ítem antes de que juegue el siguiente. Solo aplica si tenés el ítem listo. 0 = sin espera extra.")]
        [Min(0f)] public float TableFlipAfterPlaySec = 2f;
        [Tooltip("Solo para el rival. Segundos que espera después de que su carta queda en la mesa y antes de activar el ítem, para que el jugador pueda leerla. El turno no avanza durante la espera. 0 = sin espera.")]
        [Range(0f, 10f)] public float RivalTableFlipDelaySec = 2f;

        private ItemDefinition[] rivalLoadout;
        private readonly Dictionary<Guid, float> tableFlipT = new Dictionary<Guid, float>();
        private readonly Dictionary<Guid, float> tableFlipDelay = new Dictionary<Guid, float>();
        private readonly Dictionary<Guid, TwoFaceCardVisual> tableFlipViews =
            new Dictionary<Guid, TwoFaceCardVisual>();
        private readonly List<Guid> tableFlipIds = new List<Guid>();
        private readonly List<Guid> tableFlipPending = new List<Guid>();
        private readonly System.Random tableFlipRng = new System.Random();

        /// <summary>Slot del jugador preparado para usarse después de su jugada. -1 = ninguno.</summary>
        private int armedTableFlipSlot = -1;
        /// <summary>Asiento cuya jugada se está animando.</summary>
        private SeatId? tableFlipPlaySeat;
        private bool tableFlipWindowOpen;
        private float tableFlipWindowLeft;
        /// <summary>Rival que va a usar el ítem cuando termine su espera.</summary>
        private SeatId? rivalTableFlipSeat;
        private float rivalTableFlipLeft;

        private ItemDefinition RivalItemAt(int slot)
        {
            if (rivalLoadout == null || slot < 0 || slot >= rivalLoadout.Length) return null;
            return rivalLoadout[slot];
        }

        /// <summary>Un ítem propio de un personaje rival solo lo usa ese personaje.</summary>
        private bool RivalSeatMayUse(ItemDefinition item, SeatId seat)
        {
            TeamSlot owner;
            if (rivalTeam == null || !rivalTeam.TryRivalItemOwner(item, out owner)) return true;
            return MatchCastMath.SlotForSeat(seat) == owner;
        }

        private ItemDefinition PlayerItemAt(int slot)
        {
            ItemSlotView view = ui == null ? null : slot == 0 ? ui.ItemSlot0 : ui.ItemSlot1;
            if (view == null) return null;
            if (view.LastAppliedItem != null) return view.LastAppliedItem;
            if (view.PlayMatchOverride != null) return view.PlayMatchOverride;
            TeamDefinition owner = view.ResolveOwnerTeam();
            return owner != null ? owner.GetItemSlot(view.SlotId) : null;
        }

        private bool PlayerTableFlipReady(int slot)
        {
            ItemDefinition item = PlayerItemAt(slot);
            return item != null && item.HasTableFaceDownEffect
                && simulation.Items.IsAvailable(TeamId.Us, slot);
        }

        private bool TableFlipArmed(TeamId team, int slot)
        {
            return team == TeamId.Us && armedTableFlipSlot == slot;
        }

        private bool TableFlipArmedForHand(Guid cardId)
        {
            return armedTableFlipSlot >= 0 && !tableFlipPlaySeat.HasValue && simulation != null
                && simulation.CanPlay(SeatId.Player, cardId);
        }

        private bool UseTableFlip(ItemDefinition item, TeamId team, int slot, SeatId seat)
        {
            List<MatchEvent> used = simulation.Apply(
                new UseItemCommand(
                    team,
                    slot,
                    item.ResolvedEffectKind,
                    item.ResolvedEffectDurationTurns,
                    item.ResolvedExtraCaidaDamage,
                    item.HasCooldown,
                    item.ResolvedCooldownKind,
                    item.ResolvedCooldownCount,
                    item.ResolvedCaidaMultiplier,
                    item.ResolvedEffectDurationUnit).WithActivatingSeat(seat));
            if (used.Count == 0 || used.Exists(e => e.Kind == "IllegalCommand")) return false;
            ReadEvents(used, deferFx: false);
            return true;
        }

        private void UsePlayerTableFlip(int slot)
        {
            armedTableFlipSlot = -1;
            tableFlipWindowLeft = 0f;
            ItemDefinition item = PlayerItemAt(slot);
            if (item != null && UseTableFlip(item, TeamId.Us, slot, SeatId.Player))
            {
                feedback = item.ResolvedDisplayName + " activado.";
                history.Add(item.ResolvedDisplayName + " — usado.");
                while (history.Count > 40) history.RemoveAt(0);
                tableFlipWindowOpen = false;
            }
            else
                feedback = TableFlipText(TableFlipUnavailableText);
            RefreshItemSlotUseVisuals();
        }

        /// <summary>Slot que la IA rival usaría después de jugar su carta. -1 = ninguno.</summary>
        private int AiTableFaceDownSlot(SeatState actor)
        {
            if (actor == null || actor.Team != TeamId.Them || rivalTeam == null) return -1;
            if (simulation.Items.IsAwaitingTarget) return -1;
            if (!simulation.SeatPlaysAgainThisRound(SeatId.Player)) return -1;
            int flippable = simulation.CountFlippableCards(actor.Team);
            if (flippable == 0) return -1;

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (item == null || !item.HasTableFaceDownEffect) continue;
                if (!RivalSeatMayUse(item, actor.Id)) continue;
                if (!simulation.Items.IsAvailable(actor.Team, slot)) continue;
                if (simulation.State.Table.Count < item.AiMinTableCards) continue;
                return slot;
            }
            return -1;
        }

        private void TryAiTableFaceDown(SeatState actor)
        {
            int slot = AiTableFaceDownSlot(actor);
            if (slot < 0) return;
            ItemDefinition item = RivalItemAt(slot);
            if (UseTableFlip(item, actor.Team, slot, actor.Id))
                feedback = actor.DisplayName + " usa " + item.ResolvedDisplayName + ".";
        }

        /// <summary>Si el rival va a usar el ítem, deja ver la mesa un momento antes de voltearla.</summary>
        private void BeginAiTableFaceDown(SeatState actor)
        {
            if (AiTableFaceDownSlot(actor) < 0) return;
            if (RivalTableFlipDelaySec <= 0f)
            {
                TryAiTableFaceDown(actor);
                return;
            }
            rivalTableFlipSeat = actor.Id;
            rivalTableFlipLeft = RivalTableFlipDelaySec;
        }

        /// <summary>True mientras el rival espera. La pausa entre turnos queda congelada.</summary>
        private bool HoldTurnForRivalTableFlip(float dt)
        {
            if (!rivalTableFlipSeat.HasValue) return false;
            resolvingElapsedSec = 0f;
            if (paused) return true;
            rivalTableFlipLeft -= dt;
            if (rivalTableFlipLeft > 0f) return true;
            FinishRivalTableFlipWait();
            RefreshUI();
            return true;
        }

        private void FinishRivalTableFlipWait()
        {
            if (!rivalTableFlipSeat.HasValue) return;
            SeatId seat = rivalTableFlipSeat.Value;
            rivalTableFlipSeat = null;
            rivalTableFlipLeft = 0f;
            TryAiTableFaceDown(simulation.State.GetSeat(seat));
        }

        /// <summary>Click del jugador en el ítem. False = seguir con el flujo normal de ítems.</summary>
        private bool HandleTableFlipClick(ItemSlotView slot)
        {
            if (paused || ui == null || TeamForItemSlot(slot) != TeamId.Us) return false;
            if (simulation.Items.IsAwaitingTarget) return false;
            int index = (int)ItemMath.ClampSlot(slot.SlotId);
            if (!PlayerTableFlipReady(index)) return false;

            if (tableFlipPlaySeat == SeatId.Player)
            {
                // La carta todavía está en el aire: se usa al terminar la jugada.
                armedTableFlipSlot = armedTableFlipSlot == index ? -1 : index;
                RefreshItemSlotUseVisuals();
                return true;
            }
            if (tableFlipWindowOpen && simulation.JustPlayed(SeatId.Player))
            {
                UsePlayerTableFlip(index);
                RefreshUI();
                return true;
            }
            if (resolving || simulation.State.CurrentSeat != SeatId.Player) return false;

            if (armedTableFlipSlot == index)
            {
                armedTableFlipSlot = -1;
                feedback = PlayerItemAt(index).ResolvedDisplayName + " cancelado.";
            }
            else if (!simulation.TeamPlaysAgainThisRound(TeamId.Them))
                feedback = TableFlipText(TableFlipUnavailableText);
            else
            {
                armedTableFlipSlot = index;
                feedback = TableFlipText(TableFlipArmedText);
            }
            RefreshItemSlotUseVisuals();
            RefreshUI();
            return true;
        }

        /// <summary>Antes de aplicar la jugada: lo capturado espera boca abajo hasta que lo recogen.</summary>
        private void BeforeTableFlipPlay(Dictionary<Guid, CardPose> before)
        {
            tableFlipWindowOpen = false;
            tableFlipWindowLeft = 0f;
            tableFlipPlaySeat = null;
            if (activeCardBack == null) return;
            foreach (CardPose pose in before.Values)
            {
                if (!pose.GridIndex.HasValue || !simulation.Items.IsFaceDownFor(pose.Id, TeamId.Us)) continue;
                pose.HiddenFace = pose.Sprite;
                pose.Sprite = activeCardBack;
            }
        }

        private void AfterTableFlipPlay(SeatId actor, List<MatchEvent> events)
        {
            if (simulation.State.MatchOver)
            {
                armedTableFlipSlot = -1;
                return;
            }
            for (int i = 0; i < events.Count; i++)
            {
                string kind = events[i].Kind;
                if (kind == "CardWentToTable" || kind == "CaptureStarted")
                {
                    tableFlipPlaySeat = actor;
                    return;
                }
            }
        }

        /// <summary>La jugada terminó de animarse: momento de voltear la mesa.</summary>
        private void OnTableFlipPlayResolved()
        {
            if (!tableFlipPlaySeat.HasValue) return;
            SeatId actor = tableFlipPlaySeat.Value;
            tableFlipPlaySeat = null;
            if (simulation.State.MatchOver) return;

            if (actor != SeatId.Player)
            {
                BeginAiTableFaceDown(simulation.State.GetSeat(actor));
                return;
            }
            if (armedTableFlipSlot >= 0)
            {
                UsePlayerTableFlip(armedTableFlipSlot);
                return;
            }
            if (simulation.State.CurrentSeat == SeatId.Player || !simulation.JustPlayed(actor)) return;
            if (simulation.CountFlippableCards(TeamId.Us) == 0) return;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                if (!PlayerTableFlipReady(slot)) continue;
                tableFlipWindowOpen = true;
                tableFlipWindowLeft = TableFlipAfterPlaySec;
                return;
            }
        }

        private static void RevealCapturedCard(CardPose pose, CardFlightLayer.Flight flight)
        {
            if (pose.HiddenFace == null || flight == null || flight.TwoFace == null) return;
            flight.TwoFace.SetSprites(pose.HiddenFace, pose.Sprite);
        }

        private static string TableFlipText(LocalizedText4 text)
        {
            return text != null ? text.ResolveSpanishOrAny() : string.Empty;
        }

        private string FeedbackWithTableCue()
        {
            if (simulation == null || simulation.Items == null) return feedback;
            LocalizedText4 cue = simulation.Items.HasFaceDownFor(TeamId.Us) ? FaceDownCueText
                : simulation.Items.HasFaceDownFor(TeamId.Them) ? BlindRivalCueText : null;
            string text = TableFlipText(cue);
            if (string.IsNullOrEmpty(text)) return feedback;
            return string.IsNullOrEmpty(feedback) ? text : "[" + text + "] " + feedback;
        }

        private void ResetTableFlip()
        {
            tableFlipT.Clear();
            tableFlipDelay.Clear();
            armedTableFlipSlot = -1;
            tableFlipPlaySeat = null;
            tableFlipWindowOpen = false;
            tableFlipWindowLeft = 0f;
            rivalTableFlipSeat = null;
            rivalTableFlipLeft = 0f;
        }

        private void ApplyTableCardFlip(RectTransform root, Card card, float size)
        {
            TwoFaceCardVisual view = root.GetComponent<TwoFaceCardVisual>();
            if (view == null || view.Front == null || view.Back == null) return;

            Sprite front = view.Front.sprite;
            Sprite back = activeCardBack != null ? activeCardBack : view.Back.sprite;
            if (view.BlindRivalCue != null)
            {
                bool cue = front != null
                    && simulation.Items.IsFaceDownFor(card.Id, TeamId.Them)
                    && !simulation.Items.IsFaceDownFor(card.Id, TeamId.Us);
                view.BlindRivalCue.sprite = front;
                view.BlindRivalCue.rectTransform.sizeDelta = new Vector2(size, size);
                view.BlindRivalCue.gameObject.SetActive(cue);
            }
            if (back == null) return;

            view.Back.sprite = back;
            view.Back.rectTransform.sizeDelta = new Vector2(size, size);

            float t;
            if (!tableFlipT.TryGetValue(card.Id, out t))
            {
                t = 0f;
                tableFlipT[card.Id] = t;
            }
            tableFlipViews[card.Id] = view;
            view.SetFlipT(t);
        }

        private float FlipTargetFor(Guid id)
        {
            float t;
            if (simulation.State.MatchOver && tableFlipT.TryGetValue(id, out t)) return t >= 0.5f ? 1f : 0f;
            return simulation.Items.IsFaceDownFor(id, TeamId.Us) ? 1f : 0f;
        }

        private bool TableFlipRunning()
        {
            foreach (KeyValuePair<Guid, TwoFaceCardVisual> pair in tableFlipViews)
            {
                float t;
                if (pair.Value != null && tableFlipT.TryGetValue(pair.Key, out t)
                    && !Mathf.Approximately(t, FlipTargetFor(pair.Key)))
                    return true;
            }
            return false;
        }

        /// <summary>Reparte los arranques entre las cartas que van a girar ahora.</summary>
        private void ScheduleTableFlipDelays()
        {
            tableFlipPending.Clear();
            for (int i = 0; i < tableFlipIds.Count; i++)
            {
                Guid id = tableFlipIds[i];
                float t;
                if (tableFlipViews[id] == null || tableFlipDelay.ContainsKey(id)) continue;
                if (tableFlipT.TryGetValue(id, out t) && !Mathf.Approximately(t, FlipTargetFor(id)))
                    tableFlipPending.Add(id);
            }
            if (tableFlipPending.Count == 0) return;

            TwoFaceCardVisual settings = tableFlipViews[tableFlipPending[0]];
            float[] delays = settings.ResolvedFlipDurationSec <= 0.0001f
                ? new float[tableFlipPending.Count]
                : CardFlipMath.StaggerDelays(
                    tableFlipPending.Count, settings.FlipStaggerSec, settings.FlipStaggerVariation,
                    settings.FlipStaggerMaxSec, tableFlipRng);
            for (int i = 0; i < delays.Length; i++)
                tableFlipDelay[tableFlipPending[i]] = delays[i];
        }

        private void TickTableFlip()
        {
            if (paused || simulation == null) return;
            if (tableFlipWindowLeft > 0f) tableFlipWindowLeft -= Time.deltaTime;
            if (tableFlipViews.Count == 0) return;
            tableFlipIds.Clear();
            tableFlipIds.AddRange(tableFlipViews.Keys);
            ScheduleTableFlipDelays();
            for (int i = 0; i < tableFlipIds.Count; i++)
            {
                Guid id = tableFlipIds[i];
                TwoFaceCardVisual view = tableFlipViews[id];
                float t;
                if (view == null || !tableFlipT.TryGetValue(id, out t)) continue;
                float target = FlipTargetFor(id);
                if (Mathf.Approximately(t, target)) continue;

                float dt = Time.deltaTime;
                float delay;
                if (tableFlipDelay.TryGetValue(id, out delay) && delay > 0f)
                {
                    tableFlipDelay[id] = Mathf.Max(0f, delay - dt);
                    if (delay >= dt) continue;
                    dt -= delay;
                }
                t = CardFlipMath.AdvanceToward(t, target > 0.5f, view.ResolvedFlipDurationSec, dt);
                tableFlipT[id] = t;
                view.SetFlipT(t);
            }
        }
    }
}
