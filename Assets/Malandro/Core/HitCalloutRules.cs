using System;

namespace Malandro.Core
{
    /// <summary>
    /// Textos y fusión de callouts HIT (paridad GM <c>registrarHitCallout</c> / i18n hit.*).
    /// </summary>
    public static class HitCalloutRules
    {
        public const string KindCaida = "caida";
        public const string KindCaidaHold = "caidaHold";
        public const string KindLimpia = "limpia";
        public const string KindCarton = "carton";
        public const string KindCartonPower = "poderCarton";
        public const string KindCaidaYLimpia = "caidaYlimpia";
        public const string KindCaidaHoldYLimpia = "caidaHoldYlimpia";
        public const string KindVeneno = "veneno";

        public const string LabelKey = "hit.label";
        public const string SublabelPrefix = "hit.sublabel.";

        /// <summary>GM: fusiona si el callout existente tiene timer ≥ duración − 6 frames.</summary>
        public static bool CanMerge(float existingTimerSec, float durationSec, float mergeWindowSec)
        {
            if (durationSec <= 0f || existingTimerSec <= 0f) return false;
            float window = mergeWindowSec > 0f ? mergeWindowSec : FramesToSec(6);
            return existingTimerSec >= durationSec - window;
        }

        public static string MergeSublabelKind(string existingKind, string incomingKind)
        {
            string a = NormalizeKind(existingKind);
            string b = NormalizeKind(incomingKind);
            bool hold = a == KindCaidaHold || b == KindCaidaHold
                        || a == KindCaidaHoldYLimpia || b == KindCaidaHoldYLimpia;
            bool caida = a == KindCaida || b == KindCaida || a == KindCaidaYLimpia || b == KindCaidaYLimpia
                         || hold;
            bool limpia = a == KindLimpia || b == KindLimpia
                          || a == KindCaidaYLimpia || b == KindCaidaYLimpia
                          || a == KindCaidaHoldYLimpia || b == KindCaidaHoldYLimpia;

            if (caida && limpia)
                return hold ? KindCaidaHoldYLimpia : KindCaidaYLimpia;
            return b;
        }

        public static string KindFromDamageReason(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return KindCaida;
            if (reason.IndexOf("supercaída", StringComparison.OrdinalIgnoreCase) >= 0
                || reason.IndexOf("supercaida", StringComparison.OrdinalIgnoreCase) >= 0)
                return KindCaidaHold;
            if (reason.IndexOf("limpia", StringComparison.OrdinalIgnoreCase) >= 0)
                return KindLimpia;
            if (reason.IndexOf("poder", StringComparison.OrdinalIgnoreCase) >= 0)
                return KindCartonPower;
            if (reason.IndexOf("cartón", StringComparison.OrdinalIgnoreCase) >= 0
                || reason.IndexOf("carton", StringComparison.OrdinalIgnoreCase) >= 0)
                return KindCarton;
            if (reason.IndexOf("caída", StringComparison.OrdinalIgnoreCase) >= 0
                || reason.IndexOf("caida", StringComparison.OrdinalIgnoreCase) >= 0)
                return KindCaida;
            if (reason.IndexOf("veneno", StringComparison.OrdinalIgnoreCase) >= 0)
                return KindVeneno;
            return KindCaida;
        }

        public static string SublabelKey(string kind)
        {
            return SublabelPrefix + NormalizeKind(kind);
        }

        /// <summary>Fallback ES-419 si i18n aún no tiene la clave.</summary>
        public static string DefaultSublabelEs(string kind)
        {
            switch (NormalizeKind(kind))
            {
                case KindCaidaHold: return "SUPER CAÍDA";
                case KindLimpia: return "LIMPIA";
                case KindCarton: return "CARTÓN";
                case KindCartonPower: return "PODER";
                case KindCaidaYLimpia: return "CAÍDA Y LIMPIA";
                case KindCaidaHoldYLimpia: return "SUPER CAÍDA Y LIMPIA";
                default: return "CAÍDA";
            }
        }

        public static string DefaultHitLabelEs()
        {
            return "HIT";
        }

        /// <summary>
        /// Breakdown Aurora/powerup bajo el callout (GM <c>hitFormatCaidaBreakdown</c>).
        /// Vacío si no hay extras.
        /// </summary>
        public static string FormatCaidaBreakdown(int baseDamage, int powerupBonus, int deckBonus)
        {
            if (powerupBonus <= 0 && deckBonus <= 0) return string.Empty;
            string s = baseDamage.ToString();
            if (powerupBonus > 0) s += " + " + powerupBonus;
            if (deckBonus > 0) s += " + " + deckBonus;
            return s;
        }

        public static bool TryParseDamageDealt(
            string message,
            out bool targetUs,
            out int amount,
            out string reason)
        {
            targetUs = false;
            amount = 0;
            reason = string.Empty;
            if (string.IsNullOrEmpty(message)) return false;

            targetUs = message.IndexOf("Nosotros", StringComparison.Ordinal) >= 0;
            if (!targetUs && message.IndexOf("Rivales", StringComparison.Ordinal) < 0)
                return false;

            const string marker = "pierde ";
            int i = message.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (i < 0) return false;
            i += marker.Length;
            int end = i;
            while (end < message.Length && char.IsDigit(message[end])) end++;
            if (end == i) return false;
            if (!int.TryParse(message.Substring(i, end - i), out amount) || amount <= 0)
                return false;

            const string por = " por ";
            int p = message.IndexOf(por, StringComparison.OrdinalIgnoreCase);
            if (p >= 0) reason = message.Substring(p + por.Length).Trim().TrimEnd('.');
            return true;
        }

        public static float FramesToSec(int frames, float fps = 60f)
        {
            if (frames <= 0 || fps <= 0f) return 0f;
            return frames / fps;
        }

        private static string NormalizeKind(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return KindCaida;
            if (kind.StartsWith(SublabelPrefix, StringComparison.Ordinal))
                return kind.Substring(SublabelPrefix.Length);
            return kind;
        }
    }
}
