namespace Malandro.Core
{
    /// <summary>Rareza visual del ítem (1 gris → 4 dorado).</summary>
    public enum ItemTier
    {
        Gris = 1,
        Azul = 2,
        Morado = 3,
        Dorado = 4
    }

    /// <summary>
    /// Tipo del ítem. Una sola opción: None, Consumable, Cooldown o Special.
    /// </summary>
    public enum ItemTypeFlags
    {
        None = 0,
        Consumable = 1 << 0,
        Cooldown = 1 << 1,
        Special = 1 << 2
    }

    /// <summary>
    /// Unidad de cooldown. Cantidad pertenece a la Unidad.
    /// PorTurno espera Cantidad turnos del dueño. PorPartida = usos en la pelea.
    /// Mismo asset para jugador y rivales al equipar.
    /// </summary>
    public enum ItemCooldownKind
    {
        PorMano = 0,
        /// <summary>Tras usar, espera Cantidad turnos del dueño.</summary>
        PorTurno = 1,
        PorRonda = 2,
        /// <summary>Usos totales durante la partida (Cantidad).</summary>
        PorPartida = 3,
        PorRun = 4
    }

    /// <summary>Situaciones de arte del ítem (extensible vía CustomKey).</summary>
    public enum ItemArtSituation
    {
        Icon = 0,
        Codex = 1,
        TeamSelect = 2,
        Versus = 3,
        VersusPopup = 4,
        Match = 5,
        MapReward = 6,
        Reward = 7
    }

    /// <summary>Códigos de locale para textos de ítem (códex, etc.).</summary>
    public static class LocaleCodes
    {
        public const string English = "en";
        public const string Portuguese = "pt";
        public const string French = "fr";
        public const string Spanish = "es";

        /// <summary>Orden de pestañas por defecto en Inspector.</summary>
        public static readonly string[] DefaultFour =
        {
            English, Portuguese, French, Spanish
        };

        public static string Normalize(string locale)
        {
            if (string.IsNullOrWhiteSpace(locale)) return string.Empty;
            return locale.Trim().ToLowerInvariant();
        }

        public static bool IsDefaultFour(string locale)
        {
            string n = Normalize(locale);
            return n == English || n == Portuguese || n == French || n == Spanish;
        }

        public static string DisplayLabel(string locale)
        {
            switch (Normalize(locale))
            {
                case English: return "English";
                case Portuguese: return "Portuguese";
                case French: return "French";
                case Spanish: return "Spanish";
                default:
                    return string.IsNullOrEmpty(locale) ? "?" : locale.Trim().ToUpperInvariant();
            }
        }
    }

    /// <summary>Look del icono Powerup: normal, efecto activo, o cooldown.</summary>
    public enum ItemHudIconState
    {
        Available = 0,
        EffectActive = 1,
        Cooldown = 2
    }

    /// <summary>Índice de slot de ítem por equipo (siempre 2 en fase 1).</summary>
    public enum ItemSlotId
    {
        Slot0 = 0,
        Slot1 = 1
    }

    /// <summary>Reglas puras de ítems (sin UnityEngine).</summary>
    public static class ItemMath
    {
        public const int SlotsPerTeam = 2;
        public const int MinTier = (int)ItemTier.Gris;
        public const int MaxTier = (int)ItemTier.Dorado;

        /// <summary>Lado del cuadrado de máscara del Powerup. Mismo tamaño para todo ítem.</summary>
        public const float DefaultSquareMaskSize = 228.736f;
        public const float MinSquareMaskSize = 8f;
        public const float MaxSquareMaskSize = 1024f;

        public static int ClampTier(int tier)
        {
            if (tier < MinTier) return MinTier;
            if (tier > MaxTier) return MaxTier;
            return tier;
        }

        public static ItemTier ClampTier(ItemTier tier)
        {
            return (ItemTier)ClampTier((int)tier);
        }

        public static bool IsValidSlotIndex(int index)
        {
            return index >= 0 && index < SlotsPerTeam;
        }

        public static ItemSlotId ClampSlot(ItemSlotId slot)
        {
            int i = (int)slot;
            if (i < 0) return ItemSlotId.Slot0;
            if (i >= SlotsPerTeam) return ItemSlotId.Slot1;
            return slot;
        }

        public static bool HasType(ItemTypeFlags flags, ItemTypeFlags flag)
        {
            if (flag == ItemTypeFlags.None) return ClampTypeFlags(flags) == ItemTypeFlags.None;
            return ClampTypeFlags(flags) == flag;
        }

        /// <summary>
        /// Deja un solo tipo. Si un asset viejo trae Consumable y Cooldown juntos,
        /// queda Cooldown: ese bit es el que usa el runtime para usos y espera.
        /// </summary>
        public static ItemTypeFlags ClampTypeFlags(ItemTypeFlags flags)
        {
            int bits = (int)flags;
            bool consumable = (bits & (int)ItemTypeFlags.Consumable) != 0;
            bool cooldown = (bits & (int)ItemTypeFlags.Cooldown) != 0;
            bool special = (bits & (int)ItemTypeFlags.Special) != 0;
            if (cooldown) return ItemTypeFlags.Cooldown;
            if (consumable) return ItemTypeFlags.Consumable;
            if (special) return ItemTypeFlags.Special;
            return ItemTypeFlags.None;
        }

        /// <summary>
        /// Consumable y Cooldown usan Unidad y Cantidad (Por partida, Por run, etc.).
        /// None y Special no muestran ese bloque.
        /// </summary>
        public static bool UsesCooldownSettings(ItemTypeFlags flags)
        {
            ItemTypeFlags type = ClampTypeFlags(flags);
            return type == ItemTypeFlags.Consumable || type == ItemTypeFlags.Cooldown;
        }

        public const int MinCooldownCount = 0;
        public const int MaxCooldownCount = 999;
        public const int DefaultCooldownCount = 1;

        public static int ClampCooldownCount(int count)
        {
            if (count < MinCooldownCount) return MinCooldownCount;
            if (count > MaxCooldownCount) return MaxCooldownCount;
            return count;
        }

        public static ItemCooldownKind ClampCooldownKind(ItemCooldownKind kind)
        {
            int i = (int)kind;
            if (i < (int)ItemCooldownKind.PorMano) return ItemCooldownKind.PorMano;
            if (i > (int)ItemCooldownKind.PorRun) return ItemCooldownKind.PorRun;
            return kind;
        }

        public static string CooldownKindDisplaySpanish(ItemCooldownKind kind)
        {
            switch (ClampCooldownKind(kind))
            {
                case ItemCooldownKind.PorMano: return "Por mano";
                case ItemCooldownKind.PorTurno: return "Por turno";
                case ItemCooldownKind.PorRonda: return "Por ronda";
                case ItemCooldownKind.PorPartida: return "Por partida";
                case ItemCooldownKind.PorRun: return "Por run";
                default: return "Por mano";
            }
        }

        public static string TypeFlagDisplaySpanish(ItemTypeFlags flag)
        {
            switch (ClampTypeFlags(flag))
            {
                case ItemTypeFlags.Consumable: return "Consumable";
                case ItemTypeFlags.Cooldown: return "Cooldown";
                case ItemTypeFlags.Special: return "Special";
                default: return "None";
            }
        }

        public static string SituationKey(ItemArtSituation situation)
        {
            return situation.ToString();
        }

        public static string TierDisplayNameSpanish(ItemTier tier)
        {
            switch (ClampTier(tier))
            {
                case ItemTier.Gris: return "Gris";
                case ItemTier.Azul: return "Azul";
                case ItemTier.Morado: return "Morado";
                case ItemTier.Dorado: return "Dorado";
                default: return "Gris";
            }
        }

        /// <summary>
        /// Nombre de archivo en Assets/Items/base (sin extensión): gris, azul, morado, dorado.
        /// </summary>
        public static string TierBaseFileName(ItemTier tier)
        {
            switch (ClampTier(tier))
            {
                case ItemTier.Azul: return "azul";
                case ItemTier.Morado: return "morado";
                case ItemTier.Dorado: return "dorado";
                default: return "gris";
            }
        }

        public const string TierBaseAssetFolder = "Assets/Items/base";

        /// <summary>Máscara de ítem: solo cuadrada por ahora (lado = MaskSize).</summary>
        public static float ClampSquareMaskSize(float size)
        {
            if (size < MinSquareMaskSize) return MinSquareMaskSize;
            if (size > MaxSquareMaskSize) return MaxSquareMaskSize;
            return size;
        }

        /// <summary>
        /// Lado cuadrado desde sizeDelta del Rect Tool (toma el eje mayor).
        /// </summary>
        public static float SquareMaskSizeFromSizeDelta(float width, float height)
        {
            float w = width < 0f ? -width : width;
            float h = height < 0f ? -height : height;
            return ClampSquareMaskSize(w > h ? w : h);
        }
    }
}
