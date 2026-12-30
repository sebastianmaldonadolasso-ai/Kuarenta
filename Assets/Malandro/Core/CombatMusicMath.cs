using System;

namespace Malandro.Core
{
    /// <summary>Reglas de la música de combate: elección de canción, mezcla y sincronía.</summary>
    public static class CombatMusicMath
    {
        public const int DefaultLowHealth = 10;
        /// <summary>Vida que fija el botón "Vida 10" del menú debug.</summary>
        public const int DebugHealth = 10;
        public const float DefaultCrossfadeSeconds = 1f;
        /// <summary>Desfase tolerado entre las dos versiones antes de realinearlas.</summary>
        public const double SyncToleranceSeconds = 0.04;

        /// <summary>Fija la vida del jugador sin terminar la partida.</summary>
        public static bool TrySetDebugHealth(MatchState state, int hp)
        {
            if (state == null || state.MatchOver) return false;
            state.Hp[(int)TeamId.Us] = Math.Max(1, Math.Min(hp, state.MaxHp));
            return true;
        }

        public static bool IsLowHealth(int hp, int threshold)
        {
            return hp <= threshold;
        }

        /// <summary>Elige un índice al azar sin repetir el anterior cuando hay más de uno.</summary>
        public static int PickTrack(int count, int previous, int random)
        {
            if (count <= 0) return -1;
            if (count == 1) return 0;
            int roll = random == int.MinValue ? 0 : Math.Abs(random);
            if (previous < 0 || previous >= count) return roll % count;
            int index = roll % (count - 1);
            return index >= previous ? index + 1 : index;
        }

        /// <summary>Avanza un valor 0..1 hacia su destino. Con 0 segundos el cambio es inmediato.</summary>
        public static float MoveTowards(float current, float target, float seconds, float deltaTime)
        {
            if (seconds <= 0f) return target;
            float step = (deltaTime > 0f ? deltaTime : 0f) / seconds;
            if (current < target) return Math.Min(target, current + step);
            return Math.Max(target, current - step);
        }

        /// <summary>
        /// Mezcla lineal: las dos versiones son la misma canción, así que el volumen
        /// total se mantiene parejo durante el cambio. mix 0 = normal, 1 = vida baja.
        /// </summary>
        public static void Gains(float mix, out float normal, out float low)
        {
            float m = mix < 0f ? 0f : mix > 1f ? 1f : mix;
            normal = 1f - m;
            low = m;
        }

        /// <summary>
        /// Posición en la que debe quedar la versión que sigue a la otra.
        /// Devuelve false si ya están alineadas o si la guía está en la cola sobrante
        /// de un archivo más largo (se realinea cuando vuelva a empezar).
        /// </summary>
        public static bool TryResync(double leader, double leaderLength, double follower, double followerLength,
            out double target)
        {
            target = leader;
            if (leaderLength <= 0 || followerLength <= 0) return false;
            if (leader >= followerLength) return false;

            double drift = Math.Abs(leader - follower);
            // Justo en el reinicio del loop una lectura puede caer antes y la otra después.
            double wrap = Math.Abs((leader - leaderLength) - follower);
            double wrapOther = Math.Abs(leader - (follower - followerLength));
            drift = Math.Min(drift, Math.Min(wrap, wrapOther));
            return drift > SyncToleranceSeconds;
        }
    }
}
