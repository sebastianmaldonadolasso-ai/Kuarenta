namespace Malandro.Core
{
    /// <summary>
    /// Paridad GM <c>obj_bk_mesa.activar_impacto_caida</c>:
    /// offset = intensidad × (timer/duration) × random[-1,1].
    /// Intensidades en px room 4K; en canvas 1080p usar × GmScale (0.5).
    /// </summary>
    public static class TableShakeMath
    {
        public const float IntensityCaidaGm = 14f;
        public const float DurationCaidaSec = 0.3f;
        public const float IntensitySuperCaidaGm = 28f;
        public const float DurationSuperCaidaSec = 0.45f;

        public static float IntensityFor(bool superCaida, float gmScale)
        {
            float s = gmScale > 0f ? gmScale : 0.5f;
            float gm = superCaida ? IntensitySuperCaidaGm : IntensityCaidaGm;
            return gm * s;
        }

        public static float DurationFor(bool superCaida)
        {
            return superCaida ? DurationSuperCaidaSec : DurationCaidaSec;
        }

        /// <summary>
        /// Fuerza actual (amplitud máx. del frame). GM: <c>shake_intensidad * (shake_timer / shake_duration)</c>.
        /// </summary>
        public static float CurrentForce(float intensity, float timer, float duration)
        {
            if (intensity <= 0f || duration <= 0f || timer <= 0f) return 0f;
            float t = timer;
            if (t > duration) t = duration;
            return intensity * (t / duration);
        }

        /// <summary><paramref name="unitNoise"/> en [-1,1] (p.ej. Random.Range(-1f,1f)).</summary>
        public static float AxisOffset(float force, float unitNoise)
        {
            return force * unitNoise;
        }

        /// <summary>
        /// Shake de mesa al jugador solo si el daño por caída/supercaída lo recibe el equipo Us
        /// (mensaje GM/Unity: "Nosotros pierde … por caída/supercaída").
        /// </summary>
        public static bool ShouldShakeForPlayerDamage(string damageMessage)
        {
            if (string.IsNullOrEmpty(damageMessage)) return false;
            if (damageMessage.IndexOf("Nosotros", System.StringComparison.Ordinal) < 0)
                return false;
            if (damageMessage.IndexOf("supercaída", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (damageMessage.IndexOf("caída", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }

        public static bool IsSuperCaidaDamage(string damageMessage)
        {
            if (string.IsNullOrEmpty(damageMessage)) return false;
            return damageMessage.IndexOf("supercaída", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
