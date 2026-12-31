using System.Collections.Generic;
using System;

namespace Malandro.Core
{
    /// <summary>Tipos de daño que muestra el badge −N. Cada uno tiene su color.</summary>
    public enum DamageBadgeKind
    {
        Caida = 0,
        Limpia = 1,
        Veneno = 2,
        SuperCaida = 3,
        Carton = 4,
        PoderCarton = 5
    }

    public static class DamageBadgeMath
    {
        public const float DefaultMinVisibleSec = 0.4f;

        public static DamageBadgeKind KindFrom(string hitKind)
        {
            switch (hitKind)
            {
                case HitCalloutRules.KindLimpia: return DamageBadgeKind.Limpia;
                case HitCalloutRules.KindVeneno: return DamageBadgeKind.Veneno;
                case HitCalloutRules.KindCaidaHold:
                case HitCalloutRules.KindCaidaHoldYLimpia: return DamageBadgeKind.SuperCaida;
                case HitCalloutRules.KindCarton: return DamageBadgeKind.Carton;
                case HitCalloutRules.KindCartonPower: return DamageBadgeKind.PoderCarton;
                default: return DamageBadgeKind.Caida;
            }
        }

        public static string DisplaySpanish(DamageBadgeKind kind)
        {
            switch (kind)
            {
                case DamageBadgeKind.Limpia: return "Daño limpia";
                case DamageBadgeKind.Veneno: return "Daño veneno";
                case DamageBadgeKind.SuperCaida: return "Daño supercaída";
                case DamageBadgeKind.Carton: return "Daño cartón";
                case DamageBadgeKind.PoderCarton: return "Daño poder de cartón";
                default: return "Daño caída";
            }
        }
    }

    /// <summary>
    /// Turnos de un único badge. Dos daños del mismo tipo casi juntos se suman;
    /// el resto espera en fila y se muestra uno tras otro, sin perder ninguno.
    /// </summary>
    public sealed class DamageBadgeQueue
    {
        private struct Entry
        {
            public DamageBadgeKind Kind;
            public int Amount;
        }

        private readonly List<Entry> waiting = new List<Entry>();
        private float elapsed;
        private float duration;

        public bool Active { get; private set; }
        public DamageBadgeKind Kind { get; private set; }
        public int Amount { get; private set; }
        public int WaitingCount { get { return waiting.Count; } }
        public float Remaining { get { return Active ? Math.Max(0f, duration - elapsed) : 0f; } }

        /// <summary>True si el badge pasa a mostrar un daño nuevo ahora mismo.</summary>
        public bool Push(DamageBadgeKind kind, int amount, float durationSec, float mergeWindowSec, float minVisibleSec)
        {
            if (amount <= 0) return false;
            if (!Active)
            {
                Show(kind, amount, durationSec);
                return true;
            }

            if (waiting.Count == 0 && kind == Kind && elapsed <= mergeWindowSec)
            {
                Amount += amount;
                Show(kind, Amount, durationSec);
                return true;
            }

            int last = waiting.Count - 1;
            if (last >= 0 && waiting[last].Kind == kind)
                waiting[last] = new Entry { Kind = kind, Amount = waiting[last].Amount + amount };
            else
                waiting.Add(new Entry { Kind = kind, Amount = amount });
            return Advance(minVisibleSec);
        }

        /// <summary>True si el badge pasa a mostrar el siguiente daño de la fila.</summary>
        public bool Tick(float dt, float minVisibleSec)
        {
            if (!Active) return false;
            elapsed += dt;
            return Advance(minVisibleSec);
        }

        public void Clear()
        {
            waiting.Clear();
            Active = false;
            Amount = 0;
            elapsed = 0f;
        }

        private bool Advance(float minVisibleSec)
        {
            if (waiting.Count > 0)
            {
                if (elapsed < Math.Min(Math.Max(0f, minVisibleSec), duration)) return false;
                Entry next = waiting[0];
                waiting.RemoveAt(0);
                Show(next.Kind, next.Amount, duration);
                return true;
            }

            if (elapsed >= duration) Clear();
            return false;
        }

        private void Show(DamageBadgeKind kind, int amount, float durationSec)
        {
            Active = true;
            Kind = kind;
            Amount = amount;
            elapsed = 0f;
            duration = Math.Max(0f, durationSec);
        }
    }
}
