using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Referencias de UI del combate en escena (editables en Hierarchy/Inspector).
    /// MalandroMatchView solo enlaza datos; no crea estos nodos en runtime.
    /// </summary>
    public sealed class MatchUiRefs : MonoBehaviour
    {
        [Header("Root")]
        public RectTransform CanvasRoot;
        public Canvas Canvas;

        [Header("Arena")]
        public Image ArenaFloor;
        public Image ArenaTable;

        [Header("Scores")]
        public Text HpUsLabel;
        public Text HpThemLabel;
        [Tooltip("Legacy: ancla bajo Score. Preferir Pile Us/Them.")]
        public RectTransform CartonUsAnchor;
        public RectTransform CartonThemAnchor;

        [Header("Montones de cartas recolectadas (editables)")]
        public CardPileView PileUs;
        public CardPileView PileThem;

        [Header("Barras de poder de cartón (bajo montón; editables)")]
        public CartonPowerBarView CartonPowerBarUs;
        public CartonPowerBarView CartonPowerBarThem;

        [Header("Slots de ítem (Powerup 0/1; editables en Hierarchy)")]
        [Tooltip("Slot 0 del jugador (nodo Powerup 0).")]
        public ItemSlotView ItemSlot0;
        [Tooltip("Slot 1 del jugador (nodo Powerup 1).")]
        public ItemSlotView ItemSlot1;
        [Tooltip("Slot 0 del rival (nodo Rival Powerup 0). Sin click; el hover muestra la descripción.")]
        public ItemSlotView RivalItemSlot0;
        [Tooltip("Slot 1 del rival (nodo Rival Powerup 1). Sin click; el hover muestra la descripción.")]
        public ItemSlotView RivalItemSlot1;
        [Tooltip("Tamaño del ítem al pasar el mouse en combate. 1.1 = 10% más grande. 1 = sin cambio.")]
        [Min(1f)] public float ItemHoverScale = Malandro.Core.ItemHoverMath.DefaultScale;
        [Tooltip("Segundos que tarda el ítem en crecer y en volver. 0 = instantáneo.")]
        [Min(0f)] public float ItemHoverDurationSec = Malandro.Core.ItemHoverMath.DefaultDurationSec;
        [Tooltip("Desmarcado = un ítem con su habilidad activa no crece al pasar el mouse y vuelve a su tamaño al activarlo. El popup se sigue mostrando. Marcado = crece igual.")]
        public bool ItemHoverGrowsWhileActive;
        [Tooltip("Color que oscurece un ítem apagado (del jugador o del rival) y su marco: turno ajeno, cooldown, mesa vacía o slot vacío. Blanco = sin oscurecer.")]
        [UnityEngine.Serialization.FormerlySerializedAs("ItemOffTurnTint")]
        public Color ItemInactiveTint = new Color(
            Malandro.Core.ItemCooldownMath.UnavailableDimFactor,
            Malandro.Core.ItemCooldownMath.UnavailableDimFactor,
            Malandro.Core.ItemCooldownMath.UnavailableDimFactor, 1f);
        [Tooltip("Opacidad del marco, la imagen y el fondo de un ítem apagado o de un slot vacío. 0.4 = 40% visible. 1 = sin transparencia.")]
        [UnityEngine.Serialization.FormerlySerializedAs("ItemOffTurnOpacity")]
        [Range(0f, 1f)] public float ItemInactiveOpacity = 0.4f;
        [Tooltip("Marcado = un ítem con su efecto en curso conserva el azul fuera de tu turno. Desmarcado = también se apaga.")]
        public bool ItemKeepActiveLookOffTurn;
        [Tooltip("Marcado = un ítem que usa el rival se ve azul hasta que termina ese turno en pantalla. Desmarcado = pasa directo al cooldown. El bloqueo de ítems se ve azul mientras dura, en ambos lados.")]
        public bool RivalItemShowsUseColor = true;
        [Tooltip("Desmarcado = los ítems del rival se encienden en el turno de cualquiera de los dos rivales. Marcado = un ítem exclusivo de un personaje solo se enciende en el turno de su dueño.")]
        public bool RivalItemOnlyOnOwnerTurn;

        [Header("Amuletos del equipo local (editables)")]
        [Tooltip("Slots de amuleto del jugador. Cada uno se puede mover en Scene. La cantidad visible sale del equipo.")]
        public AmuletSlotView[] AmuletSlots;
        [Header("Amuletos del equipo rival (editables)")]
        [Tooltip("Slots de amuleto del rival. Cada uno se puede mover en Scene. La cantidad visible sale del equipo rival.")]
        public AmuletSlotView[] RivalAmuletSlots;
        [Tooltip("Tooltip de descripción. Objeto MatchCanvas/Amulet Tooltip, movible en Inspector. Sirve a los amuletos e ítems de ambos equipos.")]
        public AmuletTooltipView AmuletTooltip;

        [Header("Seats (Partner, RivalA, RivalB — Player no usa panel)")]
        public Image PartnerPortrait;
        public Image RivalAPortrait;
        public Image RivalBPortrait;
        [Tooltip("Brick back (ch_*_back_1). El marco de color es Light (ch_*_l).")]
        public Image PartnerFrame;
        public Image RivalAFrame;
        public Image RivalBFrame;
        public Image PartnerArrow;
        public Image RivalAArrow;
        public Image RivalBArrow;
        public Image PartnerThinkBubble;
        public Image RivalAThinkBubble;
        public Image RivalBThinkBubble;
        public Image PartnerLight;
        public Image RivalALight;
        public Image RivalBLight;

        [Header("Portrait mask (arte maestro detrás del marco; editable)")]
        public CharacterPortraitMaskView PartnerPortraitMask;
        public CharacterPortraitMaskView RivalAPortraitMask;
        public CharacterPortraitMaskView RivalBPortraitMask;

        [Header("Revelar mano (mini cartas bajo el retrato; editables)")]
        public HandRevealRowView PartnerHandReveal;
        public HandRevealRowView RivalAHandReveal;
        public HandRevealRowView RivalBHandReveal;
        public SeatItemTargetView PartnerItemTarget;
        public SeatItemTargetView RivalAItemTarget;
        public SeatItemTargetView RivalBItemTarget;

        [Header("Orígenes de lanzamiento (editables)")]
        [Tooltip("Jugador: por defecto cerca de la mano. CPU/compañero: cerca del panel.")]
        public RectTransform ThrowOriginPlayer;
        public RectTransform ThrowOriginPartner;
        public RectTransform ThrowOriginRivalA;
        public RectTransform ThrowOriginRivalB;

        [Header("Mesa 3×3")]
        public RectTransform TableGrid;
        public RectTransform[] TableSlots = new RectTransform[9];

        [Header("Mano / hold")]
        public RectTransform HandContent;
        public RectTransform HoldSlotMarker;

        [Header("HUD misc")]
        public Text FeedbackLabel;
        public GameObject HistoryPanelRoot;
        public Text HistoryLabel;
        public Text HistoryToggleLabel;
        public GameObject PauseOverlay;
        [Tooltip("Aviso entre rondas. Sus tiempos y oscurecido se ajustan en el objeto New Round Banner.")]
        public NewRoundBannerView NewRoundBanner;
        public Button HistoryToggleButton;
        public Button RestartButton;
        public Button ResumeButton;

        [Header("Cursor / FX root")]
        public RectTransform CursorRect;
        public Image CursorImage;
        public RectTransform FlightLayerRoot;

        [Header("FX Overlay (editable; no crear en Play)")]
        public RectTransform FxOverlayRoot;
        [Tooltip("Canvas Override Sorting del FX Overlay (banner sobre Pile/HUD). Editable en FX Overlay.")]
        public MatchFxOverlayRootView FxOverlayLayer;
        [Tooltip("Instancia anidada de SuperCaidaBanner.prefab bajo FX Overlay.")]
        public SuperCaidaBannerView FxSuperCaidaBanner;
        public Image FxBannerBg;
        public Image FxBannerPortrait;
        public CharacterPortraitMaskView FxBannerPortraitMask;
        public Image FxBannerFrame;
        public Text FxBannerLabel;
        public Image FxCaidaImage;
        public RectTransform FxLimpiaRoot;
        public Text FxLimpiaLabel;

        [Header("FX Debug (Editor / Development only)")]
        public MatchFxDebugMenu FxDebugMenu;

        [Header("Damage feedback (badge −N, HIT callout, screen FX)")]
        public DamageFeedbackView DamageFeedback;
        public RectTransform DamageBadgeUs;
        public RectTransform DamageBadgeThem;
        public RectTransform HitCalloutUs;
        public RectTransform HitCalloutThem;
        public Image ChromaticOverlay;

        [Header("Estado Poison (editables)")]
        [Tooltip("Objeto Poison Us bajo Score Us. Se muestra mientras el equipo local tiene Poison.")]
        public RectTransform PoisonStatusUs;
        public Text PoisonStatusUsLabel;
        [Tooltip("Objeto Poison Them bajo Score Them. Se muestra mientras el equipo rival tiene Poison.")]
        public RectTransform PoisonStatusThem;
        public Text PoisonStatusThemLabel;
        [Tooltip("Filtro verdoso sobre el retrato del compañero mientras el equipo local tiene Poison.")]
        public PoisonPortraitFilterView PoisonFilterPartner;
        [Tooltip("Filtro verdoso sobre el retrato de Rival A mientras el equipo rival tiene Poison.")]
        public PoisonPortraitFilterView PoisonFilterRivalA;
        [Tooltip("Filtro verdoso sobre el retrato de Rival B mientras el equipo rival tiene Poison.")]
        public PoisonPortraitFilterView PoisonFilterRivalB;
    }
}
