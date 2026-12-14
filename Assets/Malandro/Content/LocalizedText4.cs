using System;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>Nombre/texto en 4 idiomas (EN/FR/ES/PT), editable en Inspector.</summary>
    [Serializable]
    public sealed class LocalizedText4
    {
        public string English;
        public string French;
        public string Spanish;
        public string Portuguese;

        public string ResolvePreferred(SystemLanguage lang)
        {
            switch (lang)
            {
                case SystemLanguage.French:
                    return FirstNonEmpty(French, Spanish, English, Portuguese);
                case SystemLanguage.Spanish:
                    return FirstNonEmpty(Spanish, English, French, Portuguese);
                case SystemLanguage.Portuguese:
                    return FirstNonEmpty(Portuguese, Spanish, English, French);
                default:
                    return FirstNonEmpty(English, Spanish, French, Portuguese);
            }
        }

        public string ResolveSpanishOrAny()
        {
            return FirstNonEmpty(Spanish, English, French, Portuguese);
        }

        private static string FirstNonEmpty(params string[] values)
        {
            if (values == null) return string.Empty;
            for (int i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(values[i]))
                    return values[i].Trim();
            }
            return string.Empty;
        }
    }
}
