namespace Malandro.Core
{
    /// <summary>
    /// Uso de ítems en partida: efecto de duración, luego cooldown.
    /// Bonus de caída se consulta por equipo (Us = jugador+compañero).
    /// </summary>
    public sealed class MatchItemRuntime
    {
        private struct EffectSlot
        {
            public bool Active;
            public int RemainingTurns;
            public int ExtraCaidaDamage;
            public int CaidaMultiplier;
            public bool HasCooldown;
            public ItemCooldownKind CooldownKind;
            public int CooldownCount;
            public SeatId ActivatingSeat;
        }

        private readonly ItemCooldownBoard cooldown = new ItemCooldownBoard();
        private readonly EffectSlot[] effects = new EffectSlot[ItemMath.SlotsPerTeam * 2];

        public void ResetAll()
        {
            cooldown.ResetAll();
            for (int i = 0; i < effects.Length; i++)
                effects[i] = default(EffectSlot);
        }

        public bool IsAvailable(TeamId team, int slotIndex)
        {
            int i = Index(team, slotIndex);
            if (effects[i].Active) return false;
            return cooldown.IsAvailable(ItemEffectMath.TeamKey(team), slotIndex);
        }

        public bool IsEffectActive(TeamId team, int slotIndex)
        {
            return effects[Index(team, slotIndex)].Active;
        }

        public int GetEffectRemainingTurns(TeamId team, int slotIndex)
        {
            EffectSlot e = effects[Index(team, slotIndex)];
            return e.Active ? e.RemainingTurns : 0;
        }

        public int GetCooldownRemaining(TeamId team, int slotIndex)
        {
            return cooldown.GetRemaining(ItemEffectMath.TeamKey(team), slotIndex);
        }

        /// <summary>Suma Y de todos los efectos CaidaBonus activos del equipo.</summary>
        public int CaidaBonusForTeam(TeamId team)
        {
            int sum = 0;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(team, slot)];
                if (!e.Active) continue;
                sum += ItemEffectMath.ClampExtraCaidaDamage(e.ExtraCaidaDamage);
            }

            return sum;
        }

        /// <summary>
        /// Bonos planos primero, luego cada multiplicador activo (≥2) en orden de slot.
        /// El orden de activación no cambia el resultado.
        /// </summary>
        public int ApplyCaidaItemModifiers(TeamId team, int knockdownDamage)
        {
            int damage = knockdownDamage + CaidaBonusForTeam(team);
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(team, slot)];
                if (!e.Active) continue;
                if (!ItemEffectMath.IsCaidaMultiplierActive(e.CaidaMultiplier)) continue;
                damage *= ItemEffectMath.ClampCaidaMultiplier(e.CaidaMultiplier);
            }

            return damage;
        }

        /// <summary>Producto de multiplicadores activos del equipo. 1 si ninguno.</summary>
        public int CaidaMultiplierProductForTeam(TeamId team)
        {
            int product = 1;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(team, slot)];
                if (!e.Active) continue;
                if (!ItemEffectMath.IsCaidaMultiplierActive(e.CaidaMultiplier)) continue;
                product *= ItemEffectMath.ClampCaidaMultiplier(e.CaidaMultiplier);
            }

            return product;
        }

        public bool TryUse(
            TeamId team,
            int slotIndex,
            ItemEffectKind effectKind,
            int durationTurns,
            int extraCaidaDamage,
            bool hasCooldown,
            ItemCooldownKind cooldownKind,
            int cooldownCount,
            SeatId activatingSeat,
            int caidaMultiplier = 0)
        {
            if (!ItemMath.IsValidSlotIndex(slotIndex)) return false;
            if (!IsAvailable(team, slotIndex)) return false;

            ItemEffectKind kind = ItemEffectMath.ClampKind(effectKind);
            if (kind == ItemEffectKind.CaidaBonus)
            {
                int i = Index(team, slotIndex);
                EffectSlot e;
                e.Active = true;
                e.RemainingTurns = ItemEffectMath.ClampDurationTurns(durationTurns);
                e.ExtraCaidaDamage = ItemEffectMath.ClampExtraCaidaDamage(extraCaidaDamage);
                e.CaidaMultiplier = ItemEffectMath.ClampCaidaMultiplier(caidaMultiplier);
                e.HasCooldown = hasCooldown;
                e.CooldownKind = cooldownKind;
                e.CooldownCount = cooldownCount;
                e.ActivatingSeat = activatingSeat;
                effects[i] = e;
                cooldown.LockForEffect(ItemEffectMath.TeamKey(team), slotIndex);
                return true;
            }

            // Sin efecto de duración: cooldown inmediato (comportamiento previo).
            return cooldown.TryBeginUse(
                ItemEffectMath.TeamKey(team),
                slotIndex,
                hasCooldown,
                cooldownKind,
                cooldownCount);
        }

        /// <summary>
        /// Inicio de turno del asiento activador: resta 1 a X. Al llegar a 0
        /// termina el efecto y recién ahí arranca el cooldown.
        /// El turno de activación cuenta, pero no se gasta al terminar ese
        /// asiento: la caída del compañero en el mismo ciclo sigue en ventana.
        /// </summary>
        public void OnActivatorTurnStarted(SeatId seat)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (!e.Active) continue;
                if (e.ActivatingSeat != seat) continue;
                e.RemainingTurns--;
                if (e.RemainingTurns > 0)
                {
                    effects[i] = e;
                    continue;
                }

                e.Active = false;
                e.RemainingTurns = 0;
                effects[i] = e;

                TeamId team = i < ItemMath.SlotsPerTeam ? TeamId.Us : TeamId.Them;
                int slot = i % ItemMath.SlotsPerTeam;
                cooldown.UnlockEffectAndBeginCooldown(
                    ItemEffectMath.TeamKey(team),
                    slot,
                    e.HasCooldown,
                    e.CooldownKind,
                    e.CooldownCount);
            }
        }

        public void OnMatchEvent(string eventKind, SeatId currentSeatAfterEvent)
        {
            if (eventKind == ItemCooldownMath.EventMatchEnded)
            {
                ResetAll();
                return;
            }

            if (eventKind == ItemCooldownMath.EventTurnStarted)
            {
                // Primero descuenta un Por turno ya en curso; después cierra X
                // y arranca cooldown nuevo (ese inicio no consume un turno de espera).
                if (ItemCooldownMath.SeatTicksPorTurnoForUsTeam(currentSeatAfterEvent))
                    cooldown.TickPorTurnoForTeam(ItemEffectMath.TeamKey(TeamId.Us));
                else if (ItemCooldownMath.SeatTicksPorTurnoForThemTeam(currentSeatAfterEvent))
                    cooldown.TickPorTurnoForTeam(ItemEffectMath.TeamKey(TeamId.Them));
                OnActivatorTurnStarted(currentSeatAfterEvent);
                return;
            }

            cooldown.TickMatchEvent(eventKind);
        }

        private static int Index(TeamId team, int slotIndex)
        {
            int slot = ItemMath.IsValidSlotIndex(slotIndex) ? slotIndex : 0;
            int teamOffset = team == TeamId.Them ? ItemMath.SlotsPerTeam : 0;
            return teamOffset + slot;
        }
    }
}
