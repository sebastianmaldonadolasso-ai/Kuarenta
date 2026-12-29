using System;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Ficha de personaje (ScriptableObject). Sin casilla de equipo: el equipo referencia integrantes.
    /// Arte: MasterArt + overrides por situación + encuadres por máscara.
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Character Definition", fileName = "Character")]
    public sealed class CharacterDefinition : ScriptableObject, ISerializationCallbackReceiver
    {
        [Header("Identidad")]
        [Tooltip("ID único (por defecto = nombre del asset).")]
        public string Id;
        [Tooltip("Nombre visible en HUD / UI.")]
        public string DisplayName;
        [Tooltip("Nombre en 4 idiomas para INFORMACIÓN. Vacío = DisplayName.")]
        public LocalizedText4 DisplayNames = new LocalizedText4();
        [Tooltip("Si está activa, este personaje puede usar el poder de cartón (SuperCaída).")]
        public bool SuperCaida;

        [Header("Arte maestro (nuevo pipeline)")]
        [Tooltip("Imagen maestra del personaje. Si está asignada, activa el pipeline de máscaras.")]
        public Sprite MasterArt;
        [Tooltip("Arte de HOLD (aparta carta). Si vacío y hay hold, se usa MasterArt / PortraitHold legacy.")]
        public Sprite HoldArt;

        [Header("Overrides por situación (vacío = MasterArt)")]
        [Tooltip("Varios portraits opcionales.")]
        public Sprite[] PortraitOverrides;
        public Sprite CaidaOverride;
        public Sprite SuperCaidaOverride;
        public Sprite VictoryArtOverride;
        public Sprite DefeatArtOverride;
        [Tooltip("Lista abierta para situaciones futuras.")]
        public SituationArtOverride[] SituationOverrides;

        [Header("Encuadre por máscara (offset + zoom propios del personaje)")]
        public CharacterMaskFraming[] MaskFramings;

        [Header("Retrato / frames legacy (fallback si no hay MasterArt)")]
        public Sprite Portrait;
        public Sprite PortraitHold;
        public Sprite PanelBack;
        public Sprite Frame;
        public Sprite FrameLight;
        public Sprite FrameArrow;
        public Sprite KnockdownBanner;

        [Header("Prefabs opcionales")]
        public GameObject[] OptionalPrefabs;

        [Header("Códex (vacío por ahora)")]
        [TextArea(3, 12)] public string CodexHistory;
        [TextArea(2, 8)] public string CodexUniqueEnding;

        [Header("Mensajes de este personaje / este equipo")]
        [Tooltip("Victoria: uno al azar cuando gana este personaje, es decir este equipo. En Reward habla el equipo rival: si el rival ganó, se usa esta lista. Lista vacía → fallback global en el resultado.")]
        [TextArea(1, 4)]
        public string[] VictoryMessages;
        [Tooltip("Derrota: uno al azar cuando pierde este personaje, es decir este equipo. En Reward habla el equipo rival: si el rival perdió, se usa esta lista. Lista vacía → fallback global en el resultado.")]
        [TextArea(1, 4)]
        public string[] DefeatMessages;

        [Header("Pantalla de reward")]
        [InspectorName("Reward framing")]
        [Tooltip("Encuadre visual de Rival/Art en la pantalla de reward. No usa Encuadre de combate ni Foto versus.")]
        public CharacterRewardFraming RewardFraming = new CharacterRewardFraming();

        [Header("Pantalla de tienda")]
        [InspectorName("Shop framing")]
        [Tooltip("Encuadre visual de Madrina en la tienda. No usa Encuadre de combate, Foto versus ni Reward framing.")]
        public CharacterShopFraming ShopFraming = new CharacterShopFraming();

        // Campos legacy: siguen serializados para migrar VictoryLine/DefeatLine → primera entrada del pool.
        [SerializeField, HideInInspector] private string VictoryLine;
        [SerializeField, HideInInspector] private string DefeatLine;

        [Header("Extensible")]
        [Tooltip("Espacio libre para atributos futuros (sin esquema fijo).")]
        public string[] ExtraAttributeKeys;
        public float[] ExtraAttributeValues;

        public string ResolvedId
        {
            get { return ContentIdRules.NormalizeId(Id, name); }
        }

        public string ResolvedDisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(DisplayName)) return DisplayName.Trim();
                return ResolvedId;
            }
        }

        public LocalizedText4 ResolvedNameSlots()
        {
            if (DisplayNames != null && !string.IsNullOrWhiteSpace(DisplayNames.ResolveSpanishOrAny()))
                return DisplayNames;

            string plain = ResolvedDisplayName;
            return new LocalizedText4
            {
                English = plain,
                French = plain,
                Spanish = plain,
                Portuguese = plain
            };
        }

        public Sprite ResolveArt(CharacterArtSituation situation, bool holdActive, int portraitIndex = 0)
        {
            return CharacterArtResolve.ResolveSprite(this, situation, holdActive, portraitIndex);
        }

        public string[] ResolvedVictoryMessages()
        {
            return VictoryMessages != null ? VictoryMessages : Array.Empty<string>();
        }

        public string[] ResolvedDefeatMessages()
        {
            return DefeatMessages != null ? DefeatMessages : Array.Empty<string>();
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
            MigrateLegacyMessageLines();
        }

        private void OnEnable()
        {
            MigrateLegacyMessageLines();
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = name;
            Id = ContentIdRules.NormalizeId(Id, name);

            bool migrated = MigrateLegacyMessageLines();

            if (RewardFraming == null)
                RewardFraming = new CharacterRewardFraming();
            if (RewardFraming.Zoom < CharacterArtMath.MinZoom)
                RewardFraming.Zoom = 1f;
            if (RewardFraming.Zoom > CharacterArtMath.MaxZoom)
                RewardFraming.Zoom = CharacterArtMath.MaxZoom;

            if (ShopFraming == null)
                ShopFraming = new CharacterShopFraming();
            if (ShopFraming.Zoom < CharacterArtMath.MinZoom)
                ShopFraming.Zoom = 1f;
            if (ShopFraming.Zoom > CharacterArtMath.MaxZoom)
                ShopFraming.Zoom = CharacterArtMath.MaxZoom;

            if (MaskFramings != null)
            {
                for (int i = 0; i < MaskFramings.Length; i++)
                {
                    CharacterMaskFraming f = MaskFramings[i];
                    if (f == null) continue;
                    if (f.Zoom < CharacterArtMath.MinZoom) f.Zoom = CharacterArtMath.MinZoom;
                    if (f.Zoom > CharacterArtMath.MaxZoom) f.Zoom = CharacterArtMath.MaxZoom;
                }
            }

#if UNITY_EDITOR
            if (migrated)
                UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        /// <summary>
        /// Mueve VictoryLine/DefeatLine (si tenían texto) a la primera entrada del pool y los vacía.
        /// </summary>
        private bool MigrateLegacyMessageLines()
        {
            bool changed = false;
            string clearedVictory;
            string[] nextVictory = MatchResultMessageMath.MigrateLegacyLineIntoPool(
                VictoryMessages, VictoryLine, out clearedVictory);
            if (!ReferenceEquals(nextVictory, VictoryMessages) || !string.Equals(VictoryLine, clearedVictory, StringComparison.Ordinal))
            {
                VictoryMessages = nextVictory;
                VictoryLine = clearedVictory;
                changed = true;
            }

            string clearedDefeat;
            string[] nextDefeat = MatchResultMessageMath.MigrateLegacyLineIntoPool(
                DefeatMessages, DefeatLine, out clearedDefeat);
            if (!ReferenceEquals(nextDefeat, DefeatMessages) || !string.Equals(DefeatLine, clearedDefeat, StringComparison.Ordinal))
            {
                DefeatMessages = nextDefeat;
                DefeatLine = clearedDefeat;
                changed = true;
            }

            return changed;
        }
    }
}
