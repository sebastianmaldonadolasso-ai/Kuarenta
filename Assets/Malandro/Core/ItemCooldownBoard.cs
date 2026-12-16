using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Estado de cooldown / usos por equipo+slot (jugador y rivales, misma lógica).
    /// PorTurno = Cantidad usos en toda la pelea; otros kinds = cooldown por evento.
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

        public bool IsAvailable(string teamKey, int slotIndex)
        {
            string key = ItemCooldownMath.SlotKey(teamKey, slotIndex);
            SlotState state;
            if (!slots.TryGetValue(key, out state) || !state.Initialized)
                return true;
            if (ItemCooldownMath.IsMatchUseBudget(state.Kind))
                return !state.OnCooldown && state.Remaining > 0;
            return !state.OnCooldown;
        }

        public int GetRemaining(string teamKey, int slotIndex)
        {
            string key = ItemCooldownMath.SlotKey(teamKey, slotIndex);
            SlotState state;
            if (!slots.TryGetValue(key, out state) || !state.Initialized)
                return 0;
            return state.Remaining < 0 ? 0 : state.Remaining;
        }

        /// <summary>
        /// Usa el ítem (sin efecto de match). PorTurno gasta 1 uso del presupuesto;
        /// otros kinds entran en cooldown hasta que el evento correspondiente recargue.
        /// </summary>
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
                return TryBeginMatchUseBudget(key, resolvedKind, units);

            if (!IsAvailable(teamKey, slotIndex)) return false;

            SlotState state;
            state.Initialized = true;
            state.OnCooldown = true;
            state.Remaining = units;
            state.Kind = resolvedKind;
            slots[key] = state;
            return true;
        }

        private bool TryBeginMatchUseBudget(string key, ItemCooldownKind kind, int totalUses)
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
            // Sin usos → oscurecido hasta fin de partida (ResetAll / MatchEnded).
            state.OnCooldown = state.Remaining <= 0;
            slots[key] = state;
            return true;
        }

        /// <summary>
        /// Avanza cooldowns de recarga (no PorTurno). MatchEnded no restaura PorTurno aquí —
        /// usá ResetAll al terminar / reiniciar la pelea.
        /// </summary>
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
