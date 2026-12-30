using System.Collections.Generic;
using System.IO;
using Malandro.App;
using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Genera prefabs editables + cablea MalandroMatch.
    /// Menu: Malandro > Build Editable Match Prefabs
    /// Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.BuildAll
    /// </summary>
    public static class MatchPrefabBuilder
    {
        private const string PrefabRoot = "Assets/Malandro/Prefabs";
        private const string CombatFolder = PrefabRoot + "/Combat";
        private const string SettingsPath = "Assets/Resources/Malandro/MatchLayoutSettings.asset";
        private const string CanvasPrefabPath = CombatFolder + "/MatchCanvas.prefab";
        private const string HandCardPrefabPath = CombatFolder + "/HandCard.prefab";
        private const string TableCardPrefabPath = CombatFolder + "/TableCard.prefab";
        private const string ScenePath = "Assets/Scenes/MalandroMatch.unity";

        private static readonly Color Gold = new Color(0.847f, 0.710f, 0.427f);
        private static readonly Color Ivory = new Color(0.957f, 0.925f, 0.847f);
        private static readonly Color PanelDark = new Color(0.063f, 0.184f, 0.161f);
        private static readonly Color Red = new Color(0.725f, 0.298f, 0.282f);
        private static readonly Color Felt = new Color(0.047f, 0.204f, 0.176f);

        [MenuItem("Malandro/Build Editable Match Prefabs")]
        public static void BuildAllMenu()
        {
            bool canvasExists = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath) != null;
            if (canvasExists)
            {
                if (!EditorUtility.DisplayDialog(
                        "Malandro — Build (preserva layout)",
                        "MatchCanvas.prefab ya existe.\n\n"
                        + "Se cablearán refs y se crearán SOLO nodos faltantes.\n"
                        + "NO se moverán Powerup 0/1, Pile Us/Them, asientos ni scores existentes.\n"
                        + "La escena NO se reinstancia.\n\n"
                        + "¿Continuar?",
                        "Build (preservar)",
                        "Cancelar"))
                    return;

                BuildAll(forceFullCanvasRegen: false);
                EditorUtility.DisplayDialog("Malandro",
                    "Build terminado preservando posiciones del diseñador.\n"
                    + "Origen de verdad: MatchCanvas.prefab (Ctrl+S / Apply Overrides).",
                    "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Malandro — Build inicial",
                    "No hay MatchCanvas.prefab. Se creará desde cero e instanciará en la escena una vez.\n¿Continuar?",
                    "Crear",
                    "Cancelar"))
                return;

            BuildAll(forceFullCanvasRegen: true);
            EditorUtility.DisplayDialog("Malandro", "Prefabs creados y escena cableada.", "OK");
        }

        [MenuItem("Malandro/Reset layout to GM defaults")]
        public static void ResetLayoutToGmDefaultsMenu()
        {
            if (!EditorUtility.DisplayDialog(
                    "Malandro — reset DESTRUCTIVO de layout",
                    "Reescribe posiciones/tamaños de asientos y puntajes en MatchCanvas.prefab a coords GM.\n"
                    + "NO mueve Powerup 0/1 ni Pile Us/Them.\n"
                    + "NO reinstancia la escena.\n\n"
                    + "¿Continuar?",
                    "Aplicar GM",
                    "Cancelar"))
                return;

            ResetLayoutToGmDefaults();
            EditorUtility.DisplayDialog("Malandro",
                "Layout GM aplicado SOLO al prefab (asientos/puntajes).\nPlay no mueve HUD.",
                "OK");
        }

        [MenuItem("Malandro/Ensure Seat Chrome Editable")]
        public static void EnsureSeatChromeEditableMenu()
        {
            EnsureSeatChromeEditable();
            EditorUtility.DisplayDialog("Malandro",
                "Back/Light/Arrow/Think creados o cableados si faltaban.\n"
                + "NO se resetean ni mueven posiciones existentes.",
                "OK");
        }

        [MenuItem("Malandro/Ensure Portrait Mask Roots Editable")]
        public static void EnsurePortraitMaskRootsEditableMenu()
        {
            EnsurePortraitMaskRootsEditable();
            EditorUtility.DisplayDialog("Malandro",
                "Portrait Mask + Art creados bajo cada asiento si faltaban.\n"
                + "Quedan detrás de Light y delante del Back.\n"
                + "NO se mueven posiciones existentes de asientos/marco.",
                "OK");
        }

        /// <summary>Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.EnsurePortraitMaskRootsEditableBatch</summary>
        public static void EnsurePortraitMaskRootsEditableBatch()
        {
            try
            {
                EnsurePortraitMaskRootsEditable();
            }
            finally
            {
                EditorApplication.Exit(0);
            }
        }

        /// <summary>Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.EnsureSuperCaidaBannerEditableBatch</summary>
        public static void EnsureSuperCaidaBannerEditableBatch()
        {
            try
            {
                EnsureSuperCaidaBannerEditable();
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Malandro/Ensure Card Piles Editable")]
        public static void EnsureCardPilesEditableMenu()
        {
            EnsureCardPilesEditable();
            EditorUtility.DisplayDialog("Malandro",
                "Pile Us / Pile Them creados o cableados en MatchCanvas.\nAjusta posición/marco/stack en Inspector.",
                "OK");
        }

        /// <summary>Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.EnsureCardPilesEditableBatch</summary>
        public static void EnsureCardPilesEditableBatch()
        {
            try
            {
                EnsureCardPilesEditable();
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Malandro/Ensure Damage Feedback Editable")]
        public static void EnsureDamageFeedbackEditableMenu()
        {
            EnsureDamageFeedbackEditable();
            EditorUtility.DisplayDialog("Malandro",
                "Damage Badge / Hit Callout / Chromatic Overlay creados o cableados.\n"
                + "NO se movieron scores ni nodos existentes.",
                "OK");
        }

        /// <summary>Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.EnsureDamageFeedbackEditableBatch</summary>
        public static void EnsureDamageFeedbackEditableBatch()
        {
            try
            {
                EnsureDamageFeedbackEditable();
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Malandro/Ensure Carton Power Bars Editable")]
        public static void EnsureCartonPowerBarsEditableMenu()
        {
            EnsureCartonPowerBarsEditable();
            EditorUtility.DisplayDialog("Malandro",
                "Carton Power Bar Us/Them creadas o cableadas bajo los montones.\n"
                + "NO se movieron barras ni piles existentes.",
                "OK");
        }

        /// <summary>Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.EnsureCartonPowerBarsEditableBatch</summary>
        public static void EnsureCartonPowerBarsEditableBatch()
        {
            try
            {
                EnsureCartonPowerBarsEditable();
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Malandro/Ensure Item Slots Editable")]
        public static void EnsureItemSlotsEditableMenu()
        {
            EnsureItemSlotsEditable();
            EditorUtility.DisplayDialog("Malandro",
                "Powerup 0/1 cableados con ItemSlotView + máscara ItemIconRoundedRect.\n"
                + "NO se movieron los slots existentes.",
                "OK");
        }

        /// <summary>Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.EnsureItemSlotsEditableBatch</summary>
        public static void EnsureItemSlotsEditableBatch()
        {
            try
            {
                EnsureItemSlotsEditable();
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static void EnsureItemSlotsEditable()
        {
            EnsureItemIconMaskAsset();

            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                BuildAll(forceFullCanvasRegen: false);
                canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
                if (canvasPrefab == null) return;
            }

            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject rootGo = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = rootGo.GetComponent<MatchUiRefs>();
                RectTransform root = refs != null && refs.CanvasRoot != null
                    ? refs.CanvasRoot
                    : rootGo.GetComponent<RectTransform>();
                MatchPresentationLibrary presentation =
                    Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");

                // Solo crea Powerup 0/1 si faltan; nunca mueve existentes.
                EnsurePowerupsExist(root, presentation);

                refs.ItemSlot0 = EnsureOneItemSlot(root, refs.ItemSlot0, "Powerup 0", ItemSlotId.Slot0);
                refs.ItemSlot1 = EnsureOneItemSlot(root, refs.ItemSlot1, "Powerup 1", ItemSlotId.Slot1);
                refs.AmuletSlots = EnsureAmuletSlots(root, refs.AmuletSlots, rivalSide: false);
                refs.RivalAmuletSlots = EnsureAmuletSlots(root, refs.RivalAmuletSlots, rivalSide: true);
                refs.AmuletTooltip = EnsureAmuletTooltip(root, refs.AmuletTooltip);
                PrefabUtility.SaveAsPrefabAsset(rootGo, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private const string ItemIconMaskPath =
            "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset";

        private static void EnsureItemIconMaskAsset()
        {
            MaskDefinition existing = AssetDatabase.LoadAssetAtPath<MaskDefinition>(ItemIconMaskPath);
            if (existing != null) return;

            MaskDefinition mask = ScriptableObject.CreateInstance<MaskDefinition>();
            mask.SourceKind = MaskSourceKind.GeneratedRoundedRect;
            mask.GenWidth = 88f;
            mask.GenHeight = 88f;
            mask.GenCornerRadius = 16f;
            mask.GenPixelsPerUnit = 1f;
            AssetDatabase.CreateAsset(mask, ItemIconMaskPath);
            mask.RebuildGeneratedSprite(persistAsSubAsset: true);
            EditorUtility.SetDirty(mask);
            AssetDatabase.SaveAssets();
        }

        private static AmuletSlotView[] EnsureAmuletSlots(
            RectTransform root, AmuletSlotView[] existing, bool rivalSide)
        {
            if (root == null) return existing;
            AmuletSlotView[] slots = new AmuletSlotView[5];
            for (int i = 0; i < 5; i++)
            {
                AmuletSlotView view = existing != null && i < existing.Length ? existing[i] : null;
                string nodeName = rivalSide ? "Rival Amulet " + i : "Amulet " + i;
                if (view == null)
                {
                    Transform found = root.Find(nodeName);
                    if (found == null)
                    {
                        float x = rivalSide ? RivalAmuletX(i) : 170f + i * 72f;
                        float y = rivalSide ? RivalAmuletY(i) : 24f;
                        RectTransform created = CreateRect(
                            root, nodeName,
                            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                            new Vector2(x, y), new Vector2(68f, 68f));
                        if (rivalSide)
                            created.localScale = new Vector3(0.3625717f, 0.3625717f, 0.3625717f);
                        Image bg = created.gameObject.AddComponent<Image>();
                        bg.raycastTarget = rivalSide;
                        bg.color = new Color(1f, 1f, 1f, rivalSide ? 0.12f : 0.15f);
                        view = created.gameObject.AddComponent<AmuletSlotView>();
                    }
                    else
                    {
                        view = found.GetComponent<AmuletSlotView>();
                        if (view == null) view = found.gameObject.AddComponent<AmuletSlotView>();
                    }
                }

                view.SlotIndex = i;
                view.RivalSide = rivalSide;
                view.DefaultMask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(ItemIconMaskPath);
                EnsureAmuletMaskChildren(view);
                view.EnsureWired();
                EditorUtility.SetDirty(view);
                slots[i] = view;
            }

            return slots;
        }

        private static float RivalAmuletX(int index)
        {
            switch (index)
            {
                case 1: return 1661.95f;
                case 2: return 1662.25f;
                case 3: return 1662.65f;
                case 4: return 1663.05f;
                default: return 1662.00f;
            }
        }

        private static float RivalAmuletY(int index)
        {
            switch (index)
            {
                case 1: return 635.80f;
                case 2: return 585.40f;
                case 3: return 535.40f;
                case 4: return 485.60f;
                default: return 687.85f;
            }
        }

        private static AmuletTooltipView EnsureAmuletTooltip(RectTransform root, AmuletTooltipView existing)
        {
            if (root == null) return existing;

            AmuletTooltipView view = existing;
            if (view == null)
            {
                Transform found = root.Find("Amulet Tooltip");
                if (found != null)
                    view = found.GetComponent<AmuletTooltipView>();
            }

            if (view == null)
            {
                RectTransform created = CreateRect(
                    root, "Amulet Tooltip",
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.5f),
                    new Vector2(500f, 116f), new Vector2(560f, 240f));
                Image bg = created.gameObject.AddComponent<Image>();
                bg.raycastTarget = false;
                bg.color = new Color(0.08f, 0.07f, 0.06f, 0.92f);
                view = created.gameObject.AddComponent<AmuletTooltipView>();

                RectTransform labelRt = CreateRect(
                    created, "Label",
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
                labelRt.offsetMin = new Vector2(20f, 16f);
                labelRt.offsetMax = new Vector2(-20f, -16f);
                Text label = labelRt.gameObject.AddComponent<Text>();
                label.font = LoadHudFont();
                label.fontSize = 44;
                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.color = Color.white;
                label.raycastTarget = false;
                label.text = string.Empty;
            }

            view.EnsureWired();
            if (view.Label != null && view.Label.font == null)
                view.Label.font = LoadHudFont();
            EditorUtility.SetDirty(view);
            return view;
        }

        private static void EnsureAmuletMaskChildren(AmuletSlotView view)
        {
            if (view == null) return;
            RectTransform slotRt = view.SlotRoot != null ? view.SlotRoot : view.transform as RectTransform;
            if (slotRt == null) return;

            Transform maskT = slotRt.Find("Item Mask");
            RectTransform maskRt;
            if (maskT == null)
            {
                float side = ItemMath.DefaultSquareMaskSize;
                maskRt = CreateRect(
                    slotRt, "Item Mask",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(side, side));
                Image maskImg = maskRt.gameObject.AddComponent<Image>();
                maskImg.raycastTarget = false;
                maskImg.color = Color.white;
                Mask uiMask = maskRt.gameObject.AddComponent<Mask>();
                uiMask.showMaskGraphic = false;
            }
            else
            {
                maskRt = maskT as RectTransform;
            }

            if (maskRt == null) return;
            if (maskRt.Find("Tier Base") == null)
            {
                RectTransform tier = CreateRect(
                    maskRt, "Tier Base",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(ItemMath.DefaultSquareMaskSize, ItemMath.DefaultSquareMaskSize));
                Image tierImg = tier.gameObject.AddComponent<Image>();
                tierImg.raycastTarget = false;
                tierImg.preserveAspect = true;
            }

            if (maskRt.Find("Art") == null)
            {
                RectTransform art = CreateRect(
                    maskRt, "Art",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(ItemMath.DefaultSquareMaskSize, ItemMath.DefaultSquareMaskSize));
                Image artImg = art.gameObject.AddComponent<Image>();
                artImg.raycastTarget = false;
                artImg.preserveAspect = true;
            }
        }

        private static ItemSlotView EnsureOneItemSlot(
            RectTransform root,
            ItemSlotView existingRef,
            string nodeName,
            ItemSlotId slotId)
        {
            if (root == null) return existingRef;

            if (existingRef != null)
            {
                WireItemSlotView(existingRef, slotId);
                return existingRef;
            }

            Transform found = root.Find(nodeName);
            if (found == null) return null;

            ItemSlotView view = found.GetComponent<ItemSlotView>();
            if (view == null) view = found.gameObject.AddComponent<ItemSlotView>();
            WireItemSlotView(view, slotId);
            return view;
        }

        private static void WireItemSlotView(ItemSlotView view, ItemSlotId slotId)
        {
            if (view == null) return;
            view.SlotId = slotId;
            view.EnsureWired();
            view.DefaultMask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(ItemIconMaskPath);

            // Añadir Item Mask + Art solo si faltan (no mueve Background/Frame/Item existentes).
            EnsureItemMaskChildren(view);
            view.EnsureWired();
            EditorUtility.SetDirty(view);
        }

        /// <summary>
        /// Crea hijo «Item Mask» + «Art» si faltan. No reposiciona Powerup ni Frame.
        /// </summary>
        private static void EnsureItemMaskChildren(ItemSlotView view)
        {
            if (view == null) return;
            RectTransform slotRt = view.SlotRoot != null
                ? view.SlotRoot
                : view.transform as RectTransform;
            if (slotRt == null) return;

            Transform maskT = slotRt.Find("Item Mask");
            RectTransform maskRt;
            if (maskT == null)
            {
                float side = ItemMath.DefaultSquareMaskSize;
                maskRt = CreateRect(
                    slotRt, "Item Mask",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(side, side));
                Image maskImg = maskRt.gameObject.AddComponent<Image>();
                maskImg.raycastTarget = false;
                maskImg.color = Color.white;
                MaskDefinition defaultMask =
                    AssetDatabase.LoadAssetAtPath<MaskDefinition>(ItemIconMaskPath);
                if (defaultMask != null && defaultMask.ResolvedMaskSprite != null)
                    maskImg.sprite = defaultMask.ResolvedMaskSprite;
                Mask uiMask = maskRt.gameObject.AddComponent<Mask>();
                uiMask.showMaskGraphic = false;
                view.MaskRoot = maskRt;
                view.MaskImage = maskImg;
                view.UiMask = uiMask;
            }
            else
            {
                maskRt = maskT as RectTransform;
            }

            if (maskRt == null) return;
            Transform artT = maskRt.Find("Art");
            if (artT == null)
            {
                float side = ItemMath.DefaultSquareMaskSize;
                RectTransform artRt = CreateRect(
                    maskRt, "Art",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(side, side));
                Image artImg = artRt.gameObject.AddComponent<Image>();
                artImg.raycastTarget = false;
                artImg.preserveAspect = true;
                view.ArtRect = artRt;
                view.ArtImage = artImg;
            }

            EnsureItemTierBaseChild(view, maskRt);
            if (view.ArtRect != null)
                view.ArtRect.SetAsLastSibling();

            // Legacy Item icon detrás; Frame encima de la máscara.
            Transform legacyItem = slotRt.Find("Item");
            if (legacyItem != null)
                legacyItem.SetAsFirstSibling();
            if (maskRt != null)
                maskRt.SetAsLastSibling();
            Transform frame = slotRt.Find("Frame");
            if (frame != null)
                frame.SetAsLastSibling();
        }

        private static void EnsureItemTierBaseChild(ItemSlotView view, RectTransform maskRt)
        {
            if (view == null || maskRt == null) return;
            Transform tierT = maskRt.Find("Tier Base");
            RectTransform tierRt;
            if (tierT == null)
            {
                tierRt = CreateRect(
                    maskRt, "Tier Base",
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero);
                tierRt.offsetMin = Vector2.zero;
                tierRt.offsetMax = Vector2.zero;
                Image img = tierRt.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.color = Color.white;
                view.TierBaseImage = img;
            }
            else
            {
                tierRt = tierT as RectTransform;
                if (view.TierBaseImage == null)
                    view.TierBaseImage = tierT.GetComponent<Image>();
            }

            if (tierRt != null)
                tierRt.SetAsFirstSibling();
        }

        public static void EnsureCartonPowerBarsEditable()
        {
            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                BuildAll(forceFullCanvasRegen: false);
                canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
                if (canvasPrefab == null) return;
            }

            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject rootGo = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = rootGo.GetComponent<MatchUiRefs>();
                RectTransform root = refs != null && refs.CanvasRoot != null
                    ? refs.CanvasRoot
                    : rootGo.GetComponent<RectTransform>();
                MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
                refs.CartonPowerBarUs = EnsureOneCartonPowerBar(
                    root, refs, "Carton Power Bar Us", true, layout);
                refs.CartonPowerBarThem = EnsureOneCartonPowerBar(
                    root, refs, "Carton Power Bar Them", false, layout);
                PrefabUtility.SaveAsPrefabAsset(rootGo, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static CartonPowerBarView EnsureOneCartonPowerBar(
            RectTransform root,
            MatchUiRefs refs,
            string name,
            bool usTeam,
            MatchLayoutSettings layout)
        {
            if (root == null) return null;
            Color bgColor = layout != null ? layout.CartonPowerBarBackgroundColor : Color.white;
            Color fillColor = layout != null
                ? layout.CartonPowerBarFillColor
                : new Color(0.45f, 0.82f, 0.95f, 1f);

            CartonPowerBarView existing = usTeam ? refs.CartonPowerBarUs : refs.CartonPowerBarThem;
            if (existing != null)
            {
                existing.FillFromRight = !usTeam;
                EnsureCartonPowerBarFillChild(existing.transform as RectTransform, fillColor, emptyAtStart: true);
                WireCartonPowerBarImages(existing);
                if (existing.BackgroundImage != null) existing.BackgroundImage.color = bgColor;
                return existing;
            }

            Transform found = root.Find(name);
            if (found != null)
            {
                CartonPowerBarView view = found.GetComponent<CartonPowerBarView>();
                if (view == null) view = found.gameObject.AddComponent<CartonPowerBarView>();
                view.FillFromRight = !usTeam;
                // No reposicionar root: solo garantizar hijo Fill vacío y cableado.
                EnsureCartonPowerBarFillChild(found as RectTransform, fillColor, emptyAtStart: true);
                WireCartonPowerBarImages(view);
                if (view.BackgroundImage != null) view.BackgroundImage.color = bgColor;
                return view;
            }

            RectTransform pileRt = null;
            if (usTeam && refs.PileUs != null) pileRt = refs.PileUs.Root;
            if (!usTeam && refs.PileThem != null) pileRt = refs.PileThem.Root;
            if (pileRt == null)
            {
                Transform t = root.Find(usTeam ? "Pile Us" : "Pile Them");
                if (t != null) pileRt = t as RectTransform;
            }

            Vector2 size = layout != null ? layout.CartonPowerBarSize : new Vector2(220f, 18f);
            Vector2 offset = layout != null ? layout.CartonPowerBarOffsetUnderPile : new Vector2(0f, -20f);
            Vector2 pos = Vector2.zero;
            if (pileRt != null)
            {
                // Debajo del montón: misma X, Y = pile bottom − offset.
                pos = pileRt.anchoredPosition + new Vector2(0f, -pileRt.sizeDelta.y * 0.5f) + offset;
            }

            RectTransform barRt = CreateRect(
                root, name,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos, size);
            Image bg = barRt.gameObject.AddComponent<Image>();
            bg.raycastTarget = false;
            bg.color = bgColor;

            Image fill = EnsureCartonPowerBarFillChild(barRt, fillColor, emptyAtStart: true);

            CartonPowerBarView created = barRt.gameObject.AddComponent<CartonPowerBarView>();
            created.BackgroundImage = bg;
            created.FillImage = fill;
            created.FillFromRight = !usTeam;
            return created;
        }

        /// <summary>Crea hijo Fill si falta; no mueve el root de la barra. Arranca vacío (ancho 0).</summary>
        private static Image EnsureCartonPowerBarFillChild(RectTransform barRt, Color fillColor, bool emptyAtStart)
        {
            if (barRt == null) return null;
            Transform fillT = barRt.Find("Fill");
            RectTransform fillRt;
            Image fill;
            if (fillT == null)
            {
                // Anclas iniciales en 0 (vacío); runtime ajusta con CartonPowerBarView.Apply.
                fillRt = CreateRect(
                    barRt, "Fill",
                    new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                    Vector2.zero, Vector2.zero);
                fill = fillRt.gameObject.AddComponent<Image>();
            }
            else
            {
                fillRt = fillT as RectTransform;
                fill = fillT.GetComponent<Image>();
                if (fill == null) fill = fillT.gameObject.AddComponent<Image>();
            }

            fill.raycastTarget = false;
            // Sin sprite, Filled no recorta: Simple + anchors en runtime.
            fill.type = Image.Type.Simple;
            fill.fillAmount = 0f;
            fill.color = fillColor;
            if (emptyAtStart && fillRt != null)
            {
                fillRt.anchorMin = new Vector2(0f, 0f);
                fillRt.anchorMax = new Vector2(0f, 1f);
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
                fillRt.pivot = new Vector2(0f, 0.5f);
            }
            return fill;
        }

        private static void WireCartonPowerBarImages(CartonPowerBarView view)
        {
            if (view == null) return;
            if (view.FillImage == null)
            {
                Transform fillT = view.transform.Find("Fill");
                if (fillT != null) view.FillImage = fillT.GetComponent<Image>();
            }
            if (view.BackgroundImage == null)
                view.BackgroundImage = view.GetComponent<Image>();
        }

        [MenuItem("Malandro/Ensure FX Debug SuperCaida Seat Buttons")]
        public static void EnsureFxDebugSuperCaidaSeatButtonsMenu()
        {
            EnsureFxDebugSuperCaidaSeatButtons();
            EditorUtility.DisplayDialog(
                "Malandro",
                "FX Debug Menu: 4 botones Super caída por asiento + Status.",
                "OK");
        }

        /// <summary>Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.EnsureFxDebugSuperCaidaSeatButtonsBatch</summary>
        public static void EnsureFxDebugSuperCaidaSeatButtonsBatch()
        {
            try
            {
                EnsureFxDebugSuperCaidaSeatButtons();
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogError(ex);
                EditorApplication.Exit(1);
            }
        }

        public static void EnsureFxDebugSuperCaidaSeatButtons()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CanvasPrefabPath);
            try
            {
                MatchUiRefs refs = root.GetComponent<MatchUiRefs>();
                if (refs == null) refs = root.GetComponentInChildren<MatchUiRefs>(true);
                MatchPresentationLibrary library = AssetDatabase.LoadAssetAtPath<MatchPresentationLibrary>(
                    "Assets/Resources/Malandro/MatchPresentationLibrary.asset");
                CharacterDefinition preview = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(
                    "Assets/Characters/Perro/Perro.asset");
                if (preview == null)
                    preview = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(
                        "Assets/Characters/Tio_borracho/Tio_borracho.asset");
                MatchFxDebugMenu menu = EnsureFxDebugMenu(root, refs, library, preview);
                if (refs != null)
                {
                    refs.FxDebugMenu = menu;
                    EditorUtility.SetDirty(refs);
                }
                PrefabUtility.SaveAsPrefabAsset(root, CanvasPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Malandro/Validate Match FX Refs")]
        public static void ValidateMatchFxRefsMenu()
        {
            string message;
            bool ok = ValidateMatchFxRefs(out message);
            if (ok)
                EditorUtility.DisplayDialog("Malandro FX", "OK: MatchCanvas tiene todas las referencias FX.", "OK");
            else
                EditorUtility.DisplayDialog("Malandro FX", message, "OK");
            if (!ok) Debug.LogError(message);
            else Debug.Log(message);
        }

        /// <summary>Batch: -executeMethod Malandro.Editor.MatchPrefabBuilder.ValidateMatchFxRefsBatch</summary>
        public static void ValidateMatchFxRefsBatch()
        {
            string message;
            if (!ValidateMatchFxRefs(out message))
            {
                Debug.LogError(message);
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log(message);
            EditorApplication.Exit(0);
        }

        public static bool ValidateMatchFxRefs(out string message)
        {
            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                message = "Falta MatchCanvas.prefab. Corre Malandro > Build Editable Match Prefabs.";
                return false;
            }

            MatchUiRefs refs = canvasPrefab.GetComponent<MatchUiRefs>();
            if (refs == null)
            {
                message = "MatchCanvas no tiene MatchUiRefs.";
                return false;
            }

            Dictionary<string, bool> present = new Dictionary<string, bool>
            {
                { "FxOverlayRoot", refs.FxOverlayRoot != null },
                { "FxBannerBg", refs.FxBannerBg != null },
                { "FxBannerPortrait", refs.FxBannerPortrait != null },
                { "FxBannerFrame", refs.FxBannerFrame != null },
                { "FxBannerLabel", refs.FxBannerLabel != null },
                { "FxCaidaImage", refs.FxCaidaImage != null },
                { "FxLimpiaRoot", refs.FxLimpiaRoot != null },
                { "FxLimpiaLabel", refs.FxLimpiaLabel != null }
            };

            List<string> missing = MatchFxRefsRules.MissingRequiredRefs(present);
            // Nodos en jerarquía
            string yaml = File.ReadAllText(CanvasPrefabPath);
            for (int i = 0; i < MatchFxRefsRules.RequiredFxNodeNames.Length; i++)
            {
                string node = MatchFxRefsRules.RequiredFxNodeNames[i];
                if (yaml.IndexOf("m_Name: " + node, System.StringComparison.Ordinal) < 0
                    && !missing.Contains(node))
                    missing.Add("nodo:" + node);
            }

            if (missing.Count > 0)
            {
                message = MatchFxRefsRules.FormatMissingMessage(missing);
                return false;
            }

            List<string> badFonts = CombatUiFontRules.FindNonBangersFontLines(yaml);
            if (badFonts.Count > 0)
            {
                message = CombatUiFontRules.FormatFontFailure(badFonts);
                return false;
            }

            // HandCard LANZAR/MANTENER
            string handYaml = File.Exists(HandCardPrefabPath) ? File.ReadAllText(HandCardPrefabPath) : string.Empty;
            List<string> badHandFonts = CombatUiFontRules.FindNonBangersFontLines(handYaml);
            if (badHandFonts.Count > 0)
            {
                message = "HandCard: " + CombatUiFontRules.FormatFontFailure(badHandFonts);
                return false;
            }

            message = "Validate Match FX Refs: OK ("
                      + MatchFxRefsRules.RequiredFxRefNames.Length
                      + " refs, Bangers en todos los Text de combate).";
            return true;
        }

        /// <summary>
        /// Solo editor: reposiciona nodos existentes con coords GM half-res.
        /// Nunca llamar desde Play / MalandroMatchView.
        /// </summary>
        public static void ResetLayoutToGmDefaults()
        {
            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                Debug.LogError("MatchCanvas prefab missing. Run Build Editable Match Prefabs first.");
                return;
            }

            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = root.GetComponent<MatchUiRefs>();
                MatchPresentationLibrary presentation = Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
                ApplyGmSeatLayout(refs, SeatId.Partner, refs != null ? refs.PartnerPortrait : null, refs != null ? refs.PartnerFrame : null);
                ApplyGmSeatLayout(refs, SeatId.RivalA, refs != null ? refs.RivalAPortrait : null, refs != null ? refs.RivalAFrame : null);
                ApplyGmSeatLayout(refs, SeatId.RivalB, refs != null ? refs.RivalBPortrait : null, refs != null ? refs.RivalBFrame : null);
                ApplyGmScoreLayout(refs != null ? refs.HpUsLabel : null, true);
                ApplyGmScoreLayout(refs != null ? refs.HpThemLabel : null, false);
                PlaceSeatChromeLocal(SeatId.Partner, refs != null ? refs.PartnerPortrait : null, refs != null ? refs.PartnerArrow : null, refs != null ? refs.PartnerThinkBubble : null, presentation);
                PlaceSeatChromeLocal(SeatId.RivalA, refs != null ? refs.RivalAPortrait : null, refs != null ? refs.RivalAArrow : null, refs != null ? refs.RivalAThinkBubble : null, presentation);
                PlaceSeatChromeLocal(SeatId.RivalB, refs != null ? refs.RivalBPortrait : null, refs != null ? refs.RivalBArrow : null, refs != null ? refs.RivalBThinkBubble : null, presentation);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            // No reinstanciar escena (MatchUiPersistenceRules.ResetLayoutMayReinstantiateScene = false).
            AssetDatabase.SaveAssets();
            Debug.Log("MatchPrefabBuilder: Reset layout to GM defaults (prefab only; scene preserved).");
        }

        private const string SuperCaidaBannerMaskPath =
            "Assets/Malandro/Content/Masks/SuperCaidaBannerMask.asset";
        private const string CaidaBgPath = "Assets/Art/VFX/Banners/caida/CAIDA_BG.png";
        private const string CaidaFramePath = "Assets/Art/VFX/Banners/caida/CAIDA_FRAME.png";
        private const string TioCharacterPath = "Assets/Characters/Tio_borracho/Tio_borracho.asset";

        /// <summary>
        /// Super caída: prefab propio SuperCaidaBanner + instancia anidada en MatchCanvas.
        /// </summary>
        public static void EnsureSuperCaidaBannerEditable()
        {
            SuperCaidaBannerBuilder.EnsureEditable();
        }

        private static void ConfigureCaidaBannerSprites()
        {
            string[] paths = { CaidaBgPath, CaidaFramePath };
            for (int i = 0; i < paths.Length; i++)
            {
                TextureImporter importer = AssetImporter.GetAtPath(paths[i]) as TextureImporter;
                if (importer == null) continue;
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }
                if (importer.maxTextureSize < 4096)
                {
                    importer.maxTextureSize = 4096;
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }
        }

        private static MaskDefinition EnsureSuperCaidaBannerMaskAsset()
        {
            MaskDefinition mask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(SuperCaidaBannerMaskPath);
            if (mask == null)
            {
                mask = ScriptableObject.CreateInstance<MaskDefinition>();
                mask.SourceKind = MaskSourceKind.GeneratedRoundedRect;
                mask.GenWidth = 720f;
                mask.GenHeight = 900f;
                mask.GenCornerRadius = 48f;
                mask.GenPixelsPerUnit = 1f;
                AssetDatabase.CreateAsset(mask, SuperCaidaBannerMaskPath);
            }

            mask.RebuildGeneratedSprite(persistAsSubAsset: true);
            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static MatchPresentationLibrary WireSuperCaidaBannerLibrary(MaskDefinition bannerMask)
        {
            MatchPresentationLibrary library =
                AssetDatabase.LoadAssetAtPath<MatchPresentationLibrary>(
                    "Assets/Resources/Malandro/MatchPresentationLibrary.asset");
            if (library == null) return null;

            Sprite bg = AssetDatabase.LoadAssetAtPath<Sprite>(CaidaBgPath);
            Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>(CaidaFramePath);

            if (library.SuperCaidaBanner == null)
                library.SuperCaidaBanner = new MatchBannerSet();
            library.SuperCaidaBanner.Background = bg;
            library.SuperCaidaBanner.Frame = frame;
            library.SuperCaidaBanner.Mask = bannerMask;
            if (string.IsNullOrEmpty(library.SuperCaidaBanner.DefaultTitle))
                library.SuperCaidaBanner.DefaultTitle = MatchFxMath.TitleSuperCaida;

            if (library.CaidaBanner == null)
                library.CaidaBanner = new MatchBannerSet();

            // Desenganchar banner_* viejos del set activo (assets se conservan en disco).
            library.BannerBg = null;
            library.BannerFrame = null;
            library.BannerPlayer = null;
            library.BannerPartner = null;
            library.BannerRivalA = null;
            library.BannerRivalB = null;
            library.BannerGeneric = null;
            if (library.Player != null) library.Player.KnockdownBanner = null;
            if (library.Partner != null) library.Partner.KnockdownBanner = null;
            if (library.RivalA != null) library.RivalA.KnockdownBanner = null;
            if (library.RivalB != null) library.RivalB.KnockdownBanner = null;
            library.CharacterBanners = System.Array.Empty<CharacterBannerEntry>();

            EditorUtility.SetDirty(library);
            return library;
        }

        private static void EnsureTioSuperCaidaFraming(MaskDefinition bannerMask)
        {
            CharacterDefinition tio = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(TioCharacterPath);
            if (tio == null || bannerMask == null) return;

            // Desenganchar KnockdownBanner legacy del pipeline Super caída (Tio usa MasterArt).
            tio.KnockdownBanner = null;

            CharacterMaskFraming existing = CharacterArtResolve.FindFraming(
                tio, bannerMask, CharacterArtSituation.SuperCaida);
            if (existing != null)
            {
                EditorUtility.SetDirty(tio);
                return;
            }

            List<CharacterMaskFraming> list = new List<CharacterMaskFraming>();
            if (tio.MaskFramings != null)
                list.AddRange(tio.MaskFramings);
            list.Add(new CharacterMaskFraming
            {
                Mask = bannerMask,
                Situation = CharacterArtSituation.SuperCaida,
                Offset = Vector2.zero,
                Zoom = 1f,
                RotationDegrees = 0f,
                FlipHorizontal = false,
                FlipVertical = false
            });
            tio.MaskFramings = list.ToArray();
            EditorUtility.SetDirty(tio);
        }

        private static CharacterPortraitMaskView EnsureBannerPortraitMask(
            Image bannerPortrait,
            MaskDefinition bannerMask,
            CharacterDefinition previewCharacter)
        {
            if (bannerPortrait == null) return null;
            RectTransform portraitRt = bannerPortrait.rectTransform;

            const string maskName = "Banner Mask";
            Transform existing = portraitRt.Find(maskName);
            GameObject maskGo;
            if (existing != null)
                maskGo = existing.gameObject;
            else
            {
                maskGo = new GameObject(maskName, typeof(RectTransform));
                maskGo.transform.SetParent(portraitRt, false);
                maskGo.transform.SetSiblingIndex(0);
            }

            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            if (existing == null)
            {
                // Randi posiciona desde la escena; defaults centrados ~mitad izquierda.
                maskRt.anchorMin = new Vector2(0.08f, 0.12f);
                maskRt.anchorMax = new Vector2(0.48f, 0.88f);
                maskRt.pivot = new Vector2(0.5f, 0.5f);
                maskRt.offsetMin = Vector2.zero;
                maskRt.offsetMax = Vector2.zero;
            }

            Image maskImage = maskGo.GetComponent<Image>();
            if (maskImage == null) maskImage = maskGo.AddComponent<Image>();
            maskImage.raycastTarget = false;
            maskImage.color = Color.white;
            maskImage.preserveAspect = false;
            if (bannerMask != null && bannerMask.ResolvedMaskSprite != null)
                maskImage.sprite = bannerMask.ResolvedMaskSprite;

            Mask uiMask = maskGo.GetComponent<Mask>();
            if (uiMask == null) uiMask = maskGo.AddComponent<Mask>();
            uiMask.showMaskGraphic = false;

            CharacterPortraitMaskView view = maskGo.GetComponent<CharacterPortraitMaskView>();
            if (view == null) view = maskGo.AddComponent<CharacterPortraitMaskView>();
            view.MaskRoot = maskRt;
            view.MaskImage = maskImage;
            view.UiMask = uiMask;
            view.DefaultMask = bannerMask;
            view.PreviewCharacter = previewCharacter;
            view.PreviewSituation = CharacterArtSituation.SuperCaida;
            view.CoverMask = true;
            // No tocar el Image del Banner Portrait como "legacy seat".
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("hideLegacyPortraitWhenActive").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform artT = maskRt.Find("Art");
            GameObject artGo;
            if (artT != null)
                artGo = artT.gameObject;
            else
            {
                artGo = new GameObject("Art", typeof(RectTransform));
                artGo.transform.SetParent(maskRt, false);
            }

            RectTransform artRt = artGo.GetComponent<RectTransform>();
            if (artT == null)
            {
                artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
                artRt.pivot = new Vector2(0.5f, 0.5f);
                artRt.anchoredPosition = Vector2.zero;
                artRt.sizeDelta = new Vector2(720f, 900f);
                artRt.localScale = Vector3.one;
            }

            Image artImage = artGo.GetComponent<Image>();
            if (artImage == null) artImage = artGo.AddComponent<Image>();
            artImage.raycastTarget = false;
            artImage.preserveAspect = true;
            artImage.maskable = true;

            view.ArtRect = artRt;
            view.ArtImage = artImage;
            view.RefreshPreview();
            return view;
        }

        private static MatchFxDebugMenu EnsureFxDebugMenu(
            GameObject canvasRoot,
            MatchUiRefs refs,
            MatchPresentationLibrary library,
            CharacterDefinition previewCharacter)
        {
            Transform existing = canvasRoot.transform.Find("FX Debug Menu");
            GameObject menuGo;
            if (existing != null)
                menuGo = existing.gameObject;
            else
            {
                menuGo = new GameObject("FX Debug Menu", typeof(RectTransform));
                menuGo.transform.SetParent(canvasRoot.transform, false);
                menuGo.transform.SetAsLastSibling();
            }

            RectTransform menuRt = menuGo.GetComponent<RectTransform>();
            menuRt.anchorMin = Vector2.zero;
            menuRt.anchorMax = Vector2.one;
            menuRt.offsetMin = Vector2.zero;
            menuRt.offsetMax = Vector2.zero;

            MatchFxDebugMenu menu = menuGo.GetComponent<MatchFxDebugMenu>();
            if (menu == null) menu = menuGo.AddComponent<MatchFxDebugMenu>();
            menu.Library = library;
            menu.PreviewCharacter = previewCharacter;
            menu.UiRefs = refs;
            menu.Layout = AssetDatabase.LoadAssetAtPath<MatchLayoutSettings>(SettingsPath);

            Transform panelT = menuGo.transform.Find("Panel");
            GameObject panelGo;
            if (panelT != null)
                panelGo = panelT.gameObject;
            else
            {
                panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
                panelGo.transform.SetParent(menuGo.transform, false);
            }

            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            if (panelT == null)
            {
                panelRt.anchorMin = new Vector2(0f, 1f);
                panelRt.anchorMax = new Vector2(0f, 1f);
                panelRt.pivot = new Vector2(0f, 1f);
                panelRt.anchoredPosition = new Vector2(24f, -24f);
                panelRt.sizeDelta = new Vector2(220f, 120f);
            }

            Image panelImg = panelGo.GetComponent<Image>();
            if (panelImg != null)
                panelImg.color = new Color(0.05f, 0.08f, 0.1f, 0.85f);

            if (panelT == null)
                panelRt.sizeDelta = new Vector2(560f, 1118f);
            else if (panelRt.sizeDelta.y < 1118f)
                panelRt.sizeDelta = new Vector2(Mathf.Max(560f, panelRt.sizeDelta.x), 1118f);

            Font font = LoadHudFont();
            menu.Panel = panelGo;
            menu.StatusLabel = EnsureFxDebugStatusLabel(panelGo, font);
            menu.SuperCaidaPlayerButton = EnsureFxDebugSeatButton(
                panelGo, "Super Caida Jugador Button", MatchFxDebugMath.ButtonLabel(MatchFxDebugSeatRole.Player),
                new Vector2(0.06f, 0.832558f), new Vector2(0.94f, 0.930233f), font);
            menu.SuperCaidaPartnerButton = EnsureFxDebugSeatButton(
                panelGo, "Super Caida Companero Button", MatchFxDebugMath.ButtonLabel(MatchFxDebugSeatRole.Partner),
                new Vector2(0.06f, 0.720931f), new Vector2(0.94f, 0.818605f), font);
            menu.SuperCaidaRival1Button = EnsureFxDebugSeatButton(
                panelGo, "Super Caida Rival1 Button", MatchFxDebugMath.ButtonLabel(MatchFxDebugSeatRole.Rival1),
                new Vector2(0.06f, 0.609302f), new Vector2(0.94f, 0.706977f), font);
            menu.SuperCaidaRival2Button = EnsureFxDebugSeatButton(
                panelGo, "Super Caida Rival2 Button", MatchFxDebugMath.ButtonLabel(MatchFxDebugSeatRole.Rival2),
                new Vector2(0.06f, 0.497674f), new Vector2(0.94f, 0.595348f), font);
            menu.RandomizeItemsButton = EnsureFxDebugSeatButton(
                panelGo, "Randomizar Items Button", "Randomizar ítems",
                new Vector2(0.06f, 0.4f), new Vector2(0.94f, 0.483721f), font);
            menu.WinMatchButton = EnsureFxDebugSeatButton(
                panelGo, "Ganar Partida Button", "Ganar partida",
                new Vector2(0.06f, 0.203935f), new Vector2(0.94f, 0.288015f), font);
            menu.LoseMatchButton = EnsureFxDebugSeatButton(
                panelGo, "Perder Partida Button", "Perder partida",
                new Vector2(0.06f, 0.109123f), new Vector2(0.94f, 0.193202f), font);

            menu.LowHealthButton = EnsureFxDebugSeatButton(
                panelGo, "Vida 10 Button", "Vida 10",
                new Vector2(0.06f, 0.014311f), new Vector2(0.94f, 0.09839f), font);

            // Legacy single button: hide if seat buttons exist (keep object for refs).
            Transform legacyBtn = panelGo.transform.Find("Super Caida Button");
            if (legacyBtn != null)
            {
                menu.SuperCaidaButton = legacyBtn.GetComponent<Button>();
                legacyBtn.gameObject.SetActive(false);
            }

            panelGo.SetActive(false);
            // En Edit Mode el menú root queda activo; Panel off hasta F5 en Play.
            menuGo.SetActive(true);
            menu.EnsureOnTop();
            return menu;
        }

        private static Text EnsureFxDebugStatusLabel(GameObject panelGo, Font font)
        {
            Transform t = panelGo.transform.Find("Status");
            GameObject go;
            if (t != null)
                go = t.gameObject;
            else
            {
                go = new GameObject("Status", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(panelGo.transform, false);
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.06f, 0.316279f);
            rt.anchorMax = new Vector2(0.94f, 0.386046f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text text = go.GetComponent<Text>();
            if (font != null) text.font = font;
            text.text = string.Empty;
            text.alignment = TextAnchor.UpperLeft;
            text.color = new Color(1f, 0.85f, 0.4f, 1f);
            text.fontSize = 28;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button EnsureFxDebugSeatButton(
            GameObject panelGo,
            string objectName,
            string labelText,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Font font)
        {
            Transform t = panelGo.transform.Find(objectName);
            GameObject go;
            if (t != null)
                go = t.gameObject;
            else
            {
                go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(panelGo.transform, false);
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            if (img != null)
                img.color = new Color(0.72f, 0.3f, 0.28f, 1f);

            Button button = go.GetComponent<Button>();
            Transform labelT = go.transform.Find("Label");
            GameObject labelGo;
            if (labelT != null)
                labelGo = labelT.gameObject;
            else
            {
                labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                labelGo.transform.SetParent(go.transform, false);
            }

            RectTransform labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            Text label = labelGo.GetComponent<Text>();
            if (label != null)
            {
                if (font != null) label.font = font;
                label.text = labelText;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = Color.white;
                label.fontSize = 32;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 22;
                label.resizeTextMaxSize = 36;
                label.raycastTarget = false;
            }

            go.SetActive(true);
            return button;
        }

        /// <summary>
        /// Solo editor: asegura Portrait Mask + Art bajo cada asiento.
        /// Orden: Mask detrás de Light; no mueve Back/Light/asientos existentes.
        /// </summary>
        public static void EnsurePortraitMaskRootsEditable()
        {
            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                Debug.LogError("Falta MatchCanvas.prefab. Usa Build Editable Match Prefabs (crear inicial).");
                return;
            }

            MaskDefinition defaultMask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                "Assets/Malandro/Content/Masks/PortraitRoundedRect.asset");

            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject rootGo = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = rootGo.GetComponent<MatchUiRefs>();
                if (refs == null)
                {
                    Debug.LogError("MatchCanvas sin MatchUiRefs.");
                    return;
                }

                CharacterDefinition tioPreview = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(
                    "Assets/Characters/Tio_borracho/Tio_borracho.asset");
                CharacterDefinition perroPreview = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(
                    "Assets/Characters/Perro/Perro.asset");
                // Partner = Seat B (Perro). RivalA = preview Tío. Edit Mode no debe quedar blanco.
                refs.PartnerPortraitMask = EnsureOnePortraitMask(
                    refs.PartnerPortrait, "Portrait Mask", defaultMask, perroPreview);
                refs.RivalAPortraitMask = EnsureOnePortraitMask(
                    refs.RivalAPortrait, "Portrait Mask", defaultMask, tioPreview);
                refs.RivalBPortraitMask = EnsureOnePortraitMask(
                    refs.RivalBPortrait, "Portrait Mask", defaultMask, null);
                EditorUtility.SetDirty(refs);
                PrefabUtility.SaveAsPrefabAsset(rootGo, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }

            AssetDatabase.SaveAssets();
        }

        private static CharacterPortraitMaskView EnsureOnePortraitMask(
            Image portrait,
            string maskName,
            MaskDefinition defaultMask,
            CharacterDefinition previewCharacter)
        {
            if (portrait == null) return null;
            RectTransform seatRt = portrait.rectTransform;

            Transform existing = seatRt.Find(maskName);
            GameObject maskGo;
            if (existing != null)
                maskGo = existing.gameObject;
            else
            {
                maskGo = new GameObject(maskName, typeof(RectTransform));
                maskGo.transform.SetParent(seatRt, false);
                // Primera hija: detrás de Light/Arrow/Think.
                maskGo.transform.SetSiblingIndex(0);
            }

            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            // Solo setear stretch si es nodo nuevo (anchored vacío típico).
            if (existing == null)
            {
                maskRt.anchorMin = Vector2.zero;
                maskRt.anchorMax = Vector2.one;
                maskRt.pivot = new Vector2(0.5f, 0.5f);
                maskRt.offsetMin = new Vector2(80f, 120f);
                maskRt.offsetMax = new Vector2(-80f, -80f);
            }

            Image maskImage = maskGo.GetComponent<Image>();
            if (maskImage == null) maskImage = maskGo.AddComponent<Image>();
            maskImage.raycastTarget = false;
            maskImage.color = Color.white;
            maskImage.preserveAspect = false;
            if (defaultMask != null && defaultMask.ResolvedMaskSprite != null)
                maskImage.sprite = defaultMask.ResolvedMaskSprite;

            Mask uiMask = maskGo.GetComponent<Mask>();
            if (uiMask == null) uiMask = maskGo.AddComponent<Mask>();
            uiMask.showMaskGraphic = false;

            CharacterPortraitMaskView view = maskGo.GetComponent<CharacterPortraitMaskView>();
            if (view == null) view = maskGo.AddComponent<CharacterPortraitMaskView>();
            view.MaskRoot = maskRt;
            view.MaskImage = maskImage;
            view.UiMask = uiMask;
            view.DefaultMask = defaultMask;
            view.PreviewCharacter = previewCharacter;
            view.CoverMask = true;
            view.BindLegacyPortrait(portrait);

            Transform artT = maskRt.Find("Art");
            GameObject artGo;
            if (artT != null)
                artGo = artT.gameObject;
            else
            {
                artGo = new GameObject("Art", typeof(RectTransform));
                artGo.transform.SetParent(maskRt, false);
            }

            RectTransform artRt = artGo.GetComponent<RectTransform>();
            if (artT == null)
            {
                artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
                artRt.pivot = new Vector2(0.5f, 0.5f);
                artRt.anchoredPosition = Vector2.zero;
                artRt.sizeDelta = new Vector2(480f, 480f);
                artRt.localScale = Vector3.one;
            }

            Image artImage = artGo.GetComponent<Image>();
            if (artImage == null) artImage = artGo.AddComponent<Image>();
            artImage.raycastTarget = false;
            artImage.preserveAspect = true;
            artImage.maskable = true;

            view.ArtRect = artRt;
            view.ArtImage = artImage;

            if (previewCharacter != null)
                view.RefreshPreview();
            else
                view.Apply(null, false);

            return view;
        }

        /// <summary>
        /// Solo editor: asegura Back/Light/Arrow/Think si faltan.
        /// No reposiciona nodos existentes ni llama ResetLayout.
        /// </summary>
        public static void EnsureSeatChromeEditable()
        {
            if (MatchUiPersistenceRules.EnsureSeatChromeMayCallResetLayout())
                Debug.LogError("MatchUiPersistenceRules violation: Ensure no debe resetear layout.");

            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                Debug.LogError("Falta MatchCanvas.prefab. Usa Build Editable Match Prefabs (crear inicial).");
                return;
            }

            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject rootGo = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = rootGo.GetComponent<MatchUiRefs>();
                RectTransform root = refs != null ? refs.CanvasRoot : rootGo.GetComponent<RectTransform>();
                MatchPresentationLibrary presentation = Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
                UpgradeOneSeat(root, refs, SeatId.Partner, presentation);
                UpgradeOneSeat(root, refs, SeatId.RivalA, presentation);
                UpgradeOneSeat(root, refs, SeatId.RivalB, presentation);
                PrefabUtility.SaveAsPrefabAsset(rootGo, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }

            // No abrir/guardar escena: preserva overrides del diseñador en MalandroMatch.unity.
            AssetDatabase.SaveAssets();
        }

        private static void UpgradeOneSeat(RectTransform root, MatchUiRefs refs, SeatId seat, MatchPresentationLibrary presentation)
        {
            if (refs == null || root == null) return;
            Image portrait = null;
            Image frame = null, light = null, arrow = null, think = null;
            switch (seat)
            {
                case SeatId.Partner:
                    portrait = refs.PartnerPortrait; frame = refs.PartnerFrame; light = refs.PartnerLight;
                    arrow = refs.PartnerArrow; think = refs.PartnerThinkBubble; break;
                case SeatId.RivalA:
                    portrait = refs.RivalAPortrait; frame = refs.RivalAFrame; light = refs.RivalALight;
                    arrow = refs.RivalAArrow; think = refs.RivalAThinkBubble; break;
                default:
                    portrait = refs.RivalBPortrait; frame = refs.RivalBFrame; light = refs.RivalBLight;
                    arrow = refs.RivalBArrow; think = refs.RivalBThinkBubble; break;
            }
            if (portrait == null) return;

            CharacterArtSet art = presentation != null ? presentation.GetCharacter(seat) : null;
            string seatName = portrait.rectTransform.gameObject.name;
            Sprite backSp = art != null && art.PanelBack != null ? art.PanelBack
                : (presentation != null ? (seat == SeatId.Partner ? presentation.FrameAlly : presentation.FrameRival) : null);
            Sprite lightSp = art != null && art.PanelLight != null ? art.PanelLight
                : (presentation != null ? (seat == SeatId.Partner ? presentation.LightAlly : presentation.LightRival) : null);
            Sprite arrowSp = art != null && art.PanelArrow != null ? art.PanelArrow
                : (presentation != null ? (seat == SeatId.Partner ? presentation.ArrowAlly : presentation.ArrowRival) : null);
            Sprite thinkSp = presentation != null ? presentation.ThinkBubble : null;

            if (frame == null)
            {
                Transform existing = root.Find(seatName + " Back");
                if (existing != null) frame = existing.GetComponent<Image>();
            }
            if (frame == null)
            {
                RectTransform backRt = CreateRect(root, seatName + " Back", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.one);
                frame = backRt.gameObject.AddComponent<Image>();
                frame.raycastTarget = false;
                frame.preserveAspect = false;
                backRt.SetSiblingIndex(portrait.transform.GetSiblingIndex());
            }
            if (backSp != null) frame.sprite = backSp;

            if (light == null)
            {
                Transform t = portrait.transform.Find("Light");
                if (t != null) light = t.GetComponent<Image>();
            }
            if (light == null)
            {
                RectTransform lightRt = CreateFull(portrait.rectTransform, "Light");
                light = lightRt.gameObject.AddComponent<Image>();
                light.raycastTarget = false;
                light.preserveAspect = false;
            }
            if (lightSp != null) light.sprite = lightSp;
            light.enabled = light.sprite != null;

            if (arrow == null)
            {
                Transform t = portrait.transform.Find("Arrow");
                if (t != null) arrow = t.GetComponent<Image>();
            }
            if (arrow == null)
            {
                RectTransform arrowRt = CreateRect(portrait.rectTransform, "Arrow", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(49, 61));
                arrow = arrowRt.gameObject.AddComponent<Image>();
                arrow.raycastTarget = false;
                arrow.preserveAspect = true;
            }
            if (arrowSp != null) arrow.sprite = arrowSp;
            arrow.enabled = false;

            if (think == null)
            {
                Transform t = portrait.transform.Find("Think");
                if (t != null) think = t.GetComponent<Image>();
            }
            if (think == null)
            {
                RectTransform thinkRt = CreateRect(portrait.rectTransform, "Think", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(151, 126));
                think = thinkRt.gameObject.AddComponent<Image>();
                think.raycastTarget = false;
                think.preserveAspect = true;
            }
            if (thinkSp != null) think.sprite = thinkSp;
            think.enabled = false;

            switch (seat)
            {
                case SeatId.Partner:
                    refs.PartnerFrame = frame; refs.PartnerLight = light; refs.PartnerArrow = arrow; refs.PartnerThinkBubble = think; break;
                case SeatId.RivalA:
                    refs.RivalAFrame = frame; refs.RivalALight = light; refs.RivalAArrow = arrow; refs.RivalAThinkBubble = think; break;
                default:
                    refs.RivalBFrame = frame; refs.RivalBLight = light; refs.RivalBArrow = arrow; refs.RivalBThinkBubble = think; break;
            }
        }

        private static void ApplyGmSeatLayout(MatchUiRefs refs, SeatId seat, Image portrait, Image frame)
        {
            if (portrait == null) return;
            float gx, gy, w, h;
            SeatHudLayoutMath.GetSeatRect(seat, false, out gx, out gy, out w, out h);
            float ux, uy;
            SeatHudLayoutMath.ToUnityTopLeft(gx, gy, out ux, out uy);
            RectTransform rt = portrait.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(ux, uy);
            rt.sizeDelta = new Vector2(w, h);
            if (frame != null)
            {
                RectTransform br = frame.rectTransform;
                br.anchorMin = br.anchorMax = new Vector2(0f, 1f);
                br.pivot = new Vector2(0f, 1f);
                br.anchoredPosition = new Vector2(ux, uy);
                br.sizeDelta = new Vector2(w, h);
                br.SetSiblingIndex(rt.GetSiblingIndex());
            }
        }

        private static void ApplyGmScoreLayout(Text hpLabel, bool us)
        {
            if (hpLabel == null) return;
            RectTransform square = hpLabel.rectTransform.parent as RectTransform;
            RectTransform panel = square != null ? square.parent as RectTransform : null;
            if (panel == null) return;
            float gx = us ? SeatHudLayoutMath.ScoreUsX : SeatHudLayoutMath.ScoreThemX;
            float gy = us ? SeatHudLayoutMath.ScoreUsY : SeatHudLayoutMath.ScoreThemY;
            float ux, uy;
            SeatHudLayoutMath.ToUnityTopLeft(gx, gy, out ux, out uy);
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(ux, uy);
            panel.sizeDelta = new Vector2(SeatHudLayoutMath.ScoreW, SeatHudLayoutMath.ScoreH);
            if (square == null) return;
            float sx = us ? SeatHudLayoutMath.ScoreSquareUsX : SeatHudLayoutMath.ScoreSquareThemX;
            float sy = us ? SeatHudLayoutMath.ScoreSquareUsY : SeatHudLayoutMath.ScoreSquareThemY;
            float sux, suy;
            SeatHudLayoutMath.ToUnityTopLeft(sx, sy, out sux, out suy);
            square.anchorMin = square.anchorMax = new Vector2(0f, 1f);
            square.pivot = new Vector2(0f, 1f);
            square.anchoredPosition = new Vector2(sux, suy);
            square.sizeDelta = new Vector2(SeatHudLayoutMath.ScoreSquareW, SeatHudLayoutMath.ScoreSquareH);
        }

        private static void PlaceSeatChromeLocal(SeatId seat, Image portrait, Image arrow, Image think, MatchPresentationLibrary presentation)
        {
            if (portrait == null) return;
            RectTransform seatRt = portrait.rectTransform;
            float w = seatRt.sizeDelta.x;
            float h = seatRt.sizeDelta.y;
            if (arrow != null)
            {
                float ax, ay;
                SeatHudLayoutMath.GetArrowLocalTopLeft(seat, w, h, out ax, out ay);
                RectTransform art = arrow.rectTransform;
                art.anchorMin = art.anchorMax = new Vector2(0f, 1f);
                art.pivot = new Vector2(0f, 1f);
                art.anchoredPosition = new Vector2(ax, -ay);
                art.sizeDelta = new Vector2(SeatHudLayoutMath.ArrowW, SeatHudLayoutMath.ArrowH);
            }
            if (think != null)
            {
                float tx, ty;
                bool mirror;
                SeatHudLayoutMath.GetThinkLocalTopLeft(seat, w, out tx, out ty, out mirror);
                float bw = SeatHudLayoutMath.ThinkBubbleNativeW * SeatHudLayoutMath.ThinkScale;
                float bh = SeatHudLayoutMath.ThinkBubbleNativeH * SeatHudLayoutMath.ThinkScale;
                RectTransform tr = think.rectTransform;
                if (mirror)
                {
                    tr.anchorMin = tr.anchorMax = new Vector2(1f, 1f);
                    tr.pivot = new Vector2(1f, 1f);
                    tr.anchoredPosition = new Vector2(-(w - tx), -ty);
                    tr.localScale = new Vector3(-1f, 1f, 1f);
                }
                else
                {
                    tr.anchorMin = tr.anchorMax = new Vector2(0f, 1f);
                    tr.pivot = new Vector2(0f, 1f);
                    tr.anchoredPosition = new Vector2(tx, -ty);
                    tr.localScale = Vector3.one;
                }
                tr.sizeDelta = new Vector2(bw, bh);
            }
        }

        public static void BuildAll()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath) != null;
            BuildAll(forceFullCanvasRegen: !exists);
        }

        /// <param name="forceFullCanvasRegen">
        /// true solo cuando no hay prefab (o confirmación destructiva futura).
        /// false = no regenera MatchCanvas; solo asegura nodos faltantes y cablea sin destruir escena.
        /// </param>
        public static void BuildAll(bool forceFullCanvasRegen)
        {
            Directory.CreateDirectory(CombatFolder.Replace("Assets/", Application.dataPath + "/"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Resources/Malandro"));

            MatchLayoutSettings settings = EnsureSettings();
            Font font = LoadHudFont();
            MatchPresentationLibrary presentation = Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
            if (presentation == null)
                presentation = MatchPresentationLibraryBuilder.Build();

            if (!File.Exists(HandCardPrefabPath.Replace("Assets/", Application.dataPath + "/"))
                || AssetDatabase.LoadAssetAtPath<GameObject>(HandCardPrefabPath) == null)
            {
                GameObject handCard = BuildHandCardPrefab(settings, font);
                PrefabUtility.SaveAsPrefabAsset(handCard, HandCardPrefabPath);
                Object.DestroyImmediate(handCard);
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(TableCardPrefabPath) == null)
            {
                GameObject tableCard = BuildTableCardPrefab(settings);
                PrefabUtility.SaveAsPrefabAsset(tableCard, TableCardPrefabPath);
                Object.DestroyImmediate(tableCard);
            }

            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null || forceFullCanvasRegen)
            {
                GameObject canvas = BuildMatchCanvas(settings, font, presentation);
                PrefabUtility.SaveAsPrefabAsset(canvas, CanvasPrefabPath);
                Object.DestroyImmediate(canvas);
                WireSceneReinstantiate(
                    settings,
                    AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath),
                    AssetDatabase.LoadAssetAtPath<GameObject>(HandCardPrefabPath),
                    AssetDatabase.LoadAssetAtPath<GameObject>(TableCardPrefabPath));
            }
            else
            {
                EnsureExistingCanvasNodesWithoutMoving(presentation);
                // No WireScene: no destruir ni reescribir MalandroMatch.unity / overrides.
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("MatchPrefabBuilder: BuildAll listo (forceFullCanvasRegen=" + forceFullCanvasRegen + ").");
        }

        /// <summary>
        /// Crea Powerups / Piles solo si faltan; nunca reescribe RectTransform de nodos existentes.
        /// </summary>
        private static void EnsureExistingCanvasNodesWithoutMoving(MatchPresentationLibrary presentation)
        {
            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null) return;
            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject rootGo = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = rootGo.GetComponent<MatchUiRefs>();
                RectTransform root = refs != null && refs.CanvasRoot != null
                    ? refs.CanvasRoot
                    : rootGo.GetComponent<RectTransform>();
                EnsurePowerupsExist(root, presentation);
                EnsurePilesExist(root);
                PrefabUtility.SaveAsPrefabAsset(rootGo, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }
        }

        /// <summary>Unity -batchmode -executeMethod Malandro.Editor.MatchPrefabBuilder.BuildAllBatch</summary>
        public static void BuildAllBatch()
        {
            try
            {
                CardArtLibraryBuilder.Build();
                MatchPresentationLibraryBuilder.Build();
                // Batch nunca fuerza regen destructiva si el prefab ya existe.
                BuildAll(forceFullCanvasRegen: false);
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        private static MatchLayoutSettings EnsureSettings()
        {
            MatchLayoutSettings settings = AssetDatabase.LoadAssetAtPath<MatchLayoutSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<MatchLayoutSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static Font LoadHudFont()
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(CombatUiFontRules.BangersAssetPath);
            if (font == null)
                Debug.LogError("Falta " + CombatUiFontRules.BangersAssetPath + " — no usar LegacyRuntime/Arial en combate.");
            return font;
        }

        private static GameObject BuildHandCardPrefab(MatchLayoutSettings s, Font font)
        {
            float size = s.CardSize;
            GameObject root = new GameObject("HandCard", typeof(RectTransform), typeof(HandCardView));
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

            // Transparent root image removed — Face handles raycast.
            Image rootImg = root.AddComponent<Image>();
            rootImg.color = new Color(0, 0, 0, 0);
            rootImg.raycastTarget = false;

            RectTransform shadow = CreateChild(rect, "Shadow", s.HandShadowOffset, new Vector2(size, size));
            Image shadowImg = shadow.gameObject.AddComponent<Image>();
            shadowImg.color = Color.black;
            shadowImg.preserveAspect = true;
            shadowImg.raycastTarget = false;

            RectTransform face = CreateChild(rect, "Face", Vector2.zero, new Vector2(size, size));
            Stretch(face);
            Image faceImg = face.gameObject.AddComponent<Image>();
            faceImg.preserveAspect = true;
            faceImg.raycastTarget = true;
            CardHandTag tag = face.gameObject.AddComponent<CardHandTag>();

            RectTransform glow = CreateChild(rect, "HoldGlow", Vector2.zero, s.HoldGlowSize);
            glow.pivot = s.HoldSpritePivot;
            Image glowImg = glow.gameObject.AddComponent<Image>();
            glowImg.preserveAspect = false;
            glowImg.raycastTarget = false;
            glowImg.enabled = false;

            RectTransform front = CreateChild(rect, "HoldFront", Vector2.zero, s.HoldGlowSize);
            front.pivot = s.HoldSpritePivot;
            Image frontImg = front.gameObject.AddComponent<Image>();
            frontImg.preserveAspect = false;
            frontImg.raycastTarget = false;
            frontImg.enabled = false;

            Text throwLabel = CreateBannerLabel(front, "ThrowLabel", "LANZAR", font,
                new Vector2(118f * s.GmScale, 502f * s.GmScale),
                new Vector2(296f * s.GmScale, 104f * s.GmScale), 104f, s.HoldSpritePivot);
            throwLabel.enabled = false;
            Text holdLabel = CreateBannerLabel(front, "HoldLabel", "MANTENER", font,
                new Vector2(292f * s.GmScale, 334f * s.GmScale),
                new Vector2(470f * s.GmScale, 100f * s.GmScale), 44f, s.HoldSpritePivot);
            holdLabel.enabled = false;

            shadow.SetSiblingIndex(0);
            glow.SetSiblingIndex(1);
            face.SetSiblingIndex(2);
            front.SetSiblingIndex(3);

            HandCardView view = root.GetComponent<HandCardView>();
            view.Rect = rect;
            view.Face = faceImg;
            view.Shadow = shadowImg;
            view.ShadowRect = shadow;
            view.Glow = glowImg;
            view.GlowRect = glow;
            view.Front = frontImg;
            view.FrontRect = front;
            view.ThrowLabel = throwLabel;
            view.ThrowRect = throwLabel.rectTransform;
            view.HoldLabel = holdLabel;
            view.HoldRect = holdLabel.rectTransform;
            view.Tag = tag;
            return root;
        }

        private static GameObject BuildTableCardPrefab(MatchLayoutSettings s)
        {
            float size = s.CardSize;
            GameObject root = new GameObject("TableCard", typeof(RectTransform));
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

            RectTransform shadow = CreateChild(rect, "Shadow", s.TableShadowOffset, new Vector2(size, size));
            Image shadowImg = shadow.gameObject.AddComponent<Image>();
            shadowImg.color = Color.black;
            shadowImg.preserveAspect = true;
            shadowImg.raycastTarget = false;

            RectTransform face = CreateChild(rect, "Face", Vector2.zero, new Vector2(size, size));
            Image faceImg = face.gameObject.AddComponent<Image>();
            faceImg.preserveAspect = true;
            faceImg.raycastTarget = false;
            return root;
        }

        private static GameObject BuildMatchCanvas(MatchLayoutSettings s, Font font, MatchPresentationLibrary presentation)
        {
            GameObject canvasObject = new GameObject("MatchCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MatchUiRefs));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(3840, 2160);
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform root = canvasObject.GetComponent<RectTransform>();
            MatchUiRefs refs = canvasObject.GetComponent<MatchUiRefs>();
            refs.CanvasRoot = root;
            refs.Canvas = canvas;

            // Arena
            RectTransform floor = CreateFull(root, "Arena Floor");
            refs.ArenaFloor = floor.gameObject.AddComponent<Image>();
            refs.ArenaFloor.raycastTarget = false;
            refs.ArenaFloor.preserveAspect = false;
            if (presentation != null && presentation.FloorBackgrounds != null && presentation.FloorBackgrounds.Length > 0)
                refs.ArenaFloor.sprite = presentation.FloorBackgrounds[0];
            else refs.ArenaFloor.color = Felt;

            RectTransform tableBg = CreateFull(root, "Arena Table");
            refs.ArenaTable = tableBg.gameObject.AddComponent<Image>();
            refs.ArenaTable.raycastTarget = false;
            refs.ArenaTable.preserveAspect = false;
            if (presentation != null && presentation.TableOverlays != null && presentation.TableOverlays.Length > 0)
                refs.ArenaTable.sprite = presentation.TableOverlays[0];
            else refs.ArenaTable.color = new Color(0.1f, 0.22f, 0.18f, 0.35f);

            BuildScore(root, refs, true, font, presentation);
            BuildScore(root, refs, false, font, presentation);
            BuildOrRefreshPiles(root, refs, presentation, s);
            BuildOrRefreshDamageFeedback(root, refs);

            BuildSeatFull(root, refs, SeatId.Partner, presentation);
            BuildSeatFull(root, refs, SeatId.RivalA, presentation);
            BuildSeatFull(root, refs, SeatId.RivalB, presentation);

            // Orígenes de lanzamiento editables (GM: compañero izq, rivales der, jugador mano).
            refs.ThrowOriginPartner = CreateThrowOrigin(refs.PartnerPortrait.rectTransform, "Throw Origin", new Vector2(0.5f, 0f), new Vector2(80f, 160f));
            refs.ThrowOriginRivalA = CreateThrowOrigin(refs.RivalAPortrait.rectTransform, "Throw Origin", new Vector2(0.5f, 0f), new Vector2(-80f, 120f));
            refs.ThrowOriginRivalB = CreateThrowOrigin(refs.RivalBPortrait.rectTransform, "Throw Origin", new Vector2(0.5f, 0f), new Vector2(-80f, 120f));

            BuildPowerups(root, presentation);

            float mesaY = 1080f - (2160f * s.MesaYNorm);
            float spacing = s.MesaSpacing;
            float cardSize = s.CardSize;
            float gridSize = spacing * 2f + cardSize;
            refs.TableGrid = CreateRect(root, "Playable 3x3", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0, mesaY), new Vector2(gridSize, gridSize));
            refs.TableSlots = new RectTransform[9];
            for (int fila = -1; fila <= 1; fila++)
            {
                for (int col = -1; col <= 1; col++)
                {
                    int index = (fila + 1) * 3 + (col + 1);
                    float x = col * spacing;
                    float y = -fila * spacing;
                    refs.TableSlots[index] = CreateRect(refs.TableGrid, "Slot " + index,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(x, y), new Vector2(cardSize, cardSize));
                }
            }

            RectTransform history = CreatePanel(root, "History", new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(0, 0.5f), new Vector2(620, 0), new Vector2(560, 720), new Color(0.04f, 0.08f, 0.07f, 0.88f));
            refs.HistoryPanelRoot = history.gameObject;
            AddText(history, "History title", "Historial", 28, Gold, TextAnchor.MiddleLeft, font,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -28), new Vector2(400, 48));
            refs.HistoryLabel = AddText(history, "History body", "", 24, Ivory, TextAnchor.UpperLeft, font,
                new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            refs.HistoryLabel.rectTransform.offsetMin = new Vector2(28, 24);
            refs.HistoryLabel.rectTransform.offsetMax = new Vector2(-28, -80);
            refs.HistoryPanelRoot.SetActive(false);

            float handY = 1080f - (2160f * s.HandYNorm);
            refs.HandContent = CreateRect(root, "Hand cards", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0, handY), new Vector2(2800, 640));
            // Marker visual del slot hold (editable); runtime usa fórmula + marker si se mueve.
            refs.HoldSlotMarker = CreateRect(refs.HandContent, "Hold Slot Marker",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(s.HandSpacing * 2.85f, s.HoldSlotLift), new Vector2(cardSize, cardSize));
            refs.ThrowOriginPlayer = CreateThrowOrigin(refs.HandContent, "Throw Origin Player",
                new Vector2(0.5f, 0.5f), Vector2.zero);

            refs.FeedbackLabel = AddText(root, "Feedback", "", 28, Ivory, TextAnchor.MiddleCenter, font,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(1800, 64));
            refs.FeedbackLabel.color = new Color(Ivory.r, Ivory.g, Ivory.b, 0.85f);

            refs.PauseOverlay = new GameObject("Pause overlay", typeof(RectTransform), typeof(Image));
            refs.PauseOverlay.transform.SetParent(root, false);
            Stretch(refs.PauseOverlay.GetComponent<RectTransform>());
            Image dim = refs.PauseOverlay.GetComponent<Image>();
            dim.color = new Color(0.015f, 0.035f, 0.03f, 0.82f);
            dim.raycastTarget = true;
            RectTransform pauseModal = CreatePanel(refs.PauseOverlay.transform, "Pause modal", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 720), PanelDark);
            AddText(pauseModal, "Pause title", "Pausa", 56, Gold, TextAnchor.MiddleCenter, font,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(800, 80));
            AddText(pauseModal, "Pause hint", "Escape para continuar", 28, Ivory, TextAnchor.MiddleCenter, font,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -136), new Vector2(800, 56));
            refs.HistoryToggleButton = CreateButton(pauseModal, "History toggle", "Historial", Gold, font,
                new Vector2(0, 80), new Vector2(640, 96));
            refs.HistoryToggleLabel = refs.HistoryToggleButton.GetComponentInChildren<Text>();
            refs.RestartButton = CreateButton(pauseModal, "Restart", "Nueva partida", Red, font,
                new Vector2(0, -40), new Vector2(440, 96));
            refs.ResumeButton = CreateButton(pauseModal, "Resume", "Continuar", new Color(0.36f, 0.64f, 0.44f), font,
                new Vector2(0, -160), new Vector2(440, 96));
            refs.PauseOverlay.SetActive(false);

            refs.FlightLayerRoot = CreateFull(root, "Card flights");
            BuildFxOverlayShell(root, refs, font);

            refs.CursorRect = CreateRect(root, "Cursor", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.15f, 0.85f), Vector2.zero, new Vector2(128, 128));
            refs.CursorImage = refs.CursorRect.gameObject.AddComponent<Image>();
            refs.CursorImage.preserveAspect = true;
            refs.CursorImage.raycastTarget = false;
            if (presentation != null && presentation.CursorPointer != null)
                refs.CursorImage.sprite = presentation.CursorPointer;
            refs.CursorRect.SetAsLastSibling();

            return canvasObject;
        }

        private static void BuildFxOverlayShell(RectTransform root, MatchUiRefs refs, Font font)
        {
            RectTransform fxRoot = CreateFull(root, "FX Overlay");
            CanvasGroup cg = fxRoot.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
            refs.FxOverlayRoot = fxRoot;

            refs.FxBannerBg = CreateFull(fxRoot, "Banner BG").gameObject.AddComponent<Image>();
            refs.FxBannerBg.raycastTarget = false;
            refs.FxBannerBg.preserveAspect = false;

            GameObject labelGo = new GameObject("Banner Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(fxRoot, false);
            RectTransform labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(1f, 0.5f);
            labelRt.anchorMax = new Vector2(1f, 0.5f);
            labelRt.pivot = new Vector2(1f, 0.5f);
            labelRt.sizeDelta = new Vector2(1800f, 440f);
            labelRt.anchoredPosition = new Vector2(-160f, 0f);
            refs.FxBannerLabel = labelGo.GetComponent<Text>();
            refs.FxBannerLabel.font = font;
            refs.FxBannerLabel.alignment = TextAnchor.MiddleRight;
            refs.FxBannerLabel.raycastTarget = false;

            refs.FxBannerPortrait = CreateFull(fxRoot, "Banner Portrait").gameObject.AddComponent<Image>();
            refs.FxBannerPortrait.raycastTarget = false;
            refs.FxBannerPortrait.preserveAspect = false;

            refs.FxBannerFrame = CreateFull(fxRoot, "Banner Frame").gameObject.AddComponent<Image>();
            refs.FxBannerFrame.raycastTarget = false;
            refs.FxBannerFrame.preserveAspect = false;

            RectTransform vfxRt = CreateRect(fxRoot, "VFX Caida", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600f, 1040f));
            refs.FxCaidaImage = vfxRt.gameObject.AddComponent<Image>();
            refs.FxCaidaImage.raycastTarget = false;
            refs.FxCaidaImage.preserveAspect = true;

            refs.FxLimpiaRoot = CreateFull(fxRoot, "Limpia Root");
            GameObject limpiaLabelGo = new GameObject("Limpia Label", typeof(RectTransform), typeof(Text));
            limpiaLabelGo.transform.SetParent(refs.FxLimpiaRoot, false);
            RectTransform limpiaRt = limpiaLabelGo.GetComponent<RectTransform>();
            limpiaRt.anchorMin = limpiaRt.anchorMax = limpiaRt.pivot = new Vector2(0.5f, 0.5f);
            limpiaRt.sizeDelta = new Vector2(1600f, 400f);
            refs.FxLimpiaLabel = limpiaLabelGo.GetComponent<Text>();
            refs.FxLimpiaLabel.font = font;
            refs.FxLimpiaLabel.alignment = TextAnchor.MiddleCenter;
            refs.FxLimpiaLabel.raycastTarget = false;
            refs.FxLimpiaLabel.text = "LIMPIA";
        }

        private static void BuildScore(RectTransform root, MatchUiRefs refs, bool us, Font font, MatchPresentationLibrary presentation)
        {
            float gx = us ? SeatHudLayoutMath.ScoreUsX : SeatHudLayoutMath.ScoreThemX;
            float gy = us ? SeatHudLayoutMath.ScoreUsY : SeatHudLayoutMath.ScoreThemY;
            float ux, uy;
            SeatHudLayoutMath.ToUnityTopLeft(gx, gy, out ux, out uy);
            Vector2 topLeft = new Vector2(0f, 1f);
            RectTransform panel = CreateRect(root, us ? "Score Us" : "Score Them", topLeft, topLeft, topLeft,
                new Vector2(ux, uy), new Vector2(SeatHudLayoutMath.ScoreW, SeatHudLayoutMath.ScoreH));
            Image bg = panel.gameObject.AddComponent<Image>();
            bg.raycastTarget = false;
            bg.preserveAspect = false;
            Sprite bgSprite = presentation == null ? null : (us ? presentation.ScorePlayerBg : presentation.ScoreCpuBg);
            if (bgSprite != null) bg.sprite = bgSprite;
            else bg.color = new Color(0.12f, 0.1f, 0.08f, 0.85f);

            float sx = us ? SeatHudLayoutMath.ScoreSquareUsX : SeatHudLayoutMath.ScoreSquareThemX;
            float sy = us ? SeatHudLayoutMath.ScoreSquareUsY : SeatHudLayoutMath.ScoreSquareThemY;
            float sux, suy;
            SeatHudLayoutMath.ToUnityTopLeft(sx, sy, out sux, out suy);
            RectTransform square = CreateRect(panel, "Score square", topLeft, topLeft, topLeft,
                new Vector2(sux, suy), new Vector2(SeatHudLayoutMath.ScoreSquareW, SeatHudLayoutMath.ScoreSquareH));
            Image squareImg = square.gameObject.AddComponent<Image>();
            squareImg.raycastTarget = false;
            squareImg.preserveAspect = false;
            Sprite sq = presentation == null ? null : (us ? presentation.ScorePlayerSquare : presentation.ScoreCpuSquare);
            if (sq != null) squareImg.sprite = sq;

            Sprite layerSp = presentation == null ? null : (us ? presentation.ScorePlayerLayer : presentation.ScoreCpuLayer);
            if (layerSp != null)
            {
                RectTransform layer = CreateFull(panel, "Score layer");
                Image layerImg = layer.gameObject.AddComponent<Image>();
                layerImg.sprite = layerSp;
                layerImg.raycastTarget = false;
                layerImg.preserveAspect = false;
            }

            Text hp = AddText(square, "HP number", "40", 72, Color.black, TextAnchor.MiddleCenter, font,
                new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            hp.resizeTextForBestFit = true;
            hp.resizeTextMinSize = 28;
            hp.resizeTextMaxSize = 78;
            if (us) refs.HpUsLabel = hp;
            else refs.HpThemLabel = hp;

            RectTransform carton = CreateRect(panel, "Carton anchor",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -80f), new Vector2(80f, 80f));
            if (us) refs.CartonUsAnchor = carton;
            else refs.CartonThemAnchor = carton;
        }

        public static void EnsureCardPilesEditable()
        {
            EnsureDeckArtCatalog();
            MatchLayoutSettings layout = LoadLayout();
            MatchPresentationLibrary presentation = AssetDatabase.LoadAssetAtPath<MatchPresentationLibrary>(
                "Assets/Resources/Malandro/MatchPresentationLibrary.asset");
            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                BuildAll();
                return;
            }

            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject rootGo = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = rootGo.GetComponent<MatchUiRefs>();
                RectTransform root = refs != null && refs.CanvasRoot != null
                    ? refs.CanvasRoot
                    : rootGo.GetComponent<RectTransform>();
                BuildOrRefreshPiles(root, refs, presentation, layout);
                PrefabUtility.SaveAsPrefabAsset(rootGo, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void EnsureDamageFeedbackEditable()
        {
            EnsureDamageFeedbackSettingsAsset();
            EnsureChromaticMaterial();
            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                BuildAll(forceFullCanvasRegen: false);
                canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
                if (canvasPrefab == null) return;
            }

            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject rootGo = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = rootGo.GetComponent<MatchUiRefs>();
                RectTransform root = refs != null && refs.CanvasRoot != null
                    ? refs.CanvasRoot
                    : rootGo.GetComponent<RectTransform>();
                BuildOrRefreshDamageFeedback(root, refs);
                PrefabUtility.SaveAsPrefabAsset(rootGo, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private const string DamageFeedbackSettingsPath = "Assets/Resources/Malandro/DamageFeedbackSettings.asset";
        private const string ChromaticMaterialPath = "Assets/Malandro/Materials/UIChromaticAberration.mat";
        private const string BadgeSpritePath = "Assets/Art/UI/Hud/Score/puntaje_resta_bk.png";

        private static void EnsureDamageFeedbackSettingsAsset()
        {
            DamageFeedbackSettings settings = AssetDatabase.LoadAssetAtPath<DamageFeedbackSettings>(DamageFeedbackSettingsPath);
            if (settings != null) return;
            settings = ScriptableObject.CreateInstance<DamageFeedbackSettings>();
            AssetDatabase.CreateAsset(settings, DamageFeedbackSettingsPath);
        }

        private static void EnsureChromaticMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(ChromaticMaterialPath) != null) return;
            Shader shader = Shader.Find("Malandro/UIChromaticAberration");
            if (shader == null)
            {
                Debug.LogWarning("MatchPrefabBuilder: shader Malandro/UIChromaticAberration aún no importado.");
                return;
            }
            string folder = "Assets/Malandro/Materials";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/Malandro", "Materials");
            Material mat = new Material(shader);
            mat.name = "UIChromaticAberration";
            AssetDatabase.CreateAsset(mat, ChromaticMaterialPath);
        }

        private static void BuildOrRefreshDamageFeedback(RectTransform root, MatchUiRefs refs)
        {
            if (root == null || refs == null) return;
            EnsureDamageFeedbackSettingsAsset();
            EnsureChromaticMaterial();
            Font font = AssetDatabase.LoadAssetAtPath<Font>(CombatUiFontRules.BangersAssetPath);
            DamageFeedbackSettings settings = AssetDatabase.LoadAssetAtPath<DamageFeedbackSettings>(DamageFeedbackSettingsPath);
            Material chromaMat = AssetDatabase.LoadAssetAtPath<Material>(ChromaticMaterialPath);
            Sprite badgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeSpritePath);

            RectTransform scoreUs = refs.HpUsLabel != null ? refs.HpUsLabel.transform.parent as RectTransform : null;
            if (scoreUs == null)
            {
                Transform t = root.Find("Score Us");
                if (t != null) scoreUs = t as RectTransform;
            }
            RectTransform scoreThem = refs.HpThemLabel != null ? refs.HpThemLabel.transform.parent as RectTransform : null;
            if (scoreThem == null)
            {
                Transform t = root.Find("Score Them");
                if (t != null) scoreThem = t as RectTransform;
            }

            RectTransform badgeUs = EnsureDamageBadge(scoreUs != null ? scoreUs : root, "Damage Badge Us", true, font, badgeSprite, settings);
            RectTransform badgeThem = EnsureDamageBadge(scoreThem != null ? scoreThem : root, "Damage Badge Them", false, font, badgeSprite, settings);
            RectTransform hitUs = EnsureHitCallout(root, "Hit Callout Us", true, font, settings);
            RectTransform hitThem = EnsureHitCallout(root, "Hit Callout Them", false, font, settings);
            Image chroma = EnsureChromaticOverlay(root, chromaMat);

            RectTransform pileUs = refs.PileUs != null ? refs.PileUs.Root : null;
            if (pileUs == null)
            {
                Transform t = root.Find("Pile Us");
                if (t != null) pileUs = t as RectTransform;
            }
            RectTransform pileThem = refs.PileThem != null ? refs.PileThem.Root : null;
            if (pileThem == null)
            {
                Transform t = root.Find("Pile Them");
                if (t != null) pileThem = t as RectTransform;
            }
            RectTransform cartonDeltaUs = EnsureCartonDelta(pileUs != null ? pileUs : root, "Carton Delta Us", font, settings);
            RectTransform cartonDeltaThem = EnsureCartonDelta(pileThem != null ? pileThem : root, "Carton Delta Them", font, settings);

            DamageFeedbackView view = root.GetComponent<DamageFeedbackView>();
            if (view == null) view = root.gameObject.AddComponent<DamageFeedbackView>();
            view.Settings = settings;
            view.BadgeUsRoot = badgeUs;
            view.BadgeUsImage = badgeUs != null ? badgeUs.GetComponent<Image>() : null;
            view.BadgeUsLabel = badgeUs != null ? badgeUs.GetComponentInChildren<Text>(true) : null;
            view.BadgeThemRoot = badgeThem;
            view.BadgeThemImage = badgeThem != null ? badgeThem.GetComponent<Image>() : null;
            view.BadgeThemLabel = badgeThem != null ? badgeThem.GetComponentInChildren<Text>(true) : null;
            WireHitCallout(view, hitUs, true);
            WireHitCallout(view, hitThem, false);
            view.CartonDeltaUsRoot = cartonDeltaUs;
            view.CartonDeltaUsLabel = cartonDeltaUs != null ? cartonDeltaUs.GetComponentInChildren<Text>(true) : null;
            view.CartonDeltaThemRoot = cartonDeltaThem;
            view.CartonDeltaThemLabel = cartonDeltaThem != null ? cartonDeltaThem.GetComponentInChildren<Text>(true) : null;
            view.ScreenShakeTarget = root;
            view.ChromaticOverlay = chroma;
            view.ChromaticMaterial = chromaMat;
            view.ScoreUsShakeTarget = scoreUs;
            view.ScoreThemShakeTarget = scoreThem;
            if (scoreUs != null)
            {
                view.ScoreUsTintTarget = scoreUs.GetComponent<Graphic>();
                view.HitsparkUs = EnsureHitspark(scoreUs, "Score Hitspark Us");
            }
            if (scoreThem != null)
            {
                view.ScoreThemTintTarget = scoreThem.GetComponent<Graphic>();
                view.HitsparkThem = EnsureHitspark(scoreThem, "Score Hitspark Them");
            }
            Sprite[] hits = LoadHitsparkSprites();
            if (hits != null && hits.Length > 0)
                view.HitsparkFrames = hits;

            refs.DamageFeedback = view;
            refs.DamageBadgeUs = badgeUs;
            refs.DamageBadgeThem = badgeThem;
            refs.HitCalloutUs = hitUs;
            refs.HitCalloutThem = hitThem;
            refs.ChromaticOverlay = chroma;
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(refs);
        }

        private static RectTransform EnsureDamageBadge(
            RectTransform parent,
            string name,
            bool us,
            Font font,
            Sprite sprite,
            DamageFeedbackSettings settings)
        {
            if (parent == null) return null;
            Transform existing = parent.Find(name);
            RectTransform rt;
            Vector2 size = settings != null ? settings.BadgeSize : new Vector2(
                DamageFeedbackMath.BadgeWidthCanvas(), DamageFeedbackMath.BadgeHeightCanvas());
            float ox = settings != null ? settings.DeltaOffsetXCanvas : 195f;
            if (!us) ox = -ox;
            if (existing == null)
            {
                rt = CreateRect(parent, name,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(ox, 0f), size);
                Image img = rt.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                if (sprite != null) img.sprite = sprite;
                else img.color = new Color(0.75f, 0.15f, 0.15f, 1f);
                Text label = AddText(rt, "Label", "-2", 28, Color.white, TextAnchor.MiddleCenter, font,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = 36;
                rt.gameObject.SetActive(false);
            }
            else
            {
                rt = existing as RectTransform;
                // No mover ancla; solo sizeDelta si settings lo pide (paridad sprite GM).
                if (rt != null && settings != null && settings.ApplyBadgeSizeOnPlay && size.x > 0f && size.y > 0f)
                    rt.sizeDelta = size;
                Image img = rt != null ? rt.GetComponent<Image>() : null;
                if (img != null && sprite != null && img.sprite == null)
                    img.sprite = sprite;
            }
            return rt;
        }

        private static RectTransform EnsureHitCallout(
            RectTransform root,
            string name,
            bool us,
            Font font,
            DamageFeedbackSettings settings)
        {
            Transform existing = root.Find(name);
            RectTransform rt;
            float yNorm = settings != null ? settings.CalloutYNorm : 0.39f;
            float y = (yNorm - 0.5f) * 2160f;
            float x = us ? -840f : 840f;
            if (existing == null)
            {
                rt = CreateRect(root, name,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, y), new Vector2(720f, 560f));
                int numSize = settings != null ? Mathf.RoundToInt(settings.CalloutNumberFontSize) : 192;
                int hitSize = settings != null ? Mathf.RoundToInt(settings.CalloutHitFontSize) : 56;
                int subSize = settings != null ? Mathf.RoundToInt(settings.CalloutSublabelFontSize) : 72;
                int bdSize = settings != null ? Mathf.RoundToInt(settings.CalloutBreakdownFontSize) : 44;
                Text number = AddText(rt, "Number", "2", numSize, Color.white, TextAnchor.MiddleCenter, font,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(400f, 240f));
                number.resizeTextForBestFit = true;
                number.resizeTextMaxSize = numSize;
                Text hit = AddText(rt, "Hit Label", "HIT", hitSize, Color.white, TextAnchor.MiddleLeft, font,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(220f, 140f), new Vector2(320f, 80f));
                Text sub = AddText(rt, "Sublabel", "CAÍDA", subSize, Color.white, TextAnchor.MiddleCenter, font,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(640f, 96f));
                Text bd = AddText(rt, "Breakdown", "", bdSize, Color.white, TextAnchor.MiddleCenter, font,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), new Vector2(640f, 72f));
                bd.gameObject.SetActive(false);
                // Sombra vía Outline no; GM usa offset negro — Color shadow with duplicate would be heavy; white Bangers is OK.
                rt.gameObject.SetActive(false);
            }
            else rt = existing as RectTransform;
            return rt;
        }

        private static void WireHitCallout(DamageFeedbackView view, RectTransform root, bool us)
        {
            if (view == null || root == null) return;
            Text number = null, hit = null, sub = null, bd = null;
            Transform n = root.Find("Number");
            Transform h = root.Find("Hit Label");
            Transform s = root.Find("Sublabel");
            Transform b = root.Find("Breakdown");
            if (n != null) number = n.GetComponent<Text>();
            if (h != null) hit = h.GetComponent<Text>();
            if (s != null) sub = s.GetComponent<Text>();
            if (b != null) bd = b.GetComponent<Text>();
            if (us)
            {
                view.HitUsRoot = root;
                view.HitUsNumber = number;
                view.HitUsLabel = hit;
                view.HitUsSublabel = sub;
                view.HitUsBreakdown = bd;
            }
            else
            {
                view.HitThemRoot = root;
                view.HitThemNumber = number;
                view.HitThemLabel = hit;
                view.HitThemSublabel = sub;
                view.HitThemBreakdown = bd;
            }
        }

        private static RectTransform EnsureCartonDelta(
            RectTransform parent,
            string name,
            Font font,
            DamageFeedbackSettings settings)
        {
            if (parent == null) return null;
            Transform existing = parent.Find(name);
            RectTransform rt;
            if (existing == null)
            {
                rt = CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(240f, 96f));
                Text label = rt.gameObject.AddComponent<Text>();
                label.font = font;
                label.alignment = TextAnchor.MiddleCenter;
                label.fontSize = settings != null ? Mathf.RoundToInt(settings.CartonDeltaFontSize) : 36;
                label.color = new Color(0.95f, 0.9f, 0.55f, 1f);
                label.raycastTarget = false;
                label.text = "+0";
                rt.gameObject.SetActive(false);
            }
            else
                rt = existing as RectTransform;
            return rt;
        }

        private static Image EnsureHitspark(RectTransform parent, string name)
        {
            if (parent == null) return null;
            Transform existing = parent.Find(name);
            RectTransform rt;
            if (existing == null)
            {
                Vector2 size = parent.rect.size;
                if (size.x <= 0f || size.y <= 0f)
                    size = new Vector2(SeatHudLayoutMath.ScoreSquareW, SeatHudLayoutMath.ScoreSquareH);
                rt = CreateRect(parent, name,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, size);
                Image img = rt.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                rt.gameObject.SetActive(false);
                return img;
            }
            rt = existing as RectTransform;
            if (rt != null) rt.sizeDelta = parent.rect.size;
            return existing.GetComponent<Image>();
        }

        private static Sprite[] LoadHitsparkSprites()
        {
            string[] paths = Directory.GetFiles("Assets/Art/VFX/Hitspark", "*.png");
            if (paths == null || paths.Length == 0) return null;
            System.Array.Sort(paths, (left, right) =>
            {
                int leftFrame = HitsparkFrameIndex(left);
                int rightFrame = HitsparkFrameIndex(right);
                int compare = leftFrame.CompareTo(rightFrame);
                return compare != 0 ? compare : string.Compare(
                    left, right, System.StringComparison.OrdinalIgnoreCase);
            });

            List<Sprite> list = new List<Sprite>(paths.Length);
            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i].Replace("\\", "/");
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null) list.Add(s);
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        private static int HitsparkFrameIndex(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            int separator = name.LastIndexOf('_');
            int index;
            return separator >= 0 && int.TryParse(name.Substring(separator + 1), out index)
                ? index
                : int.MaxValue;
        }

        private static Image EnsureChromaticOverlay(RectTransform root, Material mat)
        {
            Transform existing = root.Find("Chromatic Overlay");
            RectTransform rt;
            if (existing == null)
            {
                rt = CreateFull(root, "Chromatic Overlay");
                Image img = rt.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                // Alpha 0: evita flash blanco; el shader CRT pinta el fringe.
                img.color = new Color(1f, 1f, 1f, 0f);
                if (mat != null) img.material = mat;
                rt.SetAsLastSibling();
                rt.gameObject.SetActive(false);
                return img;
            }
            Image existingImg = existing.GetComponent<Image>();
            if (existingImg != null)
            {
                if (mat != null && existingImg.material == null)
                    existingImg.material = mat;
                // Neutraliza flash blanco si el prefab tenía Image blanco opaco.
                Color c = existingImg.color;
                c.a = 0f;
                existingImg.color = c;
            }
            return existingImg;
        }

        private static MatchLayoutSettings LoadLayout()
        {
            MatchLayoutSettings layout = AssetDatabase.LoadAssetAtPath<MatchLayoutSettings>(SettingsPath);
            if (layout == null)
                layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            return layout;
        }

        private const string DeckArtCatalogPath = "Assets/Resources/Malandro/DeckArtCatalog.asset";

        private static void EnsureDeckArtCatalog()
        {
            DeckArtCatalog catalog = AssetDatabase.LoadAssetAtPath<DeckArtCatalog>(DeckArtCatalogPath);
            CardArtLibrary faces = AssetDatabase.LoadAssetAtPath<CardArtLibrary>(
                "Assets/Resources/Malandro/CardArtLibrary.asset");
            if (catalog == null)
            {
                // Asset en disco con m_Script: {fileID: 0} → Load tipado falla; rebindear sin borrar datos.
                UnityEngine.Object raw = AssetDatabase.LoadMainAssetAtPath(DeckArtCatalogPath);
                if (raw != null)
                {
                    DeckArtCatalog temp = ScriptableObject.CreateInstance<DeckArtCatalog>();
                    MonoScript script = MonoScript.FromScriptableObject(temp);
                    UnityEngine.Object.DestroyImmediate(temp);
                    if (script != null)
                    {
                        var so = new SerializedObject(raw);
                        SerializedProperty scriptProp = so.FindProperty("m_Script");
                        if (scriptProp != null)
                        {
                            scriptProp.objectReferenceValue = script;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(raw);
                            AssetDatabase.SaveAssets();
                            catalog = AssetDatabase.LoadAssetAtPath<DeckArtCatalog>(DeckArtCatalogPath);
                        }
                    }
                }
            }
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<DeckArtCatalog>();
                AssetDatabase.CreateAsset(catalog, DeckArtCatalogPath);
            }

            catalog.ActiveDeckId = "aurora";
            catalog.Decks = new[]
            {
                new DeckArtEntry
                {
                    DeckId = "aurora",
                    CardBack = faces != null ? faces.CardBack : null,
                    Faces = faces
                },
                new DeckArtEntry
                {
                    DeckId = "starter",
                    CardBack = faces != null ? faces.CardBack : null,
                    Faces = faces
                }
            };
            if (faces != null && string.IsNullOrEmpty(faces.DeckId))
                faces.DeckId = "aurora";
            EditorUtility.SetDirty(catalog);
            if (faces != null) EditorUtility.SetDirty(faces);
        }

        private static void BuildOrRefreshPiles(
            RectTransform root,
            MatchUiRefs refs,
            MatchPresentationLibrary presentation,
            MatchLayoutSettings layout)
        {
            if (root == null || refs == null) return;
            refs.PileUs = EnsureOnePile(root, "Pile Us", true, presentation, layout);
            refs.PileThem = EnsureOnePile(root, "Pile Them", false, presentation, layout);
            EditorUtility.SetDirty(refs);
        }

        private static CardPileView EnsureOnePile(
            RectTransform root,
            string name,
            bool us,
            MatchPresentationLibrary presentation,
            MatchLayoutSettings layout)
        {
            Transform existing = root.Find(name);
            RectTransform pileRt;
            if (existing == null)
            {
                float xNorm = layout != null ? (us ? layout.PileUsXNorm : layout.PileThemXNorm) : (us ? 0.241f : 0.760f);
                float yNorm = layout != null ? (us ? layout.PileUsYNorm : layout.PileThemYNorm) : 0.154f;
                float cx, cy;
                CardPileMath.CanvasCenterFromGmNorm(xNorm, yNorm, out cx, out cy);
                Vector2 size = layout != null ? layout.PileFrameSize
                    : new Vector2(CardPileMath.DefaultFrameWidthCanvas, CardPileMath.DefaultFrameHeightCanvas);
                pileRt = CreateRect(root, name,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(cx, cy), size);
            }
            else pileRt = existing as RectTransform;

            CardPileView view = pileRt.GetComponent<CardPileView>();
            if (view == null) view = pileRt.gameObject.AddComponent<CardPileView>();
            view.Root = pileRt;
            view.UsTeam = us;
            view.ShowCountLabel = false;

            Image frame = pileRt.GetComponent<Image>();
            if (frame == null) frame = pileRt.gameObject.AddComponent<Image>();
            frame.raycastTarget = false;
            frame.preserveAspect = true;
            Sprite frameSp = presentation == null ? null : (us ? presentation.CartonPlayer : presentation.CartonCpu);
            if (frameSp != null) frame.sprite = frameSp;
            else frame.color = us
                ? new Color(0.25f, 0.45f, 0.85f, 0.5f)
                : new Color(0.9f, 0.45f, 0.15f, 0.5f);
            view.Frame = frame;

            Transform landT = pileRt.Find("Landing Anchor");
            RectTransform land;
            if (landT == null)
            {
                land = CreateRect(pileRt, "Landing Anchor",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(80f, 80f));
            }
            else land = landT as RectTransform;
            view.LandingAnchor = land;

            Transform stackT = pileRt.Find("Stack Root");
            RectTransform stack;
            if (stackT == null)
            {
                stack = CreateRect(pileRt, "Stack Root",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(80f, 80f));
            }
            else stack = stackT as RectTransform;
            view.StackRoot = stack;

            Font bangers = AssetDatabase.LoadAssetAtPath<Font>(CombatUiFontRules.BangersAssetPath);
            Transform countT = pileRt.Find("Count");
            Text count;
            if (countT == null)
            {
                count = AddText(pileRt, "Count", "0", 36, Color.white, TextAnchor.LowerCenter, bangers,
                    new Vector2(0f, 0f), new Vector2(1f, 0.25f), Vector2.zero, Vector2.zero);
            }
            else
            {
                count = countT.GetComponent<Text>();
                if (count != null && bangers != null) count.font = bangers;
            }
            view.CountLabel = count;
            if (count != null)
                count.gameObject.SetActive(false);

            EditorUtility.SetDirty(view);
            return view;
        }

        private static void BuildSeatFull(RectTransform root, MatchUiRefs refs, SeatId seat, MatchPresentationLibrary presentation)
        {
            CharacterArtSet art = presentation != null ? presentation.GetCharacter(seat) : null;
            float gx, gy, w, h;
            SeatHudLayoutMath.GetSeatRect(seat, false, out gx, out gy, out w, out h);
            float ux, uy;
            SeatHudLayoutMath.ToUnityTopLeft(gx, gy, out ux, out uy);
            string name = seat == SeatId.Partner ? "Seat Partner"
                : seat == SeatId.RivalA ? "Seat RivalA" : "Seat RivalB";
            Vector2 topLeft = new Vector2(0f, 1f);

            // Brick back (hermano, detrás).
            Sprite backSp = art != null && art.PanelBack != null
                ? art.PanelBack
                : (presentation != null ? (seat == SeatId.Partner ? presentation.FrameAlly : presentation.FrameRival) : null);
            RectTransform backRt = CreateRect(root, name + " Back", topLeft, topLeft, topLeft, new Vector2(ux, uy), new Vector2(w, h));
            Image backImg = backRt.gameObject.AddComponent<Image>();
            backImg.raycastTarget = false;
            backImg.preserveAspect = false;
            if (backSp != null) backImg.sprite = backSp;

            RectTransform panel = CreateRect(root, name, topLeft, topLeft, topLeft, new Vector2(ux, uy), new Vector2(w, h));
            Image portrait = panel.gameObject.AddComponent<Image>();
            portrait.preserveAspect = false;
            portrait.raycastTarget = false;
            // Legacy Panel retirado: Image vacío/oculto; runtime pinta con MasterArt + máscara.
            portrait.sprite = null;
            portrait.enabled = false;
            Color clearPortrait = portrait.color;
            clearPortrait.a = 0f;
            portrait.color = clearPortrait;

            Sprite lightSp = art != null && art.PanelLight != null
                ? art.PanelLight
                : (presentation != null ? (seat == SeatId.Partner ? presentation.LightAlly : presentation.LightRival) : null);
            RectTransform lightRt = CreateFull(panel, "Light");
            Image lightImg = lightRt.gameObject.AddComponent<Image>();
            lightImg.raycastTarget = false;
            lightImg.preserveAspect = false;
            if (lightSp != null) lightImg.sprite = lightSp;

            Sprite arrowSp = art != null && art.PanelArrow != null
                ? art.PanelArrow
                : (presentation != null ? (seat == SeatId.Partner ? presentation.ArrowAlly : presentation.ArrowRival) : null);
            float ax, ay;
            SeatHudLayoutMath.GetArrowLocalTopLeft(seat, w, h, out ax, out ay);
            RectTransform arrowRt = CreateRect(panel, "Arrow", topLeft, topLeft, topLeft,
                new Vector2(ax, -ay), new Vector2(SeatHudLayoutMath.ArrowW, SeatHudLayoutMath.ArrowH));
            Image arrowImg = arrowRt.gameObject.AddComponent<Image>();
            arrowImg.raycastTarget = false;
            arrowImg.preserveAspect = true;
            if (arrowSp != null) arrowImg.sprite = arrowSp;
            arrowImg.enabled = false;

            Sprite thinkSp = presentation != null ? presentation.ThinkBubble : null;
            float tx, ty;
            bool mirror;
            SeatHudLayoutMath.GetThinkLocalTopLeft(seat, w, out tx, out ty, out mirror);
            float bw = SeatHudLayoutMath.ThinkBubbleNativeW * SeatHudLayoutMath.ThinkScale;
            float bh = SeatHudLayoutMath.ThinkBubbleNativeH * SeatHudLayoutMath.ThinkScale;
            RectTransform thinkRt;
            if (mirror)
            {
                Vector2 topRight = new Vector2(1f, 1f);
                thinkRt = CreateRect(panel, "Think", topRight, topRight, topRight,
                    new Vector2(-(w - tx), -ty), new Vector2(bw, bh));
                thinkRt.localScale = new Vector3(-1f, 1f, 1f);
            }
            else
            {
                thinkRt = CreateRect(panel, "Think", topLeft, topLeft, topLeft,
                    new Vector2(tx, -ty), new Vector2(bw, bh));
            }
            Image thinkImg = thinkRt.gameObject.AddComponent<Image>();
            thinkImg.raycastTarget = false;
            thinkImg.preserveAspect = true;
            if (thinkSp != null) thinkImg.sprite = thinkSp;
            thinkImg.enabled = false;

            if (seat == SeatId.Partner)
            {
                refs.PartnerPortrait = portrait;
                refs.PartnerFrame = backImg;
                refs.PartnerLight = lightImg;
                refs.PartnerArrow = arrowImg;
                refs.PartnerThinkBubble = thinkImg;
            }
            else if (seat == SeatId.RivalA)
            {
                refs.RivalAPortrait = portrait;
                refs.RivalAFrame = backImg;
                refs.RivalALight = lightImg;
                refs.RivalAArrow = arrowImg;
                refs.RivalAThinkBubble = thinkImg;
            }
            else
            {
                refs.RivalBPortrait = portrait;
                refs.RivalBFrame = backImg;
                refs.RivalBLight = lightImg;
                refs.RivalBArrow = arrowImg;
                refs.RivalBThinkBubble = thinkImg;
            }
        }

        private static RectTransform CreateThrowOrigin(RectTransform parent, string name, Vector2 anchor, Vector2 localPos)
        {
            RectTransform origin = CreateRect(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), localPos, new Vector2(48f, 48f));
            // Marcador semi-visible en editor; no raycast en Play.
            Image img = origin.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 0.85f, 0.3f, 0.35f);
            img.raycastTarget = false;
            return origin;
        }

        private static void BuildPowerups(RectTransform root, MatchPresentationLibrary presentation)
        {
            EnsurePowerupsExist(root, presentation);
        }

        /// <summary>Crea Powerup i solo si falta; no mueve ni reescala los existentes.</summary>
        private static void EnsurePowerupsExist(RectTransform root, MatchPresentationLibrary presentation)
        {
            if (root == null) return;
            float slotW = 256f, slotH = 248f, gap = 22f, startX = 42f, y = 360f;
            for (int i = 0; i < 2; i++)
            {
                string name = "Powerup " + i;
                Transform existing = root.Find(name);
                if (existing != null
                    && MatchUiPersistenceRules.MustPreserveExistingNode(name, true)
                    && !MatchUiPersistenceRules.BuildAllMayRewriteExistingPowerupsOrPiles(true))
                    continue;

                if (existing != null) continue;

                float x = startX + i * (slotW + gap);
                RectTransform slot = CreateRect(root, name, new Vector2(0, 0), new Vector2(0, 0),
                    new Vector2(0, 0), new Vector2(x, y), new Vector2(slotW, slotH));
                Image bg = slot.gameObject.AddComponent<Image>();
                bg.raycastTarget = false;
                bg.preserveAspect = true;
                if (presentation != null && presentation.PowerupSlotBg != null) bg.sprite = presentation.PowerupSlotBg;
                else bg.color = new Color(0.08f, 0.1f, 0.12f, 0.9f);
                if (i == 0 && presentation != null && presentation.PowerupItemSample != null)
                {
                    RectTransform icon = CreateRect(slot, "Item", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176, 176));
                    Image iconImg = icon.gameObject.AddComponent<Image>();
                    iconImg.sprite = presentation.PowerupItemSample;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }
                if (presentation != null && presentation.PowerupSlotFrame != null)
                {
                    RectTransform frame = CreateFull(slot, "Frame");
                    Image frameImg = frame.gameObject.AddComponent<Image>();
                    frameImg.sprite = presentation.PowerupSlotFrame;
                    frameImg.preserveAspect = true;
                    frameImg.raycastTarget = false;
                }
            }
        }

        /// <summary>
        /// Si Pile Us/Them ya existen, no los toca.
        /// Si faltan, crea placeholders mínimos (la feature completa vive en la rama de montones).
        /// </summary>
        private static void EnsurePilesExist(RectTransform root)
        {
            if (root == null) return;
            EnsureOnePilePlaceholder(root, "Pile Us", new Vector2(-497f, 374f));
            EnsureOnePilePlaceholder(root, "Pile Them", new Vector2(499f, 374f));
        }

        private static void EnsureOnePilePlaceholder(RectTransform root, string name, Vector2 defaultCanvasPos)
        {
            Transform existing = root.Find(name);
            if (existing != null
                && MatchUiPersistenceRules.MustPreserveExistingNode(name, true)
                && !MatchUiPersistenceRules.BuildAllMayRewriteExistingPowerupsOrPiles(true))
                return;
            if (existing != null) return;

            RectTransform pileRt = CreateRect(root, name,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                defaultCanvasPos,
                new Vector2(CardPileMath.DefaultFrameWidthCanvas, CardPileMath.DefaultFrameHeightCanvas));
            Image frame = pileRt.gameObject.AddComponent<Image>();
            frame.raycastTarget = false;
            frame.color = name.Contains("Us")
                ? new Color(0.25f, 0.45f, 0.85f, 0.5f)
                : new Color(0.9f, 0.45f, 0.15f, 0.5f);
            CreateRect(pileRt, "Landing Anchor",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(80f, 80f));
            CreateRect(pileRt, "Stack Root",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(80f, 80f));
        }

        /// <summary>
        /// Destruye hijos y reinstancia MatchCanvas. Solo creación inicial / regen explícita.
        /// </summary>
        private static void WireSceneReinstantiate(
            MatchLayoutSettings settings, GameObject canvasPrefab, GameObject handCardPrefab, GameObject tableCardPrefab)
        {
            if (!MatchUiPersistenceRules.WireSceneMayDestroyCanvas(true))
            {
                Debug.LogError("WireSceneReinstantiate bloqueado por MatchUiPersistenceRules.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject match = FindOrCreateMalandroMatch();

            for (int i = match.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(match.transform.GetChild(i).gameObject);

            GameObject canvasInstance = (GameObject)PrefabUtility.InstantiatePrefab(canvasPrefab, scene);
            canvasInstance.name = "MatchCanvas";
            canvasInstance.transform.SetParent(match.transform, false);

            ApplyMatchViewRefs(match, canvasInstance, settings, handCardPrefab, tableCardPrefab);
            EnsureEventSystem(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("MatchPrefabBuilder WireSceneReinstantiate: canvas recreado (solo regen explícita).");
        }

        /// <summary>Cablea refs sin destruir MatchCanvas ni perder overrides de escena.</summary>
        private static void WireScenePreserve(
            MatchLayoutSettings settings, GameObject canvasPrefab, GameObject handCardPrefab, GameObject tableCardPrefab)
        {
            string absoluteScene = Path.Combine(
                Directory.GetParent(Application.dataPath).FullName,
                ScenePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(absoluteScene))
            {
                WireSceneReinstantiate(settings, canvasPrefab, handCardPrefab, tableCardPrefab);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject match = FindOrCreateMalandroMatch();
            GameObject canvasInstance = FindMatchCanvasInstance(match);

            if (canvasInstance == null)
            {
                canvasInstance = (GameObject)PrefabUtility.InstantiatePrefab(canvasPrefab, scene);
                canvasInstance.name = "MatchCanvas";
                canvasInstance.transform.SetParent(match.transform, false);
                Debug.Log("MatchPrefabBuilder WireScenePreserve: se instanció MatchCanvas (faltaba).");
            }

            ApplyMatchViewRefs(match, canvasInstance, settings, handCardPrefab, tableCardPrefab);
            EnsureEventSystem(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("MatchPrefabBuilder WireScenePreserve: instancia/overrides de escena conservados.");
        }

        private static GameObject FindOrCreateMalandroMatch()
        {
            GameObject match = GameObject.Find("Malandro Match");
            if (match == null)
            {
                match = new GameObject("Malandro Match");
                match.AddComponent<MalandroMatchView>();
            }
            return match;
        }

        private static GameObject FindMatchCanvasInstance(GameObject match)
        {
            if (match == null) return null;
            Transform direct = match.transform.Find("MatchCanvas");
            if (direct != null) return direct.gameObject;
            MatchUiRefs refs = match.GetComponentInChildren<MatchUiRefs>(true);
            return refs != null ? refs.gameObject : null;
        }

        private static void ApplyMatchViewRefs(
            GameObject match,
            GameObject canvasInstance,
            MatchLayoutSettings settings,
            GameObject handCardPrefab,
            GameObject tableCardPrefab)
        {
            MatchUiRefs refs = canvasInstance != null ? canvasInstance.GetComponent<MatchUiRefs>() : null;
            MalandroMatchView view = match.GetComponent<MalandroMatchView>();
            if (view == null) view = match.AddComponent<MalandroMatchView>();

            SerializedObject so = new SerializedObject(view);
            so.Update();
            so.FindProperty("ui").objectReferenceValue = refs;
            so.FindProperty("layout").objectReferenceValue = settings;
            so.FindProperty("handCardPrefab").objectReferenceValue = handCardPrefab;
            so.FindProperty("tableCardPrefab").objectReferenceValue = tableCardPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(view);
        }

        private static void EnsureEventSystem(Scene scene)
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            GameObject go = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // ---- UI helpers ----
        private static RectTransform CreateChild(RectTransform parent, string name, Vector2 pos, Vector2 size)
        {
            return CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        }

        private static RectTransform CreateFull(RectTransform parent, string name)
        {
            RectTransform r = CreateRect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(r);
            return r;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = amin;
            r.anchorMax = amax;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            RectTransform r = CreateRect(parent, name, amin, amax, pivot, pos, size);
            Image img = r.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return r;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        private static Text AddText(RectTransform parent, string name, string value, int size, Color color, TextAnchor align, Font font,
            Vector2 amin, Vector2 amax, Vector2 pos, Vector2 rectSize)
        {
            Vector2 pivot = new Vector2(amin.x == amax.x ? amin.x : 0.5f, amin.y == amax.y ? amin.y : 0.5f);
            RectTransform r = CreateRect(parent, name, amin, amax, pivot, pos, rectSize);
            Text t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = value;
            t.raycastTarget = false;
            return t;
        }

        private static Text CreateBannerLabel(RectTransform parent, string name, string value, Font font,
            Vector2 localPos, Vector2 boxSize, float angleDeg, Vector2 holdPivot)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = holdPivot;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = boxSize;
            rect.anchoredPosition = localPos;
            rect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = 76;
            text.color = Color.black;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = Mathf.RoundToInt(Mathf.Max(boxSize.y * 1.65f, 48f));
            return text;
        }

        private static Button CreateButton(RectTransform parent, string name, string label, Color color, Font font, Vector2 pos, Vector2 size)
        {
            RectTransform r = CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), pos, size);
            Image img = r.gameObject.AddComponent<Image>();
            img.color = color;
            Button btn = r.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            AddText(r, "Label", label, 14, PanelDark, TextAnchor.MiddleCenter, font,
                new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            return btn;
        }
    }
}
