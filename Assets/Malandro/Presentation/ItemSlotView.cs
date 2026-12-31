using System;
using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace Malandro.Presentation
{
    /// <summary>
    /// Slot de ítem editable (Powerup 0/1). Framing desde ItemDefinition (asset),
    /// aplicado a Mask/Art en Scene como CharacterPortraitMaskView.
    /// Play: click = usar (oscurece); cooldown restaura color.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed partial class ItemSlotView : MonoBehaviour, IPointerClickHandler
    {
        [Header("Editable en prefab")]
        public RectTransform SlotRoot;
        public Image BackgroundImage;
        public Image FrameImage;
        [Tooltip("Icono legacy (hijo Item). Se oculta cuando hay Item Mask + Art.")]
        public Image IconImage;

        [Header("Máscara (cuadrada; como personajes)")]
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        [Tooltip("Fondo de rareza (Assets/Items/base/{gris|azul|morado|dorado}) detrás del Art.")]
        public Image TierBaseImage;
        public RectTransform ArtRect;
        public Image ArtImage;
        public MaskDefinition DefaultMask;

        [Header("Slot / preview")]
        public ItemSlotId SlotId = ItemSlotId.Slot0;
        [Tooltip("Ítem de preview. Si vacío: equipo dueño (Player/Rival), luego live-preview.")]
        public ItemDefinition PreviewItem;
        [Tooltip("Equipo dueño del slot (jugador o rival). Vacío → PlayerTeam del layout.")]
        public TeamDefinition OwnerTeam;
        [Tooltip("Slot del equipo rival: muestra los ítems que lleva como rival, incluidos los exclusivos, y no responde al click. El hover sigue mostrando la descripción.")]
        public bool RivalSide;
        [Tooltip("Si true, el arte cubre la máscara antes de offset/zoom.")]
        public bool CoverMask = true;
        [Tooltip("Si false, no guarda el ítem en la memoria de Powerup 0/1. Usar en SeleccionEquipo.")]
        public bool RememberSlotItem = true;
        [Tooltip("Framing de la ficha que lee este slot. Icon si la pantalla no tiene el suyo.")]
        public ItemArtSituation ArtSituation = ItemArtSituation.Icon;

        [Header("Bloqueo")]
        [Tooltip("X que se muestra sobre el ítem mientras el equipo contrario lo tiene bloqueado. Conserva su propio color y opacidad. En edición podés activarla para ajustarla; en Play arranca oculta.")]
        public GameObject BlockedMark;

        [Header("Cooldown")]
        [Tooltip("Gráfico que se muestra sobre el ítem usado desde que termina ese turno hasta que vuelve a estar disponible. Si el ítem también está bloqueado, solo se ve la X. Conserva su propio color y opacidad. En edición podés activarlo para ajustarlo; en Play arranca oculto.")]
        public GameObject CooldownMark;

        /// <summary>Click de uso en Play (MalandroMatchView suscribe).</summary>
        public event Action<ItemSlotView> UseClicked;

        private ItemDefinition lastApplied;
        private ItemDefinition playMatchOverride;
        private ItemHudIconState hudIconState = ItemHudIconState.Available;
        private Color? inactiveTint;
        private float? inactiveOpacity;
        private bool chromeFaded;
        private Color frameRestColor = Color.white;
        private Color backgroundRestColor = Color.white;

        /// <summary>
        /// Si true, no reaplica framing desde la ficha (Rect tool libre en Mask/Art).
        /// Presente siempre en el DLL (no solo #if UNITY_EDITOR) para Editor↔Runtime.
        /// </summary>
        private static bool suspendFramingApply;

        /// <summary>
        /// Pausa Apply mientras se edita Mask/Art con Rect tool.
        /// PushFramingToScene / capture-on-save lo desactivan.
        /// </summary>
        public static void SetSuspendFramingApply(bool suspend)
        {
            suspendFramingApply = suspend;
        }

        public static bool IsFramingApplySuspended
        {
            get { return suspendFramingApply; }
        }

        private void OnEnable()
        {
            EnsureWired();
            EnablePlayClickTarget();
            if (Application.isPlaying)
            {
                SetBlockedMark(false);
                SetCooldownMark(false);
            }
            if (!Application.isPlaying)
                RefreshPreview();
            else
            {
                // Play: solo el override de F5 o el slot del equipo.
                // El slot del equipo incluye la recompensa de la run si llenó un hueco.
                // No usar el ítem recordado de Edit Mode ni el preview del Inspector.
                ItemDefinition playItem = playMatchOverride != null
                    ? playMatchOverride
                    : ResolveTeamItem();
                if (playItem != null)
                    Apply(playItem, applyMaskBoxFromFraming: true);
                else
                    ClearPlayItem();
            }
        }

        /// <summary>Clave de equipo para ItemCooldownBoard (jugador y rivales).</summary>
        public string ResolveTeamKey()
        {
            TeamDefinition team = ResolveOwnerTeam();
            if (team == null) return "player";
            return string.IsNullOrWhiteSpace(team.name) ? "team" : team.name;
        }

        public TeamDefinition ResolveOwnerTeam()
        {
            if (OwnerTeam != null) return OwnerTeam;
#if UNITY_EDITOR
            // Edit Mode: el asset en disco/memoria, no una copia cacheada de Resources.
            if (!Application.isPlaying)
            {
                MatchLayoutSettings layoutAsset =
                    AssetDatabase.LoadAssetAtPath<MatchLayoutSettings>(
                        "Assets/Resources/Malandro/MatchLayoutSettings.asset");
                if (RivalSide && layoutAsset != null)
                    return layoutAsset.RivalTeam;
                if (layoutAsset != null && layoutAsset.PlayerTeam != null)
                    return layoutAsset.PlayerTeam;
            }
#endif
            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (RivalSide) return layout != null ? layout.RivalTeam : null;
            TeamDefinition layoutTeam = layout != null ? layout.PlayerTeam : null;
            if (!Application.isPlaying) return layoutTeam;
            TeamDefinition chosen = TeamSelectionState.ConfirmedTeam();
            return chosen != null ? chosen : layoutTeam;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Application.isPlaying || RivalSide) return;
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
                return;
            if (UseClicked != null)
                UseClicked.Invoke(this);
        }

        /// <summary>Oscurece / restaura icono según disponibilidad de uso.</summary>
        public void SetUseAvailable(bool available)
        {
            SetHudIconState(
                available ? ItemHudIconState.Available : ItemHudIconState.Cooldown);
        }

        /// <summary>
        /// Tres looks en los Image ya cableados del slot: normal, azul de efecto, dim de cooldown.
        /// </summary>
        public void SetHudIconState(ItemHudIconState state)
        {
            hudIconState = state;
            inactiveTint = null;
            inactiveOpacity = null;
            ApplyUseVisual();
        }

        /// <summary>
        /// Ítem apagado (turno ajeno, cooldown o condición): oscurece ícono y marco
        /// y baja la opacidad de todo el slot. SetHudIconState lo restaura. El hover sigue funcionando.
        /// </summary>
        public void SetInactive(Color tint, float opacity)
        {
            hudIconState = ItemHudIconState.Cooldown;
            inactiveTint = tint;
            inactiveOpacity = Mathf.Clamp01(opacity);
            ApplyUseVisual();
        }

        /// <summary>Muestra u oculta la X de bloqueo. No toca su color, tamaño ni posición.</summary>
        public void SetBlockedMark(bool visible)
        {
            if (BlockedMark == null) return;
            if (visible) KeepBlockedMarkOnTop();
            if (BlockedMark.activeSelf != visible) BlockedMark.SetActive(visible);
        }

        public bool IsBlockedMarkVisible
        {
            get { return BlockedMark != null && BlockedMark.activeSelf; }
        }

        /// <summary>Muestra u oculta la marca de cooldown. No toca su color, tamaño ni posición.</summary>
        public void SetCooldownMark(bool visible)
        {
            if (CooldownMark == null) return;
            if (visible) KeepBlockedMarkOnTop();
            if (CooldownMark.activeSelf != visible) CooldownMark.SetActive(visible);
        }

        public bool IsCooldownMarkVisible
        {
            get { return CooldownMark != null && CooldownMark.activeSelf; }
        }

        /// <summary>Cooldown encima del marco y la X encima de todo.</summary>
        private void KeepBlockedMarkOnTop()
        {
            Transform mark = BlockedMark != null ? BlockedMark.transform : null;
            Transform wait = CooldownMark != null ? CooldownMark.transform : null;
            if (wait != null && wait.parent != null)
            {
                int target = wait.parent.childCount - 1;
                if (mark != null && mark.parent == wait.parent) target--;
                if (wait.GetSiblingIndex() != target) wait.SetAsLastSibling();
            }
            if (mark != null && mark.parent != null && mark.GetSiblingIndex() != mark.parent.childCount - 1)
                mark.SetAsLastSibling();
        }

        private void ApplyInactiveChrome()
        {
            if (!inactiveOpacity.HasValue)
            {
                if (!chromeFaded) return;
                if (FrameImage != null) FrameImage.color = frameRestColor;
                if (BackgroundImage != null) BackgroundImage.color = backgroundRestColor;
                chromeFaded = false;
                return;
            }

            if (!chromeFaded)
            {
                if (FrameImage != null) frameRestColor = FrameImage.color;
                if (BackgroundImage != null)
                {
                    backgroundRestColor = BackgroundImage.color;
                    // Con opacidad 0 Unity descartaría el fondo y se perdería el hover.
                    BackgroundImage.canvasRenderer.cullTransparentMesh = false;
                }
                chromeFaded = true;
            }

            float opacity = inactiveOpacity.Value;
            Color tint = inactiveTint.HasValue ? inactiveTint.Value : Color.white;
            if (FrameImage != null)
                FrameImage.color = new Color(
                    frameRestColor.r * tint.r, frameRestColor.g * tint.g, frameRestColor.b * tint.b,
                    frameRestColor.a * tint.a * opacity);
            if (BackgroundImage != null && BackgroundImage != FrameImage)
                BackgroundImage.color = new Color(
                    backgroundRestColor.r, backgroundRestColor.g, backgroundRestColor.b,
                    backgroundRestColor.a * opacity);
        }

        public bool IsUseUnavailable
        {
            get { return hudIconState != ItemHudIconState.Available; }
        }

        public ItemHudIconState HudIconState
        {
            get { return hudIconState; }
        }

        public void ApplyUseVisual()
        {
            Color color = Color.white;
            if (hudIconState == ItemHudIconState.EffectActive)
            {
                float r, g, b;
                ItemCooldownMath.EffectActiveRgb(out r, out g, out b);
                color = new Color(r, g, b, 1f);
            }
            else if (hudIconState == ItemHudIconState.Cooldown)
            {
                float r, g, b;
                ItemCooldownMath.UnavailableRgb(out r, out g, out b);
                color = inactiveTint.HasValue ? inactiveTint.Value : new Color(r, g, b, 1f);
                if (inactiveOpacity.HasValue) color.a *= inactiveOpacity.Value;
            }

            ApplyInactiveChrome();

            if (ArtImage != null) ArtImage.color = color;
            if (IconImage != null && IconImage.enabled) IconImage.color = color;
            if (TierBaseImage != null && TierBaseImage.enabled) TierBaseImage.color = color;
        }

        private void EnablePlayClickTarget()
        {
            if (!Application.isPlaying) return;
            if (BackgroundImage != null)
                BackgroundImage.raycastTarget = true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Solo cablear refs existentes. NO Create/AddComponent/SetSibling/offset
            // (SendMessage forbidden during OnValidate) — eso va en delayCall.
            EnsureWired();
            EditorApplication.delayCall += EditorEnsureTierBaseIfAlive;
        }

        private void EditorEnsureTierBaseIfAlive()
        {
            if (this == null || Application.isPlaying) return;
            EnsureMaskHierarchyEditor();
            EnsureWired();
        }
#endif

        /// <summary>
        /// PreviewItem → PlayerTeam slot → SessionState last-applied (sobrevive Play) →
        /// live Inspector preview → lastApplied en memoria.
        /// </summary>
        /// <summary>
        /// Play: cambia el ítem de este Powerup solo en la partida actual.
        /// No escribe el equipo ni SessionState.
        /// </summary>
        public void SetPlayMatchOverride(ItemDefinition item)
        {
            if (!Application.isPlaying) return;
            playMatchOverride = item;
            if (item == null) return;
            lastApplied = item;
            Apply(item, applyMaskBoxFromFraming: true);
        }

        public void ClearPlayMatchOverride()
        {
            playMatchOverride = null;
        }

        /// <summary>Deja el Powerup vacío en Play. No borra el preview de Edit Mode.</summary>
        public void ClearPlayItem()
        {
            if (!Application.isPlaying) return;
            lastApplied = null;
            Apply(null, applyMaskBoxFromFraming: true);
        }

        public ItemDefinition PlayMatchOverride
        {
            get { return playMatchOverride; }
        }

        public ItemDefinition ResolveEditModeItem()
        {
            if (Application.isPlaying && playMatchOverride != null)
                return playMatchOverride;

            if (PreviewItem != null)
                return PreviewItem;

            ItemDefinition fromTeam = ResolveTeamItem();
            if (fromTeam != null)
                return fromTeam;
            // Los ítems recordados son del jugador.
            if (RivalSide) return null;

#if UNITY_EDITOR
            ItemDefinition remembered = ResolveRememberedItem(SlotId);
            if (remembered != null)
                return remembered;

            ItemDefinition live = ResolveLivePreviewItem();
            if (live != null)
                return live;
#endif
            return lastApplied;
        }

#if UNITY_EDITOR
        private const string LastAppliedGuidKeyPrefix = "Malandro.ItemSlotLastApplied.";

        private static ItemDefinition ResolveLivePreviewItem()
        {
            // Evitar dependencia compile-time circular Editor↔Runtime: SessionState + AssetDatabase.
            string guid = SessionState.GetString("Malandro.ItemLivePreview.Guid", string.Empty);
            return LoadItemByGuid(guid);
        }

        private static ItemDefinition ResolveRememberedItem(ItemSlotId slot)
        {
            string guid = SessionState.GetString(LastAppliedGuidKey(slot), string.Empty);
            return LoadItemByGuid(guid);
        }

        private static void RememberAppliedItem(ItemSlotId slot, ItemDefinition item)
        {
            if (item == null) return;
            string path = AssetDatabase.GetAssetPath(item);
            if (string.IsNullOrEmpty(path)) return;
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return;
            SessionState.SetString(LastAppliedGuidKey(slot), guid);
        }

        private static string LastAppliedGuidKey(ItemSlotId slot)
        {
            return LastAppliedGuidKeyPrefix + ((int)ItemMath.ClampSlot(slot)).ToString();
        }

        private static ItemDefinition LoadItemByGuid(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        }
#endif

        private ItemDefinition ResolveTeamItem()
        {
            TeamDefinition team = ResolveOwnerTeam();
            if (team == null) return null;
            if (RivalSide)
            {
                ItemDefinition[] loadout = team.RivalLoadout();
                int index = (int)ItemMath.ClampSlot(SlotId);
                return index < loadout.Length ? loadout[index] : null;
            }
            return team.GetItemSlot(SlotId);
        }

        public void RefreshPreview()
        {
            if (suspendFramingApply && !Application.isPlaying) return;
            // Edit Mode: no pisar MaskRoot (Rect Tool / Hierarchy). Solo arte — como Portrait Mask.
            Apply(ResolveEditModeItem(), applyMaskBoxFromFraming: false);
        }

        /// <param name="applyMaskBoxFromFraming">
        /// True: MaskRoot size/offset desde ItemDefinition (Inspector / Play / restore).
        /// False: medir MaskRoot actual (Hierarchy es fuente; como CharacterPortraitMaskView).
        /// </param>
        public void Apply(
            ItemDefinition item,
            bool applyMaskBoxFromFraming = false)
        {
            if (suspendFramingApply && !Application.isPlaying)
                return;

            EnsureWired();
#if UNITY_EDITOR
            EnsureMaskHierarchyEditor();
            EnsureWired();
#endif
            if (item != null)
            {
                lastApplied = item;
#if UNITY_EDITOR
                // SessionState: tras Play/Stop lastApplied se pierde; el GUID sobrevive.
                // El override de Play no debe quedar como ítem de Edit Mode.
                if (RememberSlotItem && !RivalSide && (playMatchOverride == null || playMatchOverride != item))
                    RememberAppliedItem(SlotId, item);
#endif
            }
            else if (!Application.isPlaying && RivalSide)
            {
                lastApplied = null;
            }
            else if (!Application.isPlaying)
            {
                // No borrar sprite tras Stop si aún no resolvimos ítem (carrera OnEnable vs restore).
                return;
            }

            // Play Mode: la ficha manda el tamaño. Edit Mode Refresh deja Hierarchy intacto.
            bool applyMaskBox = applyMaskBoxFromFraming || Application.isPlaying;

            Sprite art = item != null
                ? item.ResolveArt(ItemArtSituation.Icon)
                : null;

            // Preferir siempre Mask+Art si existe (framing Zoom/Offset). Nunca dejar el Item legacy encima.
            if (MaskRoot != null && ArtImage != null)
            {
                ApplyTierBase(item);
                ApplyMaskedArt(item, art, applyMaskBox);
                SetLegacyIconVisible(false);
            }
            else if (IconImage != null)
            {
                ApplyTierBase(item);
                SetLegacyIconVisible(true);
                IconImage.enabled = art != null;
                if (art != null)
                    IconImage.sprite = art;
                IconImage.preserveAspect = true;
            }
            else
            {
                ApplyTierBase(item);
            }

            // Apply fuerza blanco en TierBase — reaplicar tint de uso/cooldown.
            ApplyUseVisual();
            if (Application.isPlaying)
                RefreshHover();

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Canvas.ForceUpdateCanvases();
                EditorUtility.SetDirty(this);
                if (applyMaskBox && MaskRoot != null) EditorUtility.SetDirty(MaskRoot);
                if (ArtRect != null) EditorUtility.SetDirty(ArtRect);
                SceneView.RepaintAll();
            }
#endif
        }

        /// <summary>Lado cuadrado actual del MaskRoot (Hierarchy / Prefab), no el asset.</summary>
        public float CurrentSquareMaskSize
        {
            get
            {
                if (MaskRoot == null) return ItemMath.DefaultSquareMaskSize;
                return ItemMath.SquareMaskSizeFromSizeDelta(
                    MaskRoot.sizeDelta.x, MaskRoot.sizeDelta.y);
            }
        }

        private void SetLegacyIconVisible(bool visible)
        {
            if (IconImage == null) return;
            IconImage.enabled = visible;
            // Desactivar el GO evita que se vea el trompo centrado sin framing detrás de la máscara.
            if (IconImage.gameObject != null && IconImage.gameObject != gameObject)
                IconImage.gameObject.SetActive(visible);
        }

        public bool UsesItem(ItemDefinition item)
        {
            if (item == null) return false;
            if (PreviewItem != null)
                return PreviewItem == item;
            ItemDefinition teamItem = ResolveTeamItem();
            if (teamItem != null)
                return teamItem == item;
            return lastApplied == item;
        }

        public ItemDefinition LastAppliedItem
        {
            get { return lastApplied; }
        }

        public static void EditorRefreshViewsForItem(ItemDefinition item)
        {
            suspendFramingApply = false;
            EditorApplyItemToAllSlots(item, onlyMatching: true);
        }

        public static void EditorRestoreAllViewsFromFraming()
        {
            EditorRefreshAllSlotsFromTeam();
        }

        /// <summary>
        /// Edit Mode: Powerup 0/1 muestran el ítem de ItemSlot0/1 del equipo
        /// (PreviewItem solo si está asignado en el slot). Incluye arte y framing.
        /// </summary>
        public static void EditorRefreshAllSlotsFromTeam()
        {
            if (Application.isPlaying) return;
            if (suspendFramingApply) return;

            List<ItemSlotView> views = CollectEditorSlotViews();
            for (int i = 0; i < views.Count; i++)
            {
                ItemSlotView view = views[i];
                if (view == null) continue;
                view.EnsureWired();
#if UNITY_EDITOR
                view.EnsureMaskHierarchyEditor();
                view.EnsureWired();
#endif
                ItemDefinition item = view.ResolveEditModeItem();
                if (item == null && !view.RivalSide) continue;
                view.Apply(item, applyMaskBoxFromFraming: true);
            }
#if UNITY_EDITOR
            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
#endif
        }

        public static void EditorApplyItemToAllSlots(
            ItemDefinition item,
            bool onlyMatching,
            bool applyMaskBoxFromFraming = true)
        {
            if (item == null) return;
            suspendFramingApply = false;
            List<ItemSlotView> views = CollectEditorSlotViews();
            for (int i = 0; i < views.Count; i++)
            {
                ItemSlotView view = views[i];
                if (view == null) continue;
                if (onlyMatching && !view.UsesItem(item))
                    continue;
                if (view.RivalSide && !view.UsesItem(item)) continue;
                // Inspector / «Aplicar»: sí escribe MaskRoot desde la ficha.
                view.Apply(item, applyMaskBoxFromFraming);
            }
#if UNITY_EDITOR
            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
#endif
        }

        /// <summary>
        /// Inspector Tier → Scene: set TierBaseImage.sprite from library on every Powerup slot.
        /// </summary>
        public static void EditorApplyTierBaseToAllSlots(ItemDefinition item)
        {
            if (item == null) return;
            EditorApplyTierBaseToAllSlots(item, item.Tier);
        }

        public static void EditorApplyTierBaseToAllSlots(ItemDefinition item, ItemTier tier)
        {
            suspendFramingApply = false;
            ItemTier t = ItemMath.ClampTier(tier);
            Sprite sprite = ItemTierBaseResolve.Resolve(t);

            List<ItemSlotView> views = CollectEditorSlotViews();
            int applied = 0;
            for (int i = 0; i < views.Count; i++)
            {
                ItemSlotView view = views[i];
                if (view == null) continue;
                if (view.RivalSide && !view.UsesItem(item)) continue;
                view.EnsureWired();
#if UNITY_EDITOR
                view.EnsureMaskHierarchyEditor();
                view.EnsureWired();
                view.RemoveDuplicateTierBases();
#endif
                // Paint every «Tier Base» under Item Mask (wired + any leftover).
                int painted = view.EditorPaintAllTierBaseImages(sprite);
                if (painted <= 0) continue;

                if (item != null)
                    view.lastApplied = item;
                applied += painted;
            }

#if UNITY_EDITOR
            if (applied == 0)
            {
                Debug.LogWarning(
                    "[Malandro] Tier Base: no ItemSlotView / Tier Base Image in Scene or Prefab Mode. "
                    + "Open MalandroMatch or MatchCanvas, then change Tier again. sprite="
                    + (sprite != null ? sprite.name : "NULL")
                    + " tier=" + t);
            }
            else
            {
                Debug.Log(
                    "[Malandro] Tier Base → " + t
                    + " sprite=" + (sprite != null ? sprite.name : "NULL")
                    + " on " + applied + " image(s).");
            }

            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
#endif
        }

#if UNITY_EDITOR
        /// <summary>Set sprite on wired TierBaseImage and every child named Tier Base.</summary>
        public int EditorPaintAllTierBaseImages(Sprite sprite)
        {
            EnsureWired();
            RemoveDuplicateTierBases();
            Image primary = ResolveTierBaseImage();
            int painted = 0;
            var seen = new HashSet<EntityId>();

            void Paint(Image img)
            {
                if (img == null) return;
                EntityId id = img.GetEntityId();
                if (!seen.Add(id)) return;
                Undo.RecordObject(img, "Item Tier Base sprite");
                img.color = Color.white;
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.sprite = sprite;
                img.enabled = sprite != null;
                if (img.gameObject != null && !img.gameObject.activeSelf)
                    img.gameObject.SetActive(true);
                EditorUtility.SetDirty(img);
                PrefabUtility.RecordPrefabInstancePropertyModifications(img);
                painted++;
            }

            Paint(primary);
            if (MaskRoot != null)
            {
                for (int i = 0; i < MaskRoot.childCount; i++)
                {
                    Transform child = MaskRoot.GetChild(i);
                    if (child == null || child.name != "Tier Base") continue;
                    Paint(child.GetComponent<Image>());
                }
            }

            if (primary != null)
                TierBaseImage = primary;
            return painted;
        }
#endif

        /// <summary>TierBaseImage ref, or Find Item Mask/Tier Base.</summary>
        public Image ResolveTierBaseImage()
        {
            BindTierBaseIfPresent();
            if (TierBaseImage != null) return TierBaseImage;

            if (MaskRoot != null)
            {
                Transform t = MaskRoot.Find("Tier Base");
                if (t != null)
                {
                    TierBaseImage = t.GetComponent<Image>();
                    if (TierBaseImage != null) return TierBaseImage;
                }
            }

            Transform nested = transform.Find("Item Mask/Tier Base");
            if (nested != null)
            {
                TierBaseImage = nested.GetComponent<Image>();
                if (TierBaseImage != null) return TierBaseImage;
            }

            Image[] images = GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null && images[i].gameObject.name == "Tier Base")
                {
                    TierBaseImage = images[i];
                    return TierBaseImage;
                }
            }

            return null;
        }

        public static List<ItemSlotView> CollectEditorSlotViews()
        {
            var list = new List<ItemSlotView>(8);
            var seen = new HashSet<ItemSlotView>();

            ItemSlotView[] sceneViews =
                UnityEngine.Object.FindObjectsByType<ItemSlotView>(FindObjectsInactive.Include);
            AddViews(list, seen, sceneViews);

#if UNITY_EDITOR
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot != null)
            {
                ItemSlotView[] stageViews =
                    stage.prefabContentsRoot.GetComponentsInChildren<ItemSlotView>(true);
                AddViews(list, seen, stageViews);

                MatchUiRefs stageRefs = stage.prefabContentsRoot.GetComponent<MatchUiRefs>();
                if (stageRefs == null)
                    stageRefs = stage.prefabContentsRoot.GetComponentInChildren<MatchUiRefs>(true);
                if (stageRefs != null)
                {
                    if (stageRefs.ItemSlot0 != null) AddViews(list, seen, new[] { stageRefs.ItemSlot0 });
                    if (stageRefs.ItemSlot1 != null) AddViews(list, seen, new[] { stageRefs.ItemSlot1 });
                }
            }

            MatchUiRefs[] refsList =
                UnityEngine.Object.FindObjectsByType<MatchUiRefs>(FindObjectsInactive.Include);
            for (int r = 0; r < refsList.Length; r++)
            {
                MatchUiRefs refs = refsList[r];
                if (refs == null) continue;
                if (refs.ItemSlot0 != null) AddViews(list, seen, new[] { refs.ItemSlot0 });
                if (refs.ItemSlot1 != null) AddViews(list, seen, new[] { refs.ItemSlot1 });
            }

            // Fallback: Powerup 0/1 by name in loaded scenes.
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int g = 0; g < roots.Length; g++)
                {
                    if (roots[g] == null) continue;
                    ItemSlotView[] nested = roots[g].GetComponentsInChildren<ItemSlotView>(true);
                    AddViews(list, seen, nested);
                }
            }
#endif
            return list;
        }

        private static void AddViews(
            List<ItemSlotView> list,
            HashSet<ItemSlotView> seen,
            ItemSlotView[] views)
        {
            if (views == null) return;
            for (int i = 0; i < views.Length; i++)
            {
                ItemSlotView view = views[i];
                if (view == null) continue;
                if (!seen.Add(view)) continue;
                list.Add(view);
            }
        }

        /// <summary>
        /// Aplica sprite de rareza (Assets/Items/base) detrás del Art; sin relleno sólido.
        /// </summary>
        public void ApplyTierBase(ItemDefinition item)
        {
            EnsureTierBaseWired();
            if (TierBaseImage == null) return;

            ItemTier tier = item != null ? ItemMath.ClampTier(item.Tier) : ItemTier.Gris;
            Sprite baseSprite = ItemTierBaseResolve.Resolve(tier);
            TierBaseImage.color = Color.white;
            TierBaseImage.raycastTarget = false;
            TierBaseImage.preserveAspect = true;
            if (baseSprite != null)
            {
                TierBaseImage.enabled = true;
                TierBaseImage.sprite = baseSprite;
            }
            else
            {
                TierBaseImage.sprite = null;
                TierBaseImage.enabled = false;
            }
        }

        private void ApplyMaskedArt(ItemDefinition item, Sprite art, bool applyMaskBoxFromFraming)
        {
            ItemMaskFraming framing = item != null
                ? ItemArtResolve.FindScreenFraming(item, ArtSituation)
                : null;
            MaskDefinition maskDef = framing != null && framing.Mask != null
                ? framing.Mask
                : DefaultMask;

            // El tamaño del Powerup es el estándar del slot, no un MaskSize por ítem.
            float framingSide = ItemMath.DefaultSquareMaskSize;
            Vector2 maskOffset = framing != null ? framing.MaskOffset : Vector2.zero;

            if (MaskRoot != null)
            {
                MaskRoot.gameObject.SetActive(true);
                if (applyMaskBoxFromFraming)
                {
                    // Solo Inspector / Play / restore — nunca tras Ctrl+S ni Rect Tool.
                    MaskRoot.anchorMin = MaskRoot.anchorMax = new Vector2(0.5f, 0.5f);
                    MaskRoot.pivot = new Vector2(0.5f, 0.5f);
                    MaskRoot.sizeDelta = new Vector2(framingSide, framingSide);
                    MaskRoot.anchoredPosition = maskOffset;
                    MaskRoot.localScale = Vector3.one;
                    MaskRoot.localRotation = Quaternion.identity;
                }

                MaskRoot.SetAsLastSibling();
            }

            // Frame siempre encima de la máscara.
            if (FrameImage != null && FrameImage.transform != null)
                FrameImage.transform.SetAsLastSibling();
            KeepBlockedMarkOnTop();

            if (MaskImage != null)
            {
                Sprite maskSprite = maskDef != null ? maskDef.ResolvedMaskSprite : null;
                if (maskSprite != null)
                    MaskImage.sprite = maskSprite;
                MaskImage.enabled = true;
                // Máscara solo recorta; no relleno sólido (el fondo es Tier Base).
                MaskImage.color = Color.white;
                MaskImage.raycastTarget = false;
            }

            if (UiMask != null)
            {
                UiMask.enabled = true;
                UiMask.showMaskGraphic = false;
            }

            if (ArtImage == null || ArtRect == null) return;

            if (art != null)
            {
                ArtImage.enabled = true;
                ArtImage.sprite = art;
            }
            else
            {
                ArtImage.enabled = false;
            }

            ArtImage.preserveAspect = true;
            ArtImage.raycastTarget = false;
            if (art == null) return;

            // Como Portrait: layout de arte mide el MaskRoot vivo, no el asset.
            float side = MaskRoot != null
                ? ItemMath.SquareMaskSizeFromSizeDelta(MaskRoot.sizeDelta.x, MaskRoot.sizeDelta.y)
                : framingSide;
            if (side < ItemMath.MinSquareMaskSize)
                side = framingSide;

            ArtFraming artFraming = framing != null ? framing.ToFraming() : ArtFraming.Default;
            float artW = Mathf.Max(1f, art.rect.width);
            float artH = Mathf.Max(1f, art.rect.height);

            float sizeW, sizeH, posX, posY, scaleX, scaleY, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                side, side, artW, artH, artFraming, CoverMask,
                out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rot);

            ArtRect.anchorMin = ArtRect.anchorMax = new Vector2(0.5f, 0.5f);
            ArtRect.pivot = new Vector2(0.5f, 0.5f);
            ArtRect.sizeDelta = new Vector2(Mathf.Max(1f, sizeW), Mathf.Max(1f, sizeH));
            ArtRect.anchoredPosition = new Vector2(posX, posY);
            ArtRect.localScale = new Vector3(scaleX, scaleY, 1f);
            ArtRect.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        public void EnsureWired()
        {
            if (SlotRoot == null)
                SlotRoot = transform as RectTransform;

            if (BackgroundImage == null)
                BackgroundImage = GetComponent<Image>();

            if (FrameImage == null)
            {
                Transform frame = transform.Find("Frame");
                if (frame != null) FrameImage = frame.GetComponent<Image>();
            }

            if (IconImage == null)
            {
                Transform item = transform.Find("Item");
                if (item != null) IconImage = item.GetComponent<Image>();
            }

            // Re-buscar siempre por nombre (refs de prefab instance a veces quedan null).
            Transform maskT = transform.Find("Item Mask");
            if (maskT != null)
                MaskRoot = maskT as RectTransform;

            if (MaskRoot != null)
            {
                if (MaskImage == null) MaskImage = MaskRoot.GetComponent<Image>();
                if (UiMask == null) UiMask = MaskRoot.GetComponent<Mask>();
                BindTierBaseIfPresent();
                Transform art = MaskRoot.Find("Art");
                if (art != null)
                {
                    ArtRect = art as RectTransform;
                    if (ArtImage == null)
                        ArtImage = art.GetComponent<Image>();
                }
            }
        }

        /// <summary>Solo asigna ref si «Tier Base» ya existe. Seguro en OnValidate.</summary>
        private void BindTierBaseIfPresent()
        {
            if (MaskRoot == null) return;
            if (TierBaseImage != null) return;
            Transform tierT = MaskRoot.Find("Tier Base");
            if (tierT == null) return;
            TierBaseImage = tierT.GetComponent<Image>();
        }

        /// <summary>
        /// Crea/ordena Tier Base. NO llamar desde OnValidate (AddComponent/offset/SetSibling).
        /// </summary>
        private void EnsureTierBaseWired()
        {
            if (MaskRoot == null) return;

            BindTierBaseIfPresent();
            RemoveDuplicateTierBases();
            if (TierBaseImage != null)
            {
                TierBaseImage.transform.SetAsFirstSibling();
                return;
            }

            CreateTierBaseNode();
        }

        /// <summary>
        /// Scene PrefabInstance sometimes gains extra «Tier Base» under Item Mask
        /// (covers the wired TierBaseImage and freezes rareza on gris).
        /// Hide extras — never Destroy (that breaks PrefabInstance / stripped refs).
        /// </summary>
        private void RemoveDuplicateTierBases()
        {
            if (MaskRoot == null) return;

            Image keep = TierBaseImage;
            if (keep == null)
            {
                for (int i = 0; i < MaskRoot.childCount; i++)
                {
                    Transform child = MaskRoot.GetChild(i);
                    if (child == null || child.name != "Tier Base") continue;
                    Image img = child.GetComponent<Image>();
                    if (img == null) continue;
#if UNITY_EDITOR
                    // Prefer prefab child over scene-added override.
                    if (!Application.isPlaying
                        && PrefabUtility.IsAddedGameObjectOverride(child.gameObject))
                        continue;
#endif
                    keep = img;
                    break;
                }

                if (keep == null)
                {
                    Transform any = MaskRoot.Find("Tier Base");
                    if (any != null)
                        keep = any.GetComponent<Image>();
                }

                TierBaseImage = keep;
            }

            for (int i = 0; i < MaskRoot.childCount; i++)
            {
                Transform child = MaskRoot.GetChild(i);
                if (child == null || child.name != "Tier Base") continue;
                Image img = child.GetComponent<Image>();
                if (img != null && keep != null && img == keep)
                {
                    if (!child.gameObject.activeSelf)
                        child.gameObject.SetActive(true);
                    continue;
                }

                if (img != null)
                {
                    img.enabled = false;
                    img.sprite = null;
                }

                if (child.gameObject.activeSelf)
                    child.gameObject.SetActive(false);
            }
        }

        private void CreateTierBaseNode()
        {
            if (MaskRoot == null) return;

            // Prefer the wired prefab child; never add a second «Tier Base».
            for (int i = 0; i < MaskRoot.childCount; i++)
            {
                Transform child = MaskRoot.GetChild(i);
                if (child == null || child.name != "Tier Base") continue;
                Image existingImg = child.GetComponent<Image>();
                if (existingImg == null) continue;
                TierBaseImage = existingImg;
                TierBaseImage.transform.SetAsFirstSibling();
                RemoveDuplicateTierBases();
                return;
            }

            GameObject go = new GameObject("Tier Base", typeof(RectTransform));
            go.transform.SetParent(MaskRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.color = Color.white;
            TierBaseImage = img;
            go.transform.SetAsFirstSibling();
#if UNITY_EDITOR
            if (!Application.isPlaying)
                Undo.RegisterCreatedObjectUndo(go, "Create Item Tier Base");
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Crea Item Mask + Art si faltan (Scene/Prefab Mode), sin mover el Powerup.
        /// </summary>
        public void EnsureMaskHierarchyEditor()
        {
            if (Application.isPlaying) return;
            RectTransform slotRt = SlotRoot != null ? SlotRoot : transform as RectTransform;
            if (slotRt == null) return;

            const string maskPath = "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset";
            if (DefaultMask == null)
                DefaultMask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(maskPath);

            Transform maskT = slotRt.Find("Item Mask");
            RectTransform maskRt;
            if (maskT == null)
            {
                float side = ItemMath.DefaultSquareMaskSize;
                GameObject maskGo = new GameObject("Item Mask", typeof(RectTransform));
                maskGo.transform.SetParent(slotRt, false);
                maskRt = maskGo.GetComponent<RectTransform>();
                maskRt.anchorMin = maskRt.anchorMax = new Vector2(0.5f, 0.5f);
                maskRt.pivot = new Vector2(0.5f, 0.5f);
                maskRt.sizeDelta = new Vector2(side, side);
                maskRt.anchoredPosition = Vector2.zero;

                Image maskImg = maskGo.AddComponent<Image>();
                maskImg.raycastTarget = false;
                maskImg.color = Color.white;
                if (DefaultMask != null && DefaultMask.ResolvedMaskSprite != null)
                    maskImg.sprite = DefaultMask.ResolvedMaskSprite;

                Mask uiMask = maskGo.AddComponent<Mask>();
                uiMask.showMaskGraphic = false;

                MaskRoot = maskRt;
                MaskImage = maskImg;
                UiMask = uiMask;
                Undo.RegisterCreatedObjectUndo(maskGo, "Create Item Mask");
            }
            else
            {
                maskRt = maskT as RectTransform;
                MaskRoot = maskRt;
            }

            if (maskRt == null) return;

            Transform artT = maskRt.Find("Art");
            if (artT == null)
            {
                float side = ItemMath.DefaultSquareMaskSize;
                GameObject artGo = new GameObject("Art", typeof(RectTransform));
                artGo.transform.SetParent(maskRt, false);
                RectTransform artRt = artGo.GetComponent<RectTransform>();
                artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
                artRt.pivot = new Vector2(0.5f, 0.5f);
                artRt.sizeDelta = new Vector2(side, side);
                Image artImg = artGo.AddComponent<Image>();
                artImg.raycastTarget = false;
                artImg.preserveAspect = true;
                ArtRect = artRt;
                ArtImage = artImg;
                Undo.RegisterCreatedObjectUndo(artGo, "Create Item Art");
            }
            else
            {
                ArtRect = artT as RectTransform;
                if (ArtImage == null)
                    ArtImage = artT.GetComponent<Image>();
            }

            CreateTierBaseNode();
            RemoveDuplicateTierBases();
            if (TierBaseImage != null)
                TierBaseImage.transform.SetAsFirstSibling();
            if (ArtRect != null)
                ArtRect.SetAsLastSibling();

            Transform legacy = slotRt.Find("Item");
            if (legacy != null)
                legacy.SetAsFirstSibling();
            maskRt.SetAsLastSibling();
            Transform frame = slotRt.Find("Frame");
            if (frame != null)
                frame.SetAsLastSibling();
            KeepBlockedMarkOnTop();
        }
#endif
    }
}
