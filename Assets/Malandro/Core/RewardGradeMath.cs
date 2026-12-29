namespace Malandro.Core
{
    /// <summary>
    /// Calificación por vida restante al terminar la partida.
    /// 40 S, 30-39 A, 20-29 B, 10-19 C, 1-9 D, 0 F.
    /// </summary>
    public static class RewardGradeMath
    {
        public static char Grade(int remainingLife)
        {
            if (remainingLife >= 40) return 'S';
            if (remainingLife >= 30) return 'A';
            if (remainingLife >= 20) return 'B';
            if (remainingLife >= 10) return 'C';
            if (remainingLife >= 1) return 'D';
            return 'F';
        }

        public static int Sucres(char grade)
        {
            switch (grade)
            {
                case 'S': return 100;
                case 'A': return 50;
                case 'B': return 35;
                case 'C': return 25;
                case 'D': return 15;
                default: return 0;
            }
        }
    }
}
