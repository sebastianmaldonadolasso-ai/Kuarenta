using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Estado de cooldown por equipo+slot (jugador y rivales, misma lógica).
    /// </summary>
    public sealed class ItemCooldownBoard
    {
        private struct SlotState
        {
            public bool OnCooldown;
            public int Remaining;
            public ItemCooldownKind Kind;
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
            if (!slots.TryGetValue(key, out state)) return true;
            return !state.OnCooldown;
        }

        public int GetRemaining(string teamKey, int slotIndex)
        {
            string key = ItemCooldownMath.SlotKey(teamKey, slotIndex);
            SlotState state;
            if (!slots.TryGetValue(key, out state) || !state.OnCooldown) return 0;
            return state.Remaining < 0 ? 0 : state.Remaining;
        }

        /// <summary>
        /// Marca el slot en cooldown tras un «uso» (sin efecto de match).
        /// </summary>
        public bool TryBeginUse(
            string teamKey,
            int slotIndex,
            bool hasCooldown,
            ItemCooldownKind kind,
            int cooldownCount)
        {
            if (!IsAvailable(teamKey, slotIndex)) return false;

            string key = ItemCooldownMath.SlotKey(teamKey, slotIndex);
            SlotState state;
            state.OnCooldown = true;
            state.Remaining = ItemCooldownMath.UnitsOnUse(hasCooldown, cooldownCount);
            state.Kind = ItemCooldownMath.KindOnUse(hasCooldown, kind);
            slots[key] = state;
            return true;
        }

        /// <summary>
        /// Avanza cooldowns cuyo ItemCooldownKind responde a este MatchEvent.Kind.
        /// </summary>
        public void TickMatchEvent(string eventKind)
        {
            if (string.IsNullOrEmpty(eventKind) || slots.Count == 0) return;

            // Copiar claves: podemos mutar el diccionario.
            var keys = new List<string>(slots.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                SlotState state = slots[key];
                if (!state.OnCooldown) continue;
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
