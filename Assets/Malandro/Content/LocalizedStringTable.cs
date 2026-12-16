using System;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>Una cadena en un locale (en, pt, fr, es, u otro código).</summary>
    [Serializable]
    public sealed class LocalizedStringEntry
    {
        [Tooltip("Código de locale: en, pt, fr, es, o personalizado (de, ja, …).")]
        public string Locale = LocaleCodes.English;

        [TextArea(2, 10)]
        public string Text;
    }

    /// <summary>
    /// Tabla de strings multi-idioma. Defaults: en / pt / fr / es; se pueden añadir más.
    /// </summary>
    [Serializable]
    public sealed class LocalizedStringTable
    {
        public LocalizedStringEntry[] Entries;

        public static LocalizedStringTable CreateDefaultFour()
        {
            string[] codes = LocaleCodes.DefaultFour;
            var entries = new LocalizedStringEntry[codes.Length];
            for (int i = 0; i < codes.Length; i++)
            {
                entries[i] = new LocalizedStringEntry
                {
                    Locale = codes[i],
                    Text = string.Empty
                };
            }

            return new LocalizedStringTable { Entries = entries };
        }

        public void EnsureDefaultLocales()
        {
            if (Entries == null || Entries.Length == 0)
            {
                Entries = CreateDefaultFour().Entries;
                return;
            }

            string[] codes = LocaleCodes.DefaultFour;
            for (int c = 0; c < codes.Length; c++)
            {
                if (IndexOfLocale(codes[c]) >= 0) continue;
                Append(codes[c], string.Empty);
            }
        }

        public int IndexOfLocale(string locale)
        {
            if (Entries == null || string.IsNullOrWhiteSpace(locale)) return -1;
            string want = LocaleCodes.Normalize(locale);
            for (int i = 0; i < Entries.Length; i++)
            {
                LocalizedStringEntry e = Entries[i];
                if (e == null) continue;
                if (LocaleCodes.Normalize(e.Locale) == want)
                    return i;
            }

            return -1;
        }

        public void Append(string locale, string text)
        {
            string code = LocaleCodes.Normalize(locale);
            if (string.IsNullOrEmpty(code)) return;
            if (IndexOfLocale(code) >= 0) return;

            LocalizedStringEntry entry = new LocalizedStringEntry
            {
                Locale = code,
                Text = text ?? string.Empty
            };
            LocalizedStringEntry[] old = Entries;
            int n = old != null ? old.Length : 0;
            var next = new LocalizedStringEntry[n + 1];
            if (n > 0) Array.Copy(old, next, n);
            next[n] = entry;
            Entries = next;
        }

        public bool TryRemoveAt(int index)
        {
            if (Entries == null || index < 0 || index >= Entries.Length) return false;
            // No borrar si quedaría sin los 4 defaults y es un default — permitir quitar extras.
            string code = Entries[index] != null
                ? LocaleCodes.Normalize(Entries[index].Locale)
                : string.Empty;
            if (LocaleCodes.IsDefaultFour(code) && CountDefaultFourPresent() <= 4
                && Entries.Length <= 4)
            {
                // Mantener los 4 base; vaciar texto en vez de borrar.
                if (Entries[index] != null)
                    Entries[index].Text = string.Empty;
                return false;
            }

            var next = new LocalizedStringEntry[Entries.Length - 1];
            int w = 0;
            for (int i = 0; i < Entries.Length; i++)
            {
                if (i == index) continue;
                next[w++] = Entries[i];
            }

            Entries = next;
            return true;
        }

        private int CountDefaultFourPresent()
        {
            int n = 0;
            string[] codes = LocaleCodes.DefaultFour;
            for (int i = 0; i < codes.Length; i++)
            {
                if (IndexOfLocale(codes[i]) >= 0) n++;
            }

            return n;
        }

        public string GetText(string locale)
        {
            int i = IndexOfLocale(locale);
            if (i < 0 || Entries[i] == null) return string.Empty;
            return Entries[i].Text ?? string.Empty;
        }

        public string ResolvePreferred(string preferredLocale)
        {
            string preferred = GetText(preferredLocale);
            if (!string.IsNullOrWhiteSpace(preferred)) return preferred.Trim();

            string es = GetText(LocaleCodes.Spanish);
            if (!string.IsNullOrWhiteSpace(es)) return es.Trim();

            string en = GetText(LocaleCodes.English);
            if (!string.IsNullOrWhiteSpace(en)) return en.Trim();

            if (Entries == null) return string.Empty;
            for (int i = 0; i < Entries.Length; i++)
            {
                LocalizedStringEntry e = Entries[i];
                if (e == null || string.IsNullOrWhiteSpace(e.Text)) continue;
                return e.Text.Trim();
            }

            return string.Empty;
        }

        public string ResolveSpanishOrAny()
        {
            return ResolvePreferred(LocaleCodes.Spanish);
        }
    }
}
