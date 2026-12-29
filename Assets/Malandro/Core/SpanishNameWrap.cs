using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Parte un nombre en español. Prefiere el espacio. Una palabra solo se corta entre sílabas.
    /// Un diptongo no se parte, salvo hiato marcado con tilde.
    /// </summary>
    public static class SpanishNameWrap
    {
        public static string Wrap(string text, float maxWidth, Func<string, float> measure)
        {
            if (string.IsNullOrEmpty(text) || measure == null || maxWidth <= 0f)
                return text ?? string.Empty;

            string[] words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return string.Empty;

            var lines = new List<string>();
            string current = string.Empty;
            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i];
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (measure(candidate) <= maxWidth)
                {
                    current = candidate;
                    continue;
                }

                if (current.Length > 0)
                {
                    lines.Add(current);
                    current = string.Empty;
                }

                if (measure(word) <= maxWidth)
                {
                    current = word;
                    continue;
                }

                List<string> pieces = BreakWord(word, maxWidth, measure);
                for (int p = 0; p < pieces.Count - 1; p++)
                    lines.Add(pieces[p]);
                current = pieces[pieces.Count - 1];
            }

            if (current.Length > 0)
                lines.Add(current);
            return string.Join("\n", lines.ToArray());
        }

        public static string[] Syllables(string word)
        {
            if (string.IsNullOrEmpty(word)) return new string[0];

            var nuclei = new List<int[]>();
            int i = 0;
            while (i < word.Length)
            {
                if (!IsVowelAt(word, i))
                {
                    i++;
                    continue;
                }

                int start = i;
                i++;
                while (i < word.Length && IsVowelAt(word, i) && JoinsNucleus(word, start, i))
                    i++;
                nuclei.Add(new[] { start, i });
            }

            if (nuclei.Count == 0) return new[] { word };

            var syllables = new List<string>();
            int cursor = 0;
            for (int n = 0; n < nuclei.Count; n++)
            {
                int nucleusStart = nuclei[n][0];
                int nucleusEnd = nuclei[n][1];
                int syllableEnd;
                if (n == nuclei.Count - 1)
                {
                    syllableEnd = word.Length;
                }
                else
                {
                    int nextStart = nuclei[n + 1][0];
                    int consonants = nextStart - nucleusEnd;
                    int keepWithNext = ConsonantsKeptWithNext(word, nucleusEnd, consonants);
                    syllableEnd = nextStart - keepWithNext;
                }

                if (syllableEnd < nucleusEnd) syllableEnd = nucleusEnd;
                if (syllableEnd < cursor) syllableEnd = cursor;
                syllables.Add(word.Substring(cursor, syllableEnd - cursor));
                cursor = syllableEnd;
            }

            if (cursor < word.Length && syllables.Count > 0)
                syllables[syllables.Count - 1] = syllables[syllables.Count - 1] + word.Substring(cursor);
            return syllables.ToArray();
        }

        private static List<string> BreakWord(string word, float maxWidth, Func<string, float> measure)
        {
            string[] syllables = Syllables(word);
            var pieces = new List<string>();
            string current = string.Empty;
            for (int i = 0; i < syllables.Length; i++)
            {
                string next = current + syllables[i];
                if (current.Length == 0 || measure(next) <= maxWidth)
                {
                    current = next;
                    continue;
                }

                pieces.Add(current);
                current = syllables[i];
            }

            if (current.Length > 0)
                pieces.Add(current);
            if (pieces.Count == 0)
                pieces.Add(word);
            return pieces;
        }

        private static bool JoinsNucleus(string word, int start, int index)
        {
            int length = index - start + 1;
            if (length == 2)
            {
                if (IsStrong(word[start]) && IsWeakUnaccented(word, start + 1) && index + 1 < word.Length
                    && IsVowelAt(word, index + 1) && IsStrong(word[index + 1]))
                    return false;
                return FormsDiphthong(word, start, start + 1);
            }

            if (length == 3)
                return IsWeakUnaccented(word, start) && IsStrong(word[start + 1]) && IsWeakUnaccented(word, start + 2);

            return false;
        }

        private static bool FormsDiphthong(string word, int a, int b)
        {
            char left = word[a];
            char right = word[b];
            if (IsStrong(left) && IsStrong(right)) return false;
            if (IsAccentedWeak(left) || IsAccentedWeak(right)) return false;
            return IsVowelChar(left) && IsVowelChar(right);
        }

        private static int ConsonantsKeptWithNext(string word, int start, int count)
        {
            if (count <= 0) return 0;
            if (count == 1) return 1;
            if (count == 2)
            {
                if (IsDigraph(word, start) || IsCluster(word, start)) return 2;
                if (IsRr(word, start)) return 1;
                return 1;
            }

            if (count == 3)
            {
                if (IsDigraph(word, start + 1) || IsCluster(word, start + 1)) return 2;
                return 1;
            }

            if (IsDigraph(word, start + 2) || IsCluster(word, start + 2)) return 2;
            return 2;
        }

        private static bool IsVowelAt(string word, int index)
        {
            char c = word[index];
            if (IsVowelChar(c)) return true;
            if (c != 'y' && c != 'Y') return false;
            bool nextVowel = index + 1 < word.Length && IsVowelChar(word[index + 1]);
            return !nextVowel;
        }

        private static bool IsVowelChar(char c)
        {
            switch (char.ToLowerInvariant(c))
            {
                case 'a':
                case 'e':
                case 'i':
                case 'o':
                case 'u':
                case 'á':
                case 'é':
                case 'í':
                case 'ó':
                case 'ú':
                case 'ü':
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsStrong(char c)
        {
            switch (char.ToLowerInvariant(c))
            {
                case 'a':
                case 'e':
                case 'o':
                case 'á':
                case 'é':
                case 'ó':
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsWeakUnaccented(string word, int index)
        {
            char c = word[index];
            if (c == 'y' || c == 'Y') return IsVowelAt(word, index);
            switch (char.ToLowerInvariant(c))
            {
                case 'i':
                case 'u':
                case 'ü':
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsAccentedWeak(char c)
        {
            return c == 'í' || c == 'ú' || c == 'Í' || c == 'Ú';
        }

        private static bool IsDigraph(string word, int index)
        {
            if (index + 1 >= word.Length) return false;
            string pair = word.Substring(index, 2).ToLowerInvariant();
            return pair == "ch" || pair == "ll";
        }

        private static bool IsRr(string word, int index)
        {
            if (index + 1 >= word.Length) return false;
            return char.ToLowerInvariant(word[index]) == 'r' && char.ToLowerInvariant(word[index + 1]) == 'r';
        }

        private static bool IsCluster(string word, int index)
        {
            if (index + 1 >= word.Length) return false;
            string pair = word.Substring(index, 2).ToLowerInvariant();
            switch (pair)
            {
                case "pr":
                case "pl":
                case "br":
                case "bl":
                case "fr":
                case "fl":
                case "tr":
                case "tl":
                case "dr":
                case "cr":
                case "cl":
                case "gr":
                case "gl":
                    return true;
                default:
                    return false;
            }
        }
    }
}
