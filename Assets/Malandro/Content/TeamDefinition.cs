using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Equipo = pareja fija (Asiento A + Asiento B). Sin personajes embebidos como dueños del equipo.
    /// Mapeo mesa: Us A→Player, Us B→Partner, Them A→RivalA, Them B→RivalB.
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Team Definition", fileName = "Team")]
    public sealed class TeamDefinition : ScriptableObject
    {
        [Header("Nombre (4 idiomas)")]
        public LocalizedText4 Name = new LocalizedText4();

        [Header("Integrantes / asientos (pueden quedar vacíos)")]
        [Tooltip("Asiento A = primer asiento del equipo (Us→Player, Them→RivalA).")]
        public CharacterDefinition SeatA;
        [Tooltip("Asiento B = segundo asiento del equipo (Us→Partner, Them→RivalB).")]
        public CharacterDefinition SeatB;

        [Header("Ítems (2 slots por equipo)")]
        [Tooltip("Slot 0 de ítem (HUD Powerup 0 / Item Slot 0).")]
        public ItemDefinition ItemSlot0;
        [Tooltip("Slot 1 de ítem (HUD Powerup 1 / Item Slot 1).")]
        public ItemDefinition ItemSlot1;

        [Header("Amuletos pasivos")]
        [Tooltip("Cantidad de slots de amuleto. Por defecto 5. Editable. El HUD muestra los del equipo local y del rival.")]
        public int AmuletSlotCount = 5;
        public ItemDefinition AmuletSlot0;
        public ItemDefinition AmuletSlot1;
        public ItemDefinition AmuletSlot2;
        public ItemDefinition AmuletSlot3;
        public ItemDefinition AmuletSlot4;

        [Header("Portrait de equipo (máscara)")]
        [Tooltip("Foto del equipo. El encuadre vive en este asset, igual que el portrait de personaje.")]
        public Sprite Portrait;
        [Tooltip("Máscara del portrait. Vacío = usa la máscara de la vista en SeleccionEquipo.")]
        public MaskDefinition PortraitMask;
        [Tooltip("Offset del arte dentro de la máscara, en píxeles locales.")]
        public Vector2 PortraitOffset;
        [Min(0.1f)] public float PortraitZoom = 1f;
        [Tooltip("Rotación Z en grados.")]
        public float PortraitRotationDegrees;
        public bool PortraitFlipHorizontal;
        public bool PortraitFlipVertical;

        [Header("Meta")]
        public AudioClip ThemeMusic;
        [Tooltip("Historia del equipo (idealmente por idioma).")]
        public LocalizedText4 History = new LocalizedText4();
        [Tooltip("Si true, puede elegirse como equipo jugable en campaña futura.")]
        public bool IsPlayable;

        public CharacterDefinition GetSlot(TeamSlot slot)
        {
            return slot == TeamSlot.A ? SeatA : SeatB;
        }

        public ItemDefinition GetItemSlot(ItemSlotId slot)
        {
            return slot == ItemSlotId.Slot1 ? ItemSlot1 : ItemSlot0;
        }

        public ItemDefinition GetItemSlot(int index)
        {
            if (!ItemMath.IsValidSlotIndex(index)) return null;
            return GetItemSlot((ItemSlotId)index);
        }

        public int ResolvedAmuletSlotCount
        {
            get
            {
                if (AmuletSlotCount < 0) return 0;
                if (AmuletSlotCount > 5) return 5;
                return AmuletSlotCount;
            }
        }

        public ItemDefinition GetAmuletSlot(int index)
        {
            switch (index)
            {
                case 0: return AmuletSlot0;
                case 1: return AmuletSlot1;
                case 2: return AmuletSlot2;
                case 3: return AmuletSlot3;
                case 4: return AmuletSlot4;
                default: return null;
            }
        }

        public bool HasPassiveEffect(ItemEffectKind kind)
        {
            int count = ResolvedAmuletSlotCount;
            for (int i = 0; i < count; i++)
            {
                ItemDefinition item = GetAmuletSlot(i);
                if (item == null || !item.PassiveAmulet) continue;
                if (item.ResolvedEffectKind == kind) return true;
            }

            return false;
        }

        public void SetItemSlot(ItemSlotId slot, ItemDefinition item)
        {
            if (slot == ItemSlotId.Slot1) ItemSlot1 = item;
            else ItemSlot0 = item;
        }

        public string ResolvedDisplayName()
        {
            if (Name == null) return name;
            string n = Name.ResolveSpanishOrAny();
            return string.IsNullOrWhiteSpace(n) ? name : n;
        }

        public ArtFraming ResolvedPortraitFraming()
        {
            ArtFraming framing = new ArtFraming
            {
                OffsetX = PortraitOffset.x,
                OffsetY = PortraitOffset.y,
                Zoom = PortraitZoom < CharacterArtMath.MinZoom ? 1f : PortraitZoom,
                RotationDegrees = PortraitRotationDegrees,
                FlipX = PortraitFlipHorizontal,
                FlipY = PortraitFlipVertical
            };
            framing = ArtFraming.ClampZoom(framing, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(framing.RotationDegrees);
            return framing;
        }

        public MaskDefinition ResolvedPortraitMask(MaskDefinition fallback)
        {
            return PortraitMask != null ? PortraitMask : fallback;
        }

        private void OnValidate()
        {
            if (Name == null) Name = new LocalizedText4();
            if (History == null) History = new LocalizedText4();
            if (AmuletSlotCount < 0) AmuletSlotCount = 0;
            if (AmuletSlotCount > 5) AmuletSlotCount = 5;
            if (PortraitZoom < CharacterArtMath.MinZoom) PortraitZoom = 1f;
            if (PortraitZoom > CharacterArtMath.MaxZoom) PortraitZoom = CharacterArtMath.MaxZoom;
            PortraitRotationDegrees = CharacterArtMath.NormalizeRotationDegrees(PortraitRotationDegrees);
        }
    }
}
