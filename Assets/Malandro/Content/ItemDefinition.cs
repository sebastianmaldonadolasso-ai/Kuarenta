using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Ficha de ítem (ScriptableObject). Fase 1: datos + arte/encuadre.
    /// Sin habilidad todavía — abierto a tipos, progresión y tienda.
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Item Definition", fileName = "Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [Header("Identidad")]
        [Tooltip("ID único (por defecto = nombre del asset).")]
        public string Id;
        [Tooltip("Nombre visible en HUD / códex / UI.")]
        public string DisplayName;

        [Header("Códex")]
        [TextArea(3, 12)]
        [Tooltip("Historia / lore del ítem.")]
        public string CodexStory;
        [TextArea(2, 8)]
        [Tooltip("Descripción de uso o efecto (texto; lógica de habilidad viene después).")]
        public string CodexDescription;

        [Header("Rareza / tipo")]
        [Tooltip("1 Gris, 2 Azul, 3 Morado, 4 Dorado.")]
        public ItemTier Tier = ItemTier.Gris;
        [Tooltip("Flags combinables: Consumible, Cooldown, Especial (abierto a más).")]
        public ItemTypeFlags TypeFlags = ItemTypeFlags.None;

        [Header("Arte maestro")]
        [Tooltip("Imagen maestra del ítem (icono / arte principal).")]
        public Sprite MasterArt;
        [Tooltip("Arte de HOLD / variante. Si vacío, se usa MasterArt.")]
        public Sprite HoldArt;

        [Header("Encuadre por máscara (offset + zoom propios del ítem)")]
        public ItemMaskFraming[] MaskFramings;

        [Header("Exclusividad (opcional)")]
        [Tooltip("Si está asignado, este ítem es exclusivo de ese personaje.")]
        public CharacterDefinition ExclusiveCharacter;
        [Tooltip("Si está asignado, este ítem es exclusivo de ese equipo.")]
        public TeamDefinition ExclusiveTeam;

        [Header("Extensible")]
        [Tooltip("Espacio libre para atributos futuros (progresión, tienda, etc.).")]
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

        public Sprite ResolveArt(ItemArtSituation situation, bool holdActive)
        {
            return ItemArtResolve.ResolveSprite(this, situation, holdActive);
        }

        public bool HasType(ItemTypeFlags flag)
        {
            return ItemMath.HasType(TypeFlags, flag);
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = name;
            Id = ContentIdRules.NormalizeId(Id, name);
            Tier = ItemMath.ClampTier(Tier);

            if (MaskFramings == null) return;
            for (int i = 0; i < MaskFramings.Length; i++)
            {
                ItemMaskFraming f = MaskFramings[i];
                if (f == null) continue;
                if (f.Zoom < CharacterArtMath.MinZoom) f.Zoom = CharacterArtMath.MinZoom;
                if (f.Zoom > CharacterArtMath.MaxZoom) f.Zoom = CharacterArtMath.MaxZoom;
                f.MaskSize = ItemMath.ClampSquareMaskSize(f.MaskSize <= 0.01f
                    ? ItemMath.DefaultSquareMaskSize
                    : f.MaskSize);
            }
        }
    }
}
