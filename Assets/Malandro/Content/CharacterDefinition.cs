using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Ficha de personaje (ScriptableObject). Sin casilla de equipo: el equipo referencia integrantes.
    /// ID único = nombre de la ficha (campo <see cref="Id"/>).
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

        [Header("Retrato / frames (editables)")]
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
        [TextArea(1, 4)] public string VictoryLine;
        [TextArea(1, 4)] public string DefeatLine;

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

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = name;
            Id = ContentIdRules.NormalizeId(Id, name);
        }
    }
}
