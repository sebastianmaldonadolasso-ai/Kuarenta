using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Estado de cooldown / usos por equipo+slot (jugador y rivales).
    /// Por turno / mano / ronda / run: espera Cantidad de esa unidad.
    /// Por partida: hasta Cantidad usos en la pelea.
    /// </summary>
    public sealed class ItemCooldownBoard
    {
        private struct SlotState
        {
            public bool OnCooldown;
            public int Remaining;
            public ItemCooldownKind Kind;
            public bool Initialized;
        }

        private readonly Dictionary<string, SlotState> slots =
            new Dictionary<string, SlotState>(8);

        public void ResetAll()
        {
            slots.Clear();
        }

        public void ClearSlot(string teamKey, int slotIndex)
        {
            slots.Remove(ItemCooldownMath.SlotKey(teamKey, slotIndex));
        }

        public bool IsAvailable(string teamKey, int slotIndex)
        {
            string key = ItemCooldownMath.SlotKey(teamKey, slotIndex);
            SlotState state;
            if (!slots.TryGetValue(key, out state))
                return true;
            if (!state.Initialized)
                return true;
            if (ItemCooldownMath.IsMatchUseBudget(state.Kind))
                return !state.OnCooldown && state.Remaining > 0;
            return !state.OnCooldown;
        }

        /// <summary>True si el ítem ya se usó y espera su cooldown (o agotó sus usos).</summary>
        public bool IsOnCooldown(string teamKey, int slotIndex)
        {
            SlotState state;
            if (!slots.TryGetValue(ItemCooldownMath.SlotKey(teamKey, slotIndex), out state)) return false;
            if (!state.Initialized) return false;
            if (ItemCooldownMath.IsMatchUseBudget(state.Kind))
                return state.OnCooldown || state.Remaining <= 0;
            return state.OnCooldown;
        }

        /// <summary>True si el último uso de ese slot arrancó una espera (no un presupuesto de usos).</summary>
        public bool HasTimedCooldown(string teamKey, int slotIndex)
        {
            SlotState state;
            return slots.TryGetValue(ItemCooldownMath.SlotKey(teamKey, slotIndex), out state)
                && state.Initialized && !ItemCooldownMath.IsMatchUseBudget(state.Kind);
        }

        public int GetRemaining(string teamKey, int slotIndex)
        {
            string key = ItemCooldownMath.SlotKey(teamKey, slotIndex);
            SlotState state;
            if (!slots.TryGetValue(key, out state) || !state.Initialized)
                return 0;
            return state.Remaining < 0 ? 0 : state.Remaining;
        }

        public bool TryBeginUse(
            string teamKey,
            int slotIndex,
            bool hasCooldown,
            ItemCooldownKind kind,
            int cooldownCount)
        {
            string key = ItemCooldownMath.SlotKey(teamKey, slotIndex);
            ItemCooldownKind resolvedKind = ItemCooldownMath.KindOnUse(hasCooldown, kind);
            int units = ItemCooldownMath.UnitsOnUse(hasCooldown, cooldownCount);

            if (ItemCooldownMath.IsMatchUseBudget(resolvedKind))
                return TryBeginPorPartidaUse(key, resolvedKind, units);

            if (!IsAvailable(teamKey, slotIndex)) return false;

            SlotState state;
            state.Initialized = true;
            state.OnCooldown = true;
            state.Remaining = units;
            state.Kind = resolvedKind;
            slots[key] = state;
            return true;
        }

        private bool TryBeginPorPartidaUse(string key, ItemCooldownKind kind, int totalUses)
        {
            SlotState state;
            if (!slots.TryGetValue(key, out state) || !state.Initialized
                || !ItemCooldownMath.IsMatchUseBudget(state.Kind))
            {
                state.Initialized = true;
                state.Kind = kind;
                state.Remaining = totalUses;
                state.OnCooldown = false;
            }

            if (state.OnCooldown || state.Remaining <= 0) return false;

            state.Remaining--;
            state.OnCooldown = state.Remaining <= 0;
            slots[key] = state;
            return true;
        }

        /// <summary>
        /// Inicio de turno del dueño: resta 1 a Por turno. El turno en que
        /// acaba de empezar el cooldown no se llama aquí otra vez.
        /// </summary>
        public void TickPorTurnoForTeam(string teamKey)
        {
            if (string.IsNullOrEmpty(teamKey) || slots.Count == 0) return;

            var keys = new List<string>(slots.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                if (!ItemCooldownMath.SlotKeyBelongsToTeam(key, teamKey)) continue;

                SlotState state = slots[key];
                if (!state.Initialized) continue;
                if (ItemMath.ClampCooldownKind(state.Kind) != ItemCooldownKind.PorTurno) continue;
                if (!state.OnCooldown) continue;

                state.Remaining--;
                if (state.Remaining <= 0)
                {
                    state.OnCooldown = false;
                    state.Remaining = 0;
                }

                slots[key] = state;
            }
        }

        public void TickMatchEvent(string eventKind)
        {
            if (string.IsNullOrEmpty(eventKind) || slots.Count == 0) return;

            var keys = new List<string>(slots.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                SlotState state = slots[key];
                if (!state.Initialized || !state.OnCooldown) continue;
                if (ItemCooldownMath.IsMatchUseBudget(state.Kind)) continue;
                if (ItemMath.ClampCooldownKind(state.Kind) == ItemCooldownKind.PorTurno) continue;
                if (!ItemCooldownMath.EventTicksKind(eventKind, state.Kind)) continue;

                state.Remaining--;
                if (state.Remaining <= 0)
                {
                    state.OnCooldown = false;
                    state.Remaining = 0;
                }

                slots[key] = state;
            }
        }
    }
}
