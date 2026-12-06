namespace Malandro.Core
{
    /// <summary>
    /// Commit visual de HP: el sim puede restar ya; la UI muestra valores previos
    /// hasta la llegada al montón / fin de limpia (paridad GM).
    /// </summary>
    public static class HpVisualCommitMath
    {
        public static int ClampHp(int hp)
        {
            return hp < 0 ? 0 : hp;
        }

        public static int AfterDamage(int displayHp, int amount)
        {
            return ClampHp(displayHp - (amount > 0 ? amount : 0));
        }

        /// <summary>
        /// HP a mostrar: si hay lock, el valor bloqueado; si no, el del sim.
        /// </summary>
        public static int ResolveDisplay(bool locked, int lockedHp, int simHp)
        {
            return locked ? ClampHp(lockedHp) : ClampHp(simHp);
        }

        public static bool ShouldLockForDeferredDamage(bool hasKnockdownFx, bool hasLimpiaFx)
        {
            return hasKnockdownFx || hasLimpiaFx;
        }
    }
}
