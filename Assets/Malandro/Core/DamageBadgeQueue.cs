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
        public const float DefaultPoisonPauseSec = 0.3f;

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
    /// El veneno va al final: espera a que el daño anterior termine del todo y a una pausa.
    /// </summary>
    public sealed class DamageBadgeQueue
    {
        private struct Entry
        {
            public DamageBadgeKind Kind;
            public int Amount;
        }

        private const float LongAgo = float.MaxValue;

        private readonly List<Entry> waiting = new List<Entry>();
        private int waitingPoison;
        private float elapsed;
        private float duration;
        private float sinceEnd = LongAgo;
        private float sinceHitEnd = LongAgo;

        public bool Active { get; private set; }
        public DamageBadgeKind Kind { get; private set; }
        public int Amount { get; private set; }
        public int WaitingCount { get { return waiting.Count + (waitingPoison > 0 ? 1 : 0); } }
        public float Remaining { get { return Active ? Math.Max(0f, duration - elapsed) : 0f; } }

        /// <summary>Daño de veneno que todavía no se mostró.</summary>
        public int WaitingPoison { get { return waitingPoison; } }

        /// <summary>Segundos sin badge entre el fin del daño anterior y el veneno.</summary>
        public float PoisonPauseSec { get; set; } = DamageBadgeMath.DefaultPoisonPauseSec;

        /// <summary>Badge del otro equipo. El veneno también espera a sus golpes.</summary>
        public DamageBadgeQueue Other { get; set; }

        /// <summary>True mientras otro golpe viene en camino: el veneno lo espera.</summary>
        public bool HoldPoison { get; set; }

        private bool HasHit
        {
            get { return waiting.Count > 0 || (Active && Kind != DamageBadgeKind.Veneno); }
        }

        private bool PoisonReady
        {
            get
            {
                if (HoldPoison) return false;
                float pause = Math.Max(0f, PoisonPauseSec);
                if (sinceEnd < pause) return false;
                return Other == null || (!Other.HasHit && Other.sinceHitEnd >= pause);
            }
        }

        /// <summary>True si el badge pasa a mostrar un daño nuevo ahora mismo.</summary>
        public bool Push(DamageBadgeKind kind, int amount, float durationSec, float mergeWindowSec, float minVisibleSec)
        {
            if (amount <= 0) return false;
            bool merge = Active && waiting.Count == 0 && kind == Kind && elapsed <= mergeWindowSec;
            if (merge)
            {
                Show(kind, Amount + amount, durationSec);
                return true;
            }

            if (kind == DamageBadgeKind.Veneno)
            {
                if (!Active && waitingPoison == 0 && PoisonReady)
                {
                    Show(kind, amount, durationSec);
                    return true;
                }
                waitingPoison += amount;
                duration = Math.Max(0f, durationSec);
                return false;
            }

            if (!Active)
            {
                Show(kind, amount, durationSec);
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
            return Advance(minVisibleSec, dt);
        }

        public void Clear()
        {
            waiting.Clear();
            waitingPoison = 0;
            Active = false;
            Amount = 0;
            elapsed = 0f;
            sinceEnd = LongAgo;
            sinceHitEnd = LongAgo;
        }

        private bool Advance(float minVisibleSec, float dt = 0f)
        {
            if (sinceHitEnd < LongAgo) sinceHitEnd += dt;
            if (Active)
            {
                elapsed += dt;
                if (waiting.Count > 0)
                {
                    if (elapsed < Math.Min(Math.Max(0f, minVisibleSec), duration)) return false;
                    Entry next = waiting[0];
                    waiting.RemoveAt(0);
                    Show(next.Kind, next.Amount, duration);
                    return true;
                }

                if (elapsed < duration) return false;
                Active = false;
                Amount = 0;
                sinceEnd = elapsed - duration;
                if (Kind != DamageBadgeKind.Veneno) sinceHitEnd = sinceEnd;
                elapsed = 0f;
            }
            else if (sinceEnd < LongAgo)
            {
                sinceEnd += dt;
            }

            if (waitingPoison <= 0 || !PoisonReady) return false;
            int poison = waitingPoison;
            waitingPoison = 0;
            Show(DamageBadgeKind.Veneno, poison, duration);
            return true;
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
