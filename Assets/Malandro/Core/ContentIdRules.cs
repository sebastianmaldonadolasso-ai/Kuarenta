using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>Reglas puras de ID de ficha (sin UnityEngine).</summary>
    public static class ContentIdRules
    {
        public static string NormalizeId(string id, string fallbackName)
        {
            if (!string.IsNullOrWhiteSpace(id))
                return id.Trim();
            if (!string.IsNullOrWhiteSpace(fallbackName))
                return fallbackName.Trim();
            return string.Empty;
        }

        public static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id);
        }

        /// <summary>Devuelve IDs que aparecen más de una vez (comparación ordinal ignore-case).</summary>
        public static List<string> FindDuplicateIds(IList<string> ids)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dupes = new List<string>();
            var reported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ids == null) return dupes;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                if (!IsValidId(id)) continue;
                if (!seen.Add(id))
                {
                    if (reported.Add(id))
                        dupes.Add(id);
                }
            }
            return dupes;
        }
    }
}
