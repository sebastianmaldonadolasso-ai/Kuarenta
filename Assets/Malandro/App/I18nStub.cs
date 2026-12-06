using System.Collections.Generic;

namespace Malandro.App
{
    /// <summary>
    /// Fase A stub i18n: tablas mínimas es-419 (+ claves EN de respaldo).
    /// Sustituir después por Unity Localization / CSV completos.
    /// </summary>
    public static class I18nStub
    {
        private static readonly Dictionary<string, string> Es419 = new Dictionary<string, string>
        {
            { "match.title", "MALANDRO" },
            { "match.subtitle", "CAÍDA  ·  2 CONTRA 2" },
            { "match.team.us", "NOSOTROS" },
            { "match.team.them", "RIVALES" },
            { "match.table", "MESA" },
            { "match.your_hand", "TU MANO" },
            { "match.hold", "HOLD" },
            { "match.hold_ready", "HOLD LISTO" },
            { "hold.preview.throw", "LANZAR" },
            { "hold.preview.hold", "MANTENER" },
            { "match.pause", "PAUSA" },
            { "match.resume", "CONTINUAR" },
            { "match.new_game", "NUEVA PARTIDA" },
            { "match.history", "HISTORIAL" },
            { "gameplay.debugPanel", "Panel de historial" },
            { "gameplay.debugPanel.on", "Historial: ON" },
            { "gameplay.debugPanel.off", "Historial: OFF" },
            { "common.on", "ON" },
            { "common.off", "OFF" },
            { "match.carton", "Cartón: {0} cartas" },
            { "match.round", "RONDA {0}   ·   REPARTO {1} / 2" },
            { "match.feedback.select", "Clic en una carta para jugarla. Mantén pulsado si hay varias capturas. Clic derecho = hold." },
            { "match.feedback.paused", "Partida en pausa. Escape para continuar." },
            { "match.turn", "TURNO: {0}" },
            { "match.victory", "¡Victoria!" },
            { "match.defeat", "Derrota." },
            { "hit.label", "HIT" },
            { "hit.sublabel.caida", "CAÍDA" },
            { "hit.sublabel.caidaHold", "SUPER CAÍDA" },
            { "hit.sublabel.limpia", "LIMPIA" },
            { "hit.sublabel.carton", "CARTÓN" },
            { "hit.sublabel.caidaYlimpia", "CAÍDA Y LIMPIA" },
            { "hit.sublabel.caidaHoldYlimpia", "SUPER CAÍDA Y LIMPIA" },
        };

        public static string Language
        {
            get { return SettingsStore.Current.Locale.Language; }
        }

        public static string T(string key)
        {
            string value;
            if (Es419.TryGetValue(key, out value)) return value;
            return key;
        }

        public static string Tf(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }
    }
}
