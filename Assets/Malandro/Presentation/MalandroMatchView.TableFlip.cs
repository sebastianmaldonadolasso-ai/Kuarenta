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
        [Tooltip("Aviso cuando activás el ítem antes de lanzar tu carta.")]
        public LocalizedText4 FaceDownThrowText = new LocalizedText4
        {
            Spanish = "Mesa volteada. La carta que lances irá boca abajo.",
            English = "Table flipped. The card you play will go face down.",
            French = "Table retournée. La carte que tu joues ira face cachée.",
            Portuguese = "Mesa virada. A carta que você jogar irá virada para baixo."
        };
        [Tooltip("Aviso cuando no hay nada que voltear.")]
        public LocalizedText4 TableFlipUnavailableText = new LocalizedText4
        {
            Spanish = "No hay cartas para voltear ahora. El ítem no se gasta.",
            English = "No cards to flip right now. The item isn't used.",
            French = "Aucune carte à retourner maintenant. L'objet n'est pas utilisé.",
            Portuguese = "Não há cartas para virar agora. O item não é gasto."
        };
        [Tooltip("Solo para el jugador. Segundos que tarda en voltearse la carta lanzada después de activar el ítem. 0 = sale boca abajo desde el inicio.")]
        [Range(0f, 0.5f)] public float FaceDownThrowFlipSec = 0.15f;
        [Tooltip("Solo para el rival. Segundos que espera después de que su carta queda en la mesa y antes de activar el ítem, para que el jugador pueda leerla. El turno no avanza durante la espera. 0 = sin espera.")]
        [Range(0f, 10f)] public float RivalTableFlipDelaySec = 2f;
        [Tooltip("Solo para el rival. Marcado = si el jugador ya volteó la mesa en esta ronda, el rival no usa su propio ítem de volteo hasta la ronda siguiente. Así todas las cartas posteriores caen boca arriba.")]
        public bool RivalSkipsFlipAfterPlayer = true;

        private ItemDefinition[] rivalLoadout;
        private readonly Dictionary<Guid, float> tableFlipT = new Dictionary<Guid, float>();
        private readonly Dictionary<Guid, float> tableFlipDelay = new Dictionary<Guid, float>();
        private readonly Dictionary<Guid, TwoFaceCardVisual> tableFlipViews =
            new Dictionary<Guid, TwoFaceCardVisual>();
        private readonly List<Guid> tableFlipIds = new List<Guid>();
        private readonly List<Guid> tableFlipPending = new List<Guid>();
        private readonly System.Random tableFlipRng = new System.Random();

        /// <summary>Asiento cuya jugada se está animando.</summary>
        private SeatId? tableFlipPlaySeat;
        /// <summary>Carta del jugador que va a salir boca abajo en esta jugada.</summary>
        private bool faceDownThrowPending;
        private Guid? faceDownThrowCard;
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

        private bool AwaitsFaceDownThrow(TeamId team, int slot)
        {
            return team == TeamId.Us && simulation.Items.AwaitsFaceDownThrow(slot);
        }

        /// <summary>Ítem que debe verse apagado porque ahora no se puede voltear la mesa.</summary>
        private ItemDefinition BlockedTableFlipItem(TeamId team, int slot)
        {
            ItemDefinition item = TeamItemAt(team, slot);
            if (item == null || !item.HasTableFaceDownEffect) return null;
            if (team == TeamId.Them)
            {
                // El rival voltea después de lanzar: la mesa todavía puede cambiar en su turno.
                bool spent = (RivalSkipsFlipAfterPlayer && simulation.Items.PlayerFlippedThisRound)
                    || !simulation.SeatPlaysAgainThisRound(SeatId.Player);
                return spent ? item : null;
            }
            return simulation.CanFlipTableBeforeThrow(item.PlayerMinTableCards) ? null : item;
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
                    item.ResolvedEffectDurationUnit)
                    .WithActivatingSeat(seat)
                    .WithMinTableCards(item.PlayerMinTableCards));
            if (used.Count == 0 || used.Exists(e => e.Kind == "IllegalCommand")) return false;
            ReadEvents(used, deferFx: false);
            return true;
        }

        private void UsePlayerTableFlip(int slot)
        {
            ItemDefinition item = PlayerItemAt(slot);
            if (item != null && UseTableFlip(item, TeamId.Us, slot, SeatId.Player))
            {
                feedback = TableFlipText(FaceDownThrowText);
                if (string.IsNullOrEmpty(feedback)) feedback = item.ResolvedDisplayName + " activado.";
                history.Add(item.ResolvedDisplayName + " — usado.");
                while (history.Count > 40) history.RemoveAt(0);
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
            if (RivalSkipsFlipAfterPlayer && simulation.Items.PlayerFlippedThisRound) return -1;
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
            if (!UseTableFlip(item, actor.Team, slot, actor.Id)) return;
            // La simulación ya pasó el turno: el uso pertenece al que sigue en pantalla.
            HoldItemUseAfterPlay(actor.Team, slot);
            feedback = actor.DisplayName + " usa " + item.ResolvedDisplayName + ".";
            MarkRivalItemUsed(slot);
            RefreshItemSlotUseVisuals();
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

            // Solo antes de lanzar, en el turno del jugador.
            if (resolving || !PlayerHasTurnForItems) return false;
            UsePlayerTableFlip(index);
            RefreshUI();
            return true;
        }

        /// <summary>Antes de aplicar la jugada: lo capturado espera boca abajo hasta que lo recogen.</summary>
        private void BeforeTableFlipPlay(Dictionary<Guid, CardPose> before)
        {
            tableFlipPlaySeat = null;
            faceDownThrowPending = simulation.Items.NextThrowFaceDown;
            faceDownThrowCard = null;
            if (activeCardBack == null) return;
            foreach (CardPose pose in before.Values)
            {
                if (!pose.GridIndex.HasValue || !ShowsFaceDown(pose.Id)) continue;
                pose.HiddenFace = pose.Sprite;
                pose.Sprite = activeCardBack;
            }
        }

        private void AfterTableFlipPlay(SeatId actor, List<MatchEvent> events, Dictionary<Guid, CardPose> before)
        {
            if (faceDownThrowPending && !simulation.Items.NextThrowFaceDown && actor == SeatId.Player)
                MarkFaceDownThrow(before);
            faceDownThrowPending = false;
            if (simulation.State.MatchOver) return;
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

        /// <summary>La carta lanzada llega boca abajo. Si captura, se descubre al impactar.</summary>
        private void MarkFaceDownThrow(Dictionary<Guid, CardPose> before)
        {
            Card landed = FindPlayedToTableCard(before);
            if (landed != null)
            {
                faceDownThrowCard = landed.Id;
                tableFlipT[landed.Id] = 1f;
                return;
            }

            List<Card> carton = simulation.State.GetCarton(TeamId.Us);
            for (int i = carton.Count - 1; i >= 0; i--)
            {
                CardPose pose;
                if (!before.TryGetValue(carton[i].Id, out pose) || pose.GridIndex.HasValue) continue;
                faceDownThrowCard = pose.Id;
                pose.HiddenFace = pose.Sprite;
                return;
            }
        }

        private void ThrowFaceDownIfArmed(Guid cardId, CardFlightLayer.Flight flight)
        {
            if (!faceDownThrowCard.HasValue || faceDownThrowCard.Value != cardId || flightLayer == null) return;
            flightLayer.ThrowFaceDown(flight, FaceDownThrowFlipSec, activeCardBack);
        }

        /// <summary>La jugada terminó de animarse: momento en que el rival voltea la mesa.</summary>
        private void OnTableFlipPlayResolved()
        {
            if (!tableFlipPlaySeat.HasValue) return;
            SeatId actor = tableFlipPlaySeat.Value;
            tableFlipPlaySeat = null;
            if (simulation.State.MatchOver) return;

            if (actor != SeatId.Player)
                BeginAiTableFaceDown(simulation.State.GetSeat(actor));
        }

        private void RevealCapturedCard(CardPose pose, CardFlightLayer.Flight flight)
        {
            if (pose.HiddenFace == null || flight == null || flight.TwoFace == null) return;
            if (faceDownThrowCard.HasValue && faceDownThrowCard.Value == pose.Id)
            {
                flight.FlipActive = false;
                flight.FlipT = 0f;
                flight.TwoFace.SetSprites(pose.HiddenFace, activeCardBack);
                flight.TwoFace.SetFlipT(0f);
                return;
            }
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
            tableFlipPlaySeat = null;
            faceDownThrowPending = false;
            faceDownThrowCard = null;
            rivalTableFlipSeat = null;
            rivalTableFlipLeft = 0f;
        }

        private void ApplyTableCardFlip(RectTransform root, Card card, float size, bool selected)
        {
            TwoFaceCardVisual view = root.GetComponent<TwoFaceCardVisual>();
            if (view == null || view.Front == null || view.Back == null) return;

            Sprite back = activeCardBack != null ? activeCardBack : view.Back.sprite;
            if (back == null) return;

            view.Back.sprite = back;
            view.Back.rectTransform.sizeDelta = new Vector2(size, size);
            if (selected)
            {
                // La opción de captura elegida también se marca sobre el dorso.
                UnityEngine.UI.Outline outline = view.Back.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = pressOptions[chooseIndex].IsKnockdown ? Red : Gold;
                outline.effectDistance = new Vector2(4, 4);
            }

            float t;
            if (!tableFlipT.TryGetValue(card.Id, out t))
            {
                t = 0f;
                tableFlipT[card.Id] = t;
            }
            tableFlipViews[card.Id] = view;
            view.SetFlipT(t);
        }

        /// <summary>Se ven boca abajo las cartas que volteó el rival y las que volteó el jugador.</summary>
        private bool ShowsFaceDown(Guid id)
        {
            return simulation.Items.IsFaceDownFor(id, TeamId.Us) || simulation.Items.IsFaceDownFor(id, TeamId.Them);
        }

        private float FlipTargetFor(Guid id)
        {
            float t;
            if ((simulation.State.MatchOver || endedRoundTable != null) && tableFlipT.TryGetValue(id, out t))
                return t >= 0.5f ? 1f : 0f;
            return ShowsFaceDown(id) ? 1f : 0f;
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
