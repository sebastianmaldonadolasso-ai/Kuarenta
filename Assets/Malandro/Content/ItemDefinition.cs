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
        [Tooltip("Qué hace el ítem (efecto / uso). Multi-idioma: en, pt, fr, es + locales extra.")]
        public LocalizedStringTable CodexDescription = LocalizedStringTable.CreateDefaultFour();

        [Header("Rareza / tipo")]
        [Tooltip("1 Gris, 2 Azul, 3 Morado, 4 Dorado.")]
        public ItemTier Tier = ItemTier.Gris;

        [Header("Tienda")]
        [Tooltip("Precio en sucres. Vacío = estándar del tier: Gris 30, Azul 60, Morado 80, Dorado 150. Un número reemplaza ese estándar.")]
        public string Precio;
        [Tooltip("Una sola opción: None, Consumable, Cooldown o Special.")]
        public ItemTypeFlags TypeFlags = ItemTypeFlags.None;
        [Tooltip("Amuleto pasivo: el efecto dura mientras está equipado. No se activa con click.")]
        public bool PassiveAmulet;

        [Header("Efecto de combate (reusable; duplicar ficha y cambiar X/Y)")]
        [Tooltip("CaidaBonus = +daño en caída del equipo que activa (jugador y compañero, o rivales).")]
        public ItemEffectKind EffectKind = ItemEffectKind.CaidaBonus;
        [Tooltip("X: duración del efecto. La unidad (turnos o manos) está en Duración unidad.")]
        public int EffectDurationTurns = ItemEffectMath.DefaultDurationTurns;
        [Tooltip("Turnos = como el trompo. Manos = hasta que termine esa cantidad de repartos.")]
        public ItemEffectDurationUnit EffectDurationUnit = ItemEffectDurationUnit.Turns;
        [Tooltip("Y: daño extra en cada caída del equipo durante la duración.")]
        public int ExtraCaidaDamage = ItemEffectMath.DefaultExtraCaidaDamage;
        [Tooltip("Multiplicador: 0, 1 o vacío = inactivo. 2 duplica el daño de caída tras los bonos planos.")]
        public int Multiplicador = ItemEffectMath.DefaultCaidaMultiplier;
        [Tooltip("HP que recupera el equipo al activar Recuperación HP.")]
        public int HealHp = ItemEffectMath.DefaultHealHp;
        [Tooltip("Cartas de cartón que exige y gasta Cartón y daño.")]
        public int CartonCardsRequired = ItemEffectMath.DefaultCartonCardsRequired;
        [Tooltip("Daño al rival al activar Cartón y daño.")]
        public int CartonStrikeDamage = ItemEffectMath.DefaultCartonStrikeDamage;
        [Tooltip("Mesa boca abajo, solo rival: cartas mínimas en la mesa después de su jugada (incluida la que lanzó) para que lo use. Si hay menos, lo guarda para otro turno.")]
        public int AiMinTableCards = 2;
        [Tooltip("Mesa boca abajo, solo jugador: cartas mínimas en la mesa para poder usarlo. Con menos, el ícono se ve apagado.")]
        public int PlayerMinTableCards = 1;
        [Tooltip("Bloqueo de ítems, solo rival: marcado = espera a que el jugador tenga al menos un ítem que pueda usar. Desmarcado = lo usa aunque todos estén en cooldown.")]
        public bool AiBlockOnlyUsableItems = true;
        [Tooltip("Bloqueo de cartas: cuántas cartas de la mano contraria se bloquean. La mano debe tener al menos una más, contando la de hold.")]
        public int CardBlockCount = CardBlockMath.DefaultCount;
        [InspectorName("Estado")]
        [Tooltip("Estado que este ítem aplica o limpia. Ninguno = no toca estados. La lista se amplía en TeamStatusKind.")]
        public TeamStatusKind Estado = TeamStatusKind.None;
        [Tooltip("Poison: vida que pierde el equipo cada vez que uno de sus dos jugadores lanza una carta, por cada unidad.")]
        public int PoisonDamagePerTurn = TeamStatusMath.DefaultPoisonDamagePerTurn;
        [Tooltip("Poison: unidades que suma esta fuente. Se apilan con otras fuentes.")]
        public int PoisonAmount = TeamStatusMath.DefaultPoisonAmount;
        [Tooltip("Poison: rondas que dura una vez aplicado. 1 = hasta el final de la ronda actual. No depende del efecto activo ni del cooldown del ítem.")]
        public int PoisonDurationRounds = TeamStatusMath.DefaultPoisonDurationRounds;
        [Tooltip("Limpiar estado: vida que recupera el equipo si no tiene ese estado. No pasa del máximo. 0 = no cura y el ítem no se gasta.")]
        public int CleanseFallbackHealHp = ItemEffectMath.DefaultCleanseFallbackHealHp;
        [Tooltip("Limpiar estado, solo rival: marcado = si el jugador todavía puede aplicarle ese estado, guarda el ítem para limpiarlo. Desmarcado = lo gasta en curarse apenas le falta vida.")]
        public bool AiHoldCleanse = true;
        [Tooltip("Estado en caída, solo rival: marcado = lo activa solo en un turno en que puede hacer caída, y enseguida la hace. Desmarcado = lo activa en cuanto está disponible.")]
        public bool AiStatusOnlyOnCaida = true;


        [Header("Cooldown (si Tipo es Consumable o Cooldown)")]
        [Tooltip(
            "Cantidad pertenece a la Unidad. Por turno = espera Cantidad turnos tuyos. "
            + "Por partida = usos en la pelea. Mano/ronda/run = espera esa unidad × Cantidad. "
            + "Mismo dato jugador/rivales.")]
        public ItemCooldownKind CooldownKind = ItemCooldownKind.PorMano;
        [Tooltip(
            "Por partida: usos en la pelea. Otras unidades: cuántas esperar tras usar.")]
        public int CooldownCount = ItemMath.DefaultCooldownCount;

        [Header("Arte maestro")]
        [Tooltip("Imagen maestra del ítem (icono / arte principal).")]
        public Sprite MasterArt;

        [Header("Encuadre por máscara (offset + zoom propios del ítem)")]
        public ItemMaskFraming[] MaskFramings;

        [Header("Exclusividad (opcional)")]
        [Tooltip("Dueño del ítem. Ese personaje lo lleva como rival y solo se obtiene al vencerlo. Queda fuera del pool general y de la tienda.")]
        public CharacterDefinition ExclusiveCharacter;
        [Tooltip("Equipo dueño del ítem. Lo lleva como rival y solo se obtiene al vencerlo. Queda fuera del pool general y de la tienda.")]
        public TeamDefinition ExclusiveTeam;
        [InspectorName("Ítem de rival")]
        [Tooltip("Ítem único de un personaje o equipo. Su dueño lo lleva como rival y al vencerlo sale como una de las dos recompensas si la tabla de tiers lo permite. Queda fuera del pool general y de la tienda. Se activa solo al asignar un dueño.")]
        public bool RivalItem;
        [Tooltip("Marcado = este ítem no entra al pool general de tienda, inicio de mapa y reward.")]
        public bool FueraDelPool;

        [Header("Recompensa de sucres")]
        [Tooltip("Marcado = recompensa de sucres. Sale en el inicio de mapa y en Reward. No se vende en la tienda.")]
        public bool RecompensaSucres;
        [Tooltip("Mínimo de sucres. Solo múltiplos de 10.")]
        public int SucreMinimo = SucreRewardMath.DefaultMin;
        [Tooltip("Máximo de sucres. Solo múltiplos de 10. El 100 sale con menos peso.")]
        public int SucreMaximo = SucreRewardMath.DefaultMax;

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

        public int ResolvedShopPrice
        {
            get { return ShopPriceMath.ResolveItemPrice(Tier, Precio); }
        }

        public string ResolvedShopPriceText
        {
            get { return ShopPriceMath.ResolveItemPriceText(Tier, Precio); }
        }

        public string ResolvedCodexDescription
        {
            get
            {
                if (CodexDescription == null) return string.Empty;
                return CodexDescription.ResolveSpanishOrAny();
            }
        }

        public Sprite ResolveArt(ItemArtSituation situation)
        {
            return ItemArtResolve.ResolveSprite(this, situation);
        }

        public bool HasType(ItemTypeFlags flag)
        {
            return ItemMath.HasType(TypeFlags, flag);
        }

        /// <summary>True si Tipo es Consumable o Cooldown y usa Unidad/Cantidad.</summary>
        public bool HasCooldown
        {
            get { return ItemMath.UsesCooldownSettings(TypeFlags); }
        }

        public ItemCooldownKind ResolvedCooldownKind
        {
            get { return ItemMath.ClampCooldownKind(CooldownKind); }
        }

        public int ResolvedCooldownCount
        {
            get { return ItemMath.ClampCooldownCount(CooldownCount); }
        }

        public ItemEffectKind ResolvedEffectKind
        {
            get { return ItemEffectMath.ClampKind(EffectKind); }
        }

        public int ResolvedEffectDurationTurns
        {
            get { return ItemEffectMath.ClampDurationTurns(EffectDurationTurns); }
        }

        public ItemEffectDurationUnit ResolvedEffectDurationUnit
        {
            get { return ItemEffectMath.ClampDurationUnit(EffectDurationUnit); }
        }

        public int ResolvedExtraCaidaDamage
        {
            get { return ItemEffectMath.ClampExtraCaidaDamage(ExtraCaidaDamage); }
        }

        public int ResolvedCaidaMultiplier
        {
            get { return ItemEffectMath.ClampCaidaMultiplier(Multiplicador); }
        }

        public int ResolvedHealHp
        {
            get { return ItemEffectMath.ClampHealHp(HealHp); }
        }

        public int ResolvedCartonCardsRequired
        {
            get { return ItemEffectMath.ClampCartonCardsRequired(CartonCardsRequired); }
        }

        public int ResolvedCartonStrikeDamage
        {
            get { return ItemEffectMath.ClampCartonStrikeDamage(CartonStrikeDamage); }
        }

        public bool HasCaidaBonusEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.CaidaBonus; }
        }

        public bool HasCardRevealEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.CardReveal; }
        }

        public bool HasCardSwapEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.CardSwap; }
        }

        public bool HasHandRefreshEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.HandRefresh; }
        }

        public bool HasHpRecoverEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.HpRecover; }
        }

        public bool HasCartonStrikeEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.CartonStrike; }
        }

        public bool HasTableFaceDownEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.TableFaceDown; }
        }

        public bool HasCardBlockEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.CardBlock; }
        }

        public int ResolvedCardBlockCount
        {
            get { return CardBlockMath.ClampCount(CardBlockCount); }
        }

        public bool HasItemBlockEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.ItemBlock; }
        }

        public TeamStatusKind ResolvedEstado
        {
            get { return TeamStatusMath.Clamp(Estado); }
        }

        public int ResolvedPoisonDamagePerTurn
        {
            get { return TeamStatusMath.ClampPoisonDamagePerTurn(PoisonDamagePerTurn); }
        }

        public int ResolvedCleanseFallbackHealHp
        {
            get { return ItemEffectMath.ClampCleanseFallbackHealHp(CleanseFallbackHealHp); }
        }

        public int ResolvedPoisonDurationRounds
        {
            get { return TeamStatusMath.ClampPoisonDurationRounds(PoisonDurationRounds); }
        }

        public int ResolvedPoisonAmount
        {
            get { return TeamStatusMath.ClampPoisonAmount(PoisonAmount); }
        }

        public bool HasStatusOnCaidaEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.StatusOnCaida; }
        }

        public bool HasStatusCleanseEffect
        {
            get { return ResolvedEffectKind == ItemEffectKind.StatusCleanse; }
        }

        /// <summary>Todo ítem con dueño asignado es ítem de rival.</summary>
        public bool IsRivalItem
        {
            get { return ExclusiveCharacter != null || ExclusiveTeam != null; }
        }

        public bool HasPartnerCaidaDoubleEffect
        {
            get
            {
                return PassiveAmulet && ResolvedEffectKind == ItemEffectKind.PartnerCaidaDouble;
            }
        }

        public bool HasEvenCaidaRankBaseEffect
        {
            get
            {
                return PassiveAmulet && ResolvedEffectKind == ItemEffectKind.EvenCaidaRankBase;
            }
        }

        public bool HasCaptureThreeHealEffect
        {
            get
            {
                return PassiveAmulet && ResolvedEffectKind == ItemEffectKind.CaptureThreeHeal;
            }
        }

        public bool HasFirstHandRankBiasEffect
        {
            get
            {
                return PassiveAmulet && ResolvedEffectKind == ItemEffectKind.FirstHandRankBias;
            }
        }

        public bool HasRankSevenKnockdownBonusEffect
        {
            get
            {
                return PassiveAmulet && ResolvedEffectKind == ItemEffectKind.RankSevenKnockdownBonus;
            }
        }

        public bool HasFirstIncomingKnockdownBlockEffect
        {
            get
            {
                return PassiveAmulet && ResolvedEffectKind == ItemEffectKind.FirstIncomingKnockdownBlock;
            }
        }

        public bool HasPartnerRankEchoEffect
        {
            get
            {
                return PassiveAmulet && ResolvedEffectKind == ItemEffectKind.PartnerRankEcho;
            }
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = name;
            Id = ContentIdRules.NormalizeId(Id, name);
            Tier = ItemMath.ClampTier(Tier);
            if (Precio != null)
                Precio = Precio.Trim();
            TypeFlags = ItemMath.ClampTypeFlags(TypeFlags);
            if (PassiveAmulet)
                TypeFlags = ItemTypeFlags.None;
            CooldownKind = ItemMath.ClampCooldownKind(CooldownKind);
            CooldownCount = ItemMath.ClampCooldownCount(CooldownCount);
            EffectKind = ItemEffectMath.ClampKind(EffectKind);
            EffectDurationTurns = ItemEffectMath.ClampDurationTurns(EffectDurationTurns);
            EffectDurationUnit = ItemEffectMath.ClampDurationUnit(EffectDurationUnit);
            ExtraCaidaDamage = ItemEffectMath.ClampExtraCaidaDamage(ExtraCaidaDamage);
            Multiplicador = ItemEffectMath.ClampCaidaMultiplier(Multiplicador);
            HealHp = ItemEffectMath.ClampHealHp(HealHp);
            CartonCardsRequired = ItemEffectMath.ClampCartonCardsRequired(CartonCardsRequired);
            CartonStrikeDamage = ItemEffectMath.ClampCartonStrikeDamage(CartonStrikeDamage);
            if (AiMinTableCards < 0) AiMinTableCards = 0;
            if (PlayerMinTableCards < 1) PlayerMinTableCards = 1;
            CardBlockCount = CardBlockMath.ClampCount(CardBlockCount);
            Estado = TeamStatusMath.Clamp(Estado);
            PoisonDamagePerTurn = TeamStatusMath.ClampPoisonDamagePerTurn(PoisonDamagePerTurn);
            PoisonAmount = TeamStatusMath.ClampPoisonAmount(PoisonAmount);
            PoisonDurationRounds = TeamStatusMath.ClampPoisonDurationRounds(PoisonDurationRounds);
            CleanseFallbackHealHp = ItemEffectMath.ClampCleanseFallbackHealHp(CleanseFallbackHealHp);
            SucreRewardMath.Normalize(ref SucreMinimo, ref SucreMaximo);

            if (CodexDescription == null)
                CodexDescription = LocalizedStringTable.CreateDefaultFour();
            else
                CodexDescription.EnsureDefaultLocales();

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
