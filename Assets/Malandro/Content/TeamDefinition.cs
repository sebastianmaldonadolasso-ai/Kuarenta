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

        [Header("Portraits de la foto de equipo")]
        [Tooltip("Máscara compartida por Member A y Member B. Vacío = usa la máscara de Team Photo Mask en SeleccionEquipo.")]
        public MaskDefinition PortraitMask;
        [Tooltip("Ilustración del miembro A. El recorte usa Portrait Mask.")]
        public TeamMemberPortrait MemberAPortrait = new TeamMemberPortrait();
        [Tooltip("Ilustración del miembro B. El recorte usa Portrait Mask.")]
        public TeamMemberPortrait MemberBPortrait = new TeamMemberPortrait();

        [HideInInspector] public TeamVersusPortrait VersusMemberAPortrait = new TeamVersusPortrait();
        [HideInInspector] public TeamVersusPortrait VersusMemberBPortrait = new TeamVersusPortrait();
        [HideInInspector] public TeamVersusFrontMember VersusFrontMember = TeamVersusFrontMember.MemberB;

        [Header("Miniatura (solo asiento A)")]
        [Tooltip("Máscara cuadrada de la miniatura. Vacío = usa la máscara cuadrada de la miniatura en SeleccionEquipo.")]
        public MaskDefinition ThumbnailMask;
        [Tooltip("Portrait del asiento A en la miniatura. Sprite, offset, zoom, rotación y flip.")]
        public TeamMemberPortrait ThumbnailPortrait = new TeamMemberPortrait();

        [Header("Meta")]
        public AudioClip ThemeMusic;
        [Tooltip("Historia del equipo (idealmente por idioma).")]
        public LocalizedText4 History = new LocalizedText4();
        [Header("Descripción de gameplay")]
        [InspectorName("Descripción de gameplay")]
        [Tooltip("Texto libre que se muestra en SeleccionEquipo, debajo de Equipo / Miembro 1 / Miembro 2.")]
        public LocalizedText4 GameplayDescription = new LocalizedText4();
        [Header("Deseo")]
        [InspectorName("Deseo")]
        [Tooltip("Texto libre del deseo del equipo. Se muestra en SeleccionEquipo, debajo de Qué deseo pediría?")]
        public LocalizedText4 Deseo = new LocalizedText4();
        [Tooltip("Si true, puede elegirse como equipo jugable en campaña futura.")]
        public bool IsPlayable;

        public CharacterDefinition GetSlot(TeamSlot slot)
        {
            return slot == TeamSlot.A ? SeatA : SeatB;
        }

        public ItemDefinition GetItemSlot(ItemSlotId slot)
        {
            ItemDefinition battle;
            if (Malandro.Flow.RunMapState.TryBattleItem(this, (int)slot, out battle))
                return battle;
            ItemDefinition authored = slot == ItemSlotId.Slot1 ? ItemSlot1 : ItemSlot0;
            if (authored != null) return authored;
            return Malandro.Flow.RunMapState.BonusItemFor(this, (int)slot);
        }

        public ItemDefinition GetItemSlot(int index)
        {
            if (!ItemMath.IsValidSlotIndex(index)) return null;
            return GetItemSlot((ItemSlotId)index);
        }

        /// <summary>
        /// Ítems de rival de este equipo: los de Exclusive Team y los de Exclusive Character
        /// de sus integrantes, primero el asiento A. Son también la recompensa al vencerlo.
        /// </summary>
        public System.Collections.Generic.List<ItemDefinition> RivalItems()
        {
            var result = new System.Collections.Generic.List<ItemDefinition>();
            var all = ItemPool.RivalItems();
            AddRivalItems(result, all, null);
            if (SeatA != null) AddRivalItems(result, all, SeatA);
            if (SeatB != null) AddRivalItems(result, all, SeatB);
            return result;
        }

        private void AddRivalItems(
            System.Collections.Generic.List<ItemDefinition> result,
            System.Collections.Generic.List<ItemDefinition> all,
            CharacterDefinition owner)
        {
            for (int i = 0; i < all.Count; i++)
            {
                ItemDefinition item = all[i];
                if (item.ExclusiveCharacter != owner || !OwnsRivalItem(item)) continue;
                if (!result.Contains(item)) result.Add(item);
            }
        }

        /// <summary>True si este equipo o uno de sus integrantes es dueño del ítem de rival.</summary>
        public bool OwnsRivalItem(ItemDefinition item)
        {
            if (item == null || !item.IsRivalItem) return false;
            if (item.ExclusiveTeam != null && item.ExclusiveTeam != this) return false;
            CharacterDefinition owner = item.ExclusiveCharacter;
            return owner == null || owner == SeatA || owner == SeatB;
        }

        /// <summary>Slots de ítem cuando este equipo pelea como rival.</summary>
        public ItemDefinition[] RivalLoadout()
        {
            var slots = new ItemDefinition[ItemMath.SlotsPerTeam];
            for (int i = 0; i < slots.Length; i++)
            {
                ItemDefinition item = GetItemSlot(i);
                slots[i] = item != null ? item : null;
            }
            var carried = new System.Collections.Generic.List<ItemDefinition>();
            foreach (ItemDefinition item in RivalItems())
                if (!item.PassiveAmulet) carried.Add(item);
            return RivalItemMath.Loadout(slots, carried);
        }

        /// <summary>Asiento del dueño de un ítem de rival. False si lo puede usar cualquiera.</summary>
        public bool TryRivalItemOwner(ItemDefinition item, out TeamSlot owner)
        {
            owner = TeamSlot.A;
            if (item == null || !item.IsRivalItem || item.ExclusiveCharacter == null) return false;
            if (item.ExclusiveCharacter == SeatA) return true;
            owner = TeamSlot.B;
            return item.ExclusiveCharacter == SeatB;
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
            ItemDefinition authored;
            switch (index)
            {
                case 0: authored = AmuletSlot0; break;
                case 1: authored = AmuletSlot1; break;
                case 2: authored = AmuletSlot2; break;
                case 3: authored = AmuletSlot3; break;
                case 4: authored = AmuletSlot4; break;
                default: return null;
            }
            ItemDefinition battle;
            if (Malandro.Flow.RunMapState.TryBattleAmulet(this, index, out battle))
                return battle;
            if (authored != null) return authored;
            return Malandro.Flow.RunMapState.BonusAmuletFor(this, index);
        }

        /// <summary>Slot escrito en la ficha, sin el ítem ganado en la run.</summary>
        public ItemDefinition AuthoredItemSlot(int index)
        {
            if (index == 1) return ItemSlot1;
            if (index == 0) return ItemSlot0;
            return null;
        }

        /// <summary>Amuleto escrito en la ficha, sin el amuleto ganado en la run.</summary>
        public ItemDefinition AuthoredAmuletSlot(int index)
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

        public TeamMemberPortrait GetMemberPortrait(TeamSlot slot)
        {
            return slot == TeamSlot.B ? MemberBPortrait : MemberAPortrait;
        }

        /// <summary>Foto de este equipo solo para la pantalla VS.</summary>
        public TeamVersusPortrait GetVersusMemberPortrait(TeamSlot slot)
        {
            return slot == TeamSlot.B ? VersusMemberBPortrait : VersusMemberAPortrait;
        }

        public MaskDefinition ResolvedPortraitMask(MaskDefinition fallback)
        {
            return PortraitMask != null ? PortraitMask : fallback;
        }

        public MaskDefinition ResolvedThumbnailMask(MaskDefinition fallback)
        {
            return ThumbnailMask != null ? ThumbnailMask : fallback;
        }

        public TeamMemberPortrait ResolvedThumbnailPortrait()
        {
            return ThumbnailPortrait;
        }

        private void OnValidate()
        {
            if (Name == null) Name = new LocalizedText4();
            if (History == null) History = new LocalizedText4();
            if (GameplayDescription == null) GameplayDescription = new LocalizedText4();
            if (Deseo == null) Deseo = new LocalizedText4();
            if (MemberAPortrait == null) MemberAPortrait = new TeamMemberPortrait();
            if (MemberBPortrait == null) MemberBPortrait = new TeamMemberPortrait();
            if (VersusMemberAPortrait == null) VersusMemberAPortrait = new TeamVersusPortrait();
            if (VersusMemberBPortrait == null) VersusMemberBPortrait = new TeamVersusPortrait();
            if (ThumbnailPortrait == null) ThumbnailPortrait = new TeamMemberPortrait();
            MemberAPortrait.Clamp();
            MemberBPortrait.Clamp();
            VersusMemberAPortrait.Clamp();
            VersusMemberBPortrait.Clamp();
            ThumbnailPortrait.Clamp();
            if (AmuletSlotCount < 0) AmuletSlotCount = 0;
            if (AmuletSlotCount > 5) AmuletSlotCount = 5;
        }
    }

    /// <summary>
    /// Ilustración de un miembro dentro de la foto de equipo.
    /// El sprite y el encuadre son de este miembro. La máscara es la compartida del Team.
    /// </summary>
    [System.Serializable]
    public sealed class TeamMemberPortrait
    {
        public Sprite Sprite;
        [Tooltip("Offset del arte dentro de la máscara compartida, en píxeles locales.")]
        public Vector2 Offset;
        [Min(0.1f)] public float Zoom = 1f;
        [Tooltip("Rotación Z en grados.")]
        public float RotationDegrees;
        public bool FlipHorizontal;
        public bool FlipVertical;

        public ArtFraming ResolvedFraming()
        {
            ArtFraming framing = new ArtFraming
            {
                OffsetX = Offset.x,
                OffsetY = Offset.y,
                Zoom = Zoom < CharacterArtMath.MinZoom ? 1f : Zoom,
                RotationDegrees = RotationDegrees,
                FlipX = FlipHorizontal,
                FlipY = FlipVertical
            };
            framing = ArtFraming.ClampZoom(framing, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(framing.RotationDegrees);
            return framing;
        }

        public void Clamp()
        {
            if (Zoom < CharacterArtMath.MinZoom) Zoom = 1f;
            if (Zoom > CharacterArtMath.MaxZoom) Zoom = CharacterArtMath.MaxZoom;
            RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(RotationDegrees);
        }
    }

    /// <summary>
    /// Integrante que se dibuja delante en la Foto versus. El otro queda detrás.
    /// MemberB es 0 para que los equipos existentes conserven el orden de la escena VS.
    /// </summary>
    public enum TeamVersusFrontMember
    {
        MemberB = 0,
        MemberA = 1
    }

    /// <summary>
    /// Foto de un miembro solo en la pantalla VS. No la leen SeleccionEquipo, el combate ni otras pantallas.
    /// </summary>
    [System.Serializable]
    public sealed class TeamVersusPortrait
    {
        public Sprite Sprite;
        [Tooltip("Offset del arte dentro de la máscara del miembro en VS, en píxeles locales.")]
        public Vector2 Offset;
        [Min(0.1f)] public float Zoom = 1f;
        [Tooltip("Tamaño del portrait en VS. 1 = el encuadre de Zoom.")]
        [Min(0.1f)] public float Scale = 1f;
        [Tooltip("Rotación Z en grados.")]
        public float RotationDegrees;
        public bool FlipHorizontal;
        public bool FlipVertical;

        public float ResolvedScale
        {
            get
            {
                if (Scale < CharacterArtMath.MinZoom) return 1f;
                if (Scale > CharacterArtMath.MaxZoom) return CharacterArtMath.MaxZoom;
                return Scale;
            }
        }

        public ArtFraming ResolvedFraming()
        {
            ArtFraming framing = new ArtFraming
            {
                OffsetX = Offset.x,
                OffsetY = Offset.y,
                Zoom = (Zoom < CharacterArtMath.MinZoom ? 1f : Zoom) * ResolvedScale,
                RotationDegrees = RotationDegrees,
                FlipX = FlipHorizontal,
                FlipY = FlipVertical
            };
            framing = ArtFraming.ClampZoom(framing, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(framing.RotationDegrees);
            return framing;
        }

        public void Clamp()
        {
            if (Zoom < CharacterArtMath.MinZoom) Zoom = 1f;
            if (Zoom > CharacterArtMath.MaxZoom) Zoom = CharacterArtMath.MaxZoom;
            if (Scale < CharacterArtMath.MinZoom) Scale = 1f;
            if (Scale > CharacterArtMath.MaxZoom) Scale = CharacterArtMath.MaxZoom;
            RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(RotationDegrees);
        }

        public void CopyFrom(TeamMemberPortrait source)
        {
            if (source == null) return;
            Sprite = source.Sprite;
            Offset = source.Offset;
            Zoom = source.Zoom;
            Scale = 1f;
            RotationDegrees = source.RotationDegrees;
            FlipHorizontal = source.FlipHorizontal;
            FlipVertical = source.FlipVertical;
        }
    }
}
