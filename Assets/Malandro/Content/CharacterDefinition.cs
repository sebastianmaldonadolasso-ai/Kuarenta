using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Ficha de personaje (ScriptableObject). Sin casilla de equipo: el equipo referencia integrantes.
    /// Arte: MasterArt + overrides por situación + encuadres por máscara.
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Character Definition", fileName = "Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        [Header("Identidad")]
        [Tooltip("ID único (por defecto = nombre del asset).")]
        public string Id;
        [Tooltip("Nombre visible en HUD / UI.")]
        public string DisplayName;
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
        [Tooltip("Legacy: si Victory Messages está vacío y hay texto aquí, se usa como único mensaje.")]
        [TextArea(1, 4)] public string VictoryLine;
        [Tooltip("Legacy: si Defeat Messages está vacío y hay texto aquí, se usa como único mensaje.")]
        [TextArea(1, 4)] public string DefeatLine;

        [Header("Mensajes fin de partida (este personaje)")]
        [Tooltip("Victoria: uno al azar cuando gana el jugador local y este personaje está en Seat Player. Lista vacía → fallback global.")]
        [TextArea(1, 4)]
        public string[] VictoryMessages;
        [Tooltip("Derrota: uno al azar cuando pierde el jugador local y este personaje está en Seat Player. Lista vacía → fallback global.")]
        [TextArea(1, 4)]
        public string[] DefeatMessages;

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

        public Sprite ResolveArt(CharacterArtSituation situation, bool holdActive, int portraitIndex = 0)
        {
            return CharacterArtResolve.ResolveSprite(this, situation, holdActive, portraitIndex);
        }

        /// <summary>Pool de victoria de esta ficha (array o VictoryLine legacy).</summary>
        public string[] ResolvedVictoryMessages()
        {
            return MatchResultMessageMath.ResolveCharacterPool(VictoryMessages, VictoryLine);
        }

        /// <summary>Pool de derrota de esta ficha (array o DefeatLine legacy).</summary>
        public string[] ResolvedDefeatMessages()
        {
            return MatchResultMessageMath.ResolveCharacterPool(DefeatMessages, DefeatLine);
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = name;
            Id = ContentIdRules.NormalizeId(Id, name);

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
        }
    }
}
