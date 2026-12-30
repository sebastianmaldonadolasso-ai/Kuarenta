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
        [Tooltip("Texto que acompaña al mensaje de abajo mientras los rivales juegan a ciegas.")]
        public LocalizedText4 BlindRivalCueText = new LocalizedText4
        {
            Spanish = "Los rivales juegan a ciegas",
            English = "Rivals are playing blind",
            French = "Les rivaux jouent à l'aveugle",
            Portuguese = "Os rivais jogam às cegas"
        };
        [Tooltip("Texto que acompaña al mensaje de abajo mientras tu mesa está boca abajo.")]
        public LocalizedText4 FaceDownCueText = new LocalizedText4
        {
            Spanish = "Mesa boca abajo",
            English = "Table face down",
            French = "Table face cachée",
            Portuguese = "Mesa virada para baixo"
        };

        private ItemDefinition[] rivalLoadout;
        private readonly Dictionary<Guid, float> tableFlipT = new Dictionary<Guid, float>();
        private readonly Dictionary<Guid, float> tableFlipDelay = new Dictionary<Guid, float>();
        private readonly Dictionary<Guid, TwoFaceCardVisual> tableFlipViews =
            new Dictionary<Guid, TwoFaceCardVisual>();
        private readonly List<Guid> tableFlipIds = new List<Guid>();
        private readonly HashSet<Guid> tableFlipSkip = new HashSet<Guid>();
        private bool tableFlipTarget;
        private bool holdTableHidden;
        private bool holdTableCue;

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

        private bool TryAiTableFaceDown(SeatState current)
        {
            if (current == null || simulation == null || simulation.Items == null) return false;
            if (current.Team != TeamId.Them || rivalTeam == null) return false;
            if (!simulation.SeatPlaysAgainThisRound(SeatId.Player)) return false;

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (item == null || !item.HasTableFaceDownEffect) continue;
                if (!RivalSeatMayUse(item, current.Id)) continue;
                if (!simulation.Items.IsAvailable(current.Team, slot)) continue;
                if (simulation.State.Table.Count < item.AiMinTableCards) continue;

                List<MatchEvent> used = simulation.Apply(
                    new UseItemCommand(
                        current.Team,
                        slot,
                        item.ResolvedEffectKind,
                        item.ResolvedEffectDurationTurns,
                        item.ResolvedExtraCaidaDamage,
                        item.HasCooldown,
                        item.ResolvedCooldownKind,
                        item.ResolvedCooldownCount,
                        item.ResolvedCaidaMultiplier,
                        item.ResolvedEffectDurationUnit).WithActivatingSeat(current.Id));
                if (!simulation.Items.IsEffectActive(current.Team, slot)) continue;

                ReadEvents(used, deferFx: false);
                feedback = current.DisplayName + " usa " + item.ResolvedDisplayName + ".";
                RefreshUI();
                return true;
            }
            return false;
        }

        private bool TableShownFaceDown()
        {
            if (simulation == null || simulation.Items == null) return false;
            return holdTableHidden || simulation.Items.IsTableFaceDownFor(SeatId.Player);
        }

        private bool BlindRivalCueShown()
        {
            if (simulation == null || simulation.Items == null) return false;
            return holdTableCue || simulation.Items.IsTableFaceDownFor(TeamId.Them);
        }

        private string FeedbackWithTableCue()
        {
            LocalizedText4 cue = TableShownFaceDown() ? FaceDownCueText
                : BlindRivalCueShown() ? BlindRivalCueText : null;
            string text = cue != null ? cue.ResolveSpanishOrAny() : string.Empty;
            if (string.IsNullOrEmpty(text)) return feedback;
            return string.IsNullOrEmpty(feedback) ? text : "[" + text + "] " + feedback;
        }

        /// <summary>La mesa conserva su estado hasta que termina la animación de la jugada.</summary>
        private void HoldTableFlipDuringMotion(Dictionary<Guid, CardPose> before, bool hiddenBefore, bool cueBefore)
        {
            holdTableHidden = hiddenBefore;
            holdTableCue = cueBefore;
            if (!hiddenBefore || activeCardBack == null) return;
            // Si la mesa sigue oculta después de esta jugada, lo capturado tampoco se revela.
            if (!simulation.Items.IsTableFaceDownFor(SeatId.Player)) return;
            foreach (CardPose pose in before.Values)
                if (pose.GridIndex.HasValue) pose.Sprite = activeCardBack;
        }

        private void ReleaseTableFlipHold()
        {
            holdTableHidden = false;
            tableFlipSkip.Clear();
            holdTableCue = false;
        }

        private void ResetTableFlip()
        {
            ReleaseTableFlipHold();
            tableFlipT.Clear();
            tableFlipDelay.Clear();
            tableFlipTarget = false;
        }

        private void ApplyTableCardFlip(RectTransform root, Card card, float size, int order)
        {
            TwoFaceCardVisual view = root.GetComponent<TwoFaceCardVisual>();
            if (view == null || view.Front == null || view.Back == null) return;

            Sprite front = view.Front.sprite;
            Sprite back = activeCardBack != null ? activeCardBack : view.Back.sprite;
            if (view.BlindRivalCue != null)
            {
                bool cue = BlindRivalCueShown() && !TableShownFaceDown() && front != null;
                view.BlindRivalCue.sprite = front;
                view.BlindRivalCue.rectTransform.sizeDelta = new Vector2(size, size);
                view.BlindRivalCue.gameObject.SetActive(cue);
            }
            if (back == null) return;

            view.Back.sprite = back;
            view.Back.rectTransform.sizeDelta = new Vector2(size, size);

            SyncTableFlipTarget();
            float t;
            if (!tableFlipT.TryGetValue(card.Id, out t))
            {
                // Una carta recién llegada solo gira si la mesa va a seguir oculta.
                if (!simulation.Items.IsTableFaceDownFor(SeatId.Player) && holdTableHidden)
                    tableFlipSkip.Add(card.Id);
                t = 0f;
            }
            tableFlipT[card.Id] = t;
            if (!Mathf.Approximately(t, FlipTargetFor(card.Id)) && !tableFlipDelay.ContainsKey(card.Id))
                tableFlipDelay[card.Id] = order * view.FlipStaggerSec;
            tableFlipViews[card.Id] = view;
            view.SetFlipT(t);
        }

        private void SyncTableFlipTarget()
        {
            bool target = TableShownFaceDown();
            if (target == tableFlipTarget) return;
            tableFlipTarget = target;
            tableFlipDelay.Clear();
        }

        private float FlipTargetFor(Guid id)
        {
            return TableShownFaceDown() && !tableFlipSkip.Contains(id) ? 1f : 0f;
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

        private void TickTableFlip()
        {
            if (paused || tableFlipViews.Count == 0) return;
            SyncTableFlipTarget();
            tableFlipIds.Clear();
            tableFlipIds.AddRange(tableFlipViews.Keys);
            for (int i = 0; i < tableFlipIds.Count; i++)
            {
                Guid id = tableFlipIds[i];
                TwoFaceCardVisual view = tableFlipViews[id];
                float t;
                if (view == null || !tableFlipT.TryGetValue(id, out t)) continue;
                float target = FlipTargetFor(id);
                if (Mathf.Approximately(t, target)) continue;

                float delay;
                if (tableFlipDelay.TryGetValue(id, out delay) && delay > 0f)
                {
                    tableFlipDelay[id] = delay - Time.deltaTime;
                    continue;
                }
                t = CardFlipMath.AdvanceToward(t, target > 0.5f, view.FlipDurationSec, Time.deltaTime);
                tableFlipT[id] = t;
                view.SetFlipT(t);
            }
        }
    }
}
