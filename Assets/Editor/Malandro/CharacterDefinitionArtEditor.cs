using System.Collections.Generic;
using System.Text;
using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
using Malandro.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Malandro.Editor
{
    /// <summary>
    /// Inspector: pestaña Ficha, y pestaña Encuadre con las previas de reward, tienda, combate y Hold Art.
    /// </summary>
    [CustomEditor(typeof(CharacterDefinition))]
    public sealed class CharacterDefinitionArtEditor : UnityEditor.Editor
    {
        private const float PreviewSize = 240f;
        private int inspectorTab;
        private int framingIndex;
        private bool dragging;
        private CharacterMaskFraming draggingFraming;
        private Vector2 lastMouse;
        private bool rewardDragging;
        private Vector2 rewardLastMouse;
        private bool shopDragging;
        private Vector2 shopLastMouse;
        private static readonly Dictionary<long, Texture2D> RewardMaskCoverCache = new Dictionary<long, Texture2D>();

        public override void OnInspectorGUI()
        {
            CharacterDefinition character = (CharacterDefinition)target;

            inspectorTab = GUILayout.Toolbar(inspectorTab, new[] { "Ficha", "Encuadre" });
            EditorGUILayout.Space(6f);
            if (inspectorTab == 0)
            {
                serializedObject.Update();
                EditorGUI.BeginChangeCheck();
                DrawPropertiesWithHoldPreviewToggle(character, false);
                bool fichaChanged = EditorGUI.EndChangeCheck();
                serializedObject.ApplyModifiedProperties();
                if (fichaChanged)
                    PushFramingToScene(character);
                return;
            }

            DrawFramingPreviewTab(character);
        }

        private void DrawFramingPreviewTab(CharacterDefinition character)
        {
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            bool holdPreviewChanged = DrawHoldPreviewControls(character);
            bool defaultChanged = EditorGUI.EndChangeCheck() || holdPreviewChanged;
            serializedObject.ApplyModifiedProperties();

            DrawRewardFramingPreview(character);
            DrawShopFramingPreview(character);

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Encuadre — vista previa (pan / zoom / rotar / flip)", EditorStyles.boldLabel);

            // Respaldo visible si el botón de la fila Hold Art no se nota.
            EditorGUI.BeginChangeCheck();
            bool framingHold = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    "Previsualizar Hold Art (editor)",
                    "Muestra Hold Art en esta previa y en Scene. Solo editor; no se guarda en el asset ni afecta Play."),
                CharacterArtEditorPreview.GetHoldPreview(character));
            if (EditorGUI.EndChangeCheck())
            {
                CharacterArtEditorPreview.SetHoldPreview(character, framingHold);
                holdPreviewChanged = true;
                defaultChanged = true;
                PushFramingToScene(character);
            }

            EditorGUILayout.HelpBox(
                "Arrastrá = pan. Rueda = zoom. Botones = rotar 90° / flip.\n"
                + "Valores en Mask Framings de ESTA ficha; Scene / Prefab Mode / Play usan los mismos.\n"
                + "Portrait → Player/Partner (Us). PortraitRival → RivalA/RivalB (Them; si falta, usa Portrait).\n"
                + "SuperCaida → Banner Mask. Para ver Perro/Dante como rival: Test Seat=RivalB/RivalA + ficha, o Rival Team=su equipo → Refrescar asientos.\n"
                + "Botón «VISUALIZAR» junto a Hold Art = previa Hold solo en editor.",
                MessageType.Info);

            DrawSeatBindingHelp(character);
            DrawPreviewContextButtons(character);

            if (character.MasterArt == null)
            {
                EditorGUILayout.HelpBox(
                    "Master Art vacío: asigná el Sprite (p. ej. Resources/Nombre.png) en la pestaña Ficha. "
                    + "Sin Master Art la previa y Scene no muestran el personaje.",
                    MessageType.Warning);
            }

            bool addedFraming = DrawAddDefaultFramingButtons(character);
            if (addedFraming)
                defaultChanged = true;

            if (character.MaskFramings == null || character.MaskFramings.Length == 0)
            {
                EditorGUILayout.HelpBox(
                    "Mask Framings vacío: usá los botones de arriba "
                    + "(«Crear framings por defecto» o «Añadir framing Portrait / SuperCaida»). "
                    + "También podés expandir la lista Mask Framings en la pestaña Ficha y subir Size, "
                    + "pero los botones ya asignan las máscaras correctas.",
                    MessageType.Warning);
                if (defaultChanged)
                    PushFramingToScene(character);
                return;
            }

            // La previa de Reward ya se dibujó arriba, también si Mask Framings está vacío.
            // Cada entrada se dibuja: Portrait, PortraitRival, SuperCaida y cualquier otra.
            for (int i = 0; i < character.MaskFramings.Length; i++)
            {
                CharacterMaskFraming framing = character.MaskFramings[i];
                if (framing == null)
                {
                    EditorGUILayout.HelpBox("Entrada de framing nula.", MessageType.Warning);
                    continue;
                }

                if (DrawMaskFramingPreview(character, framing, defaultChanged))
                    defaultChanged = true;
            }
        }

        private bool DrawMaskFramingPreview(
            CharacterDefinition character,
            CharacterMaskFraming framing,
            bool defaultChanged)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(
                "Máscara: " + (framing.Mask != null ? framing.Mask.name : "(ninguna)")
                + "   |   Situación: " + framing.ResolvedKey,
                EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            Vector2 newOffset = EditorGUILayout.Vector2Field("Offset (px locales de la máscara)", framing.Offset);
            float newZoom = EditorGUILayout.Slider("Zoom", framing.Zoom, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float newRot = EditorGUILayout.FloatField("Rotación (°)", framing.RotationDegrees);
            bool newFlipX = EditorGUILayout.Toggle("Flip horizontal", framing.FlipHorizontal);
            bool newFlipY = EditorGUILayout.Toggle("Flip vertical", framing.FlipVertical);
            bool numericChanged = EditorGUI.EndChangeCheck();
            if (numericChanged)
            {
                Undo.RecordObject(character, "Edit framing fields");
                framing.Offset = newOffset;
                framing.Zoom = newZoom;
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(newRot);
                framing.FlipHorizontal = newFlipX;
                framing.FlipVertical = newFlipY;
                EditorUtility.SetDirty(character);
            }

            bool buttonChanged = DrawTransformButtons(character, framing);

            bool previewHold = CharacterArtMath.UseHoldArtForEditorPreview(
                CharacterArtEditorPreview.GetHoldPreview(character),
                Application.isPlaying);
            Sprite art = character.ResolveArt(framing.Situation, previewHold, 0);
            if (art == null)
                art = character.MasterArt != null ? character.MasterArt : character.Portrait;
            if (previewHold)
            {
                EditorGUILayout.LabelField(
                    "Previa: Hold Art" + (character.HoldArt != null ? "" : " (fallback — Hold Art vacío)"),
                    EditorStyles.miniBoldLabel);
            }

            Vector2 previewMaskSize;
            string previewSource;
            ResolvePreviewMaskSize(character, framing, out previewMaskSize, out previewSource);
            EditorGUILayout.LabelField(
                string.Format("Previa proporción máscara: {0:0.#}×{1:0.#} ({2})",
                    previewMaskSize.x, previewMaskSize.y, previewSource),
                EditorStyles.miniLabel);

            // Sincronizar Scene → Art ANTES de dibujar (antes el Push iba después y la
            // previa usaba framing mientras Scene podía tener Art del Rect tool).
            bool shouldPush = defaultChanged || numericChanged || buttonChanged;
            if (shouldPush || !CharacterPortraitMaskView.IsFramingApplySuspended)
                PushFramingToScene(character);

            // SuperCaida: pintar el Banner Mask vivo con ESTA ficha (sin pisar PreviewCharacter
            // serializado) para que la captura RT no diga «Abrí SuperCaidaBanner…» en vacío.
            if (framing.Situation == CharacterArtSituation.SuperCaida)
                EnsureBannerMaskShowsCharacter(character, framing);

            bool coverMask = ResolvePreviewCoverMask(character, framing);
            float layoutSizeW, layoutSizeH, layoutPosX, layoutPosY, layoutSx, layoutSy, layoutRot;
            string layoutSource;
            ResolvePreviewArtLayout(
                character, framing, art, previewMaskSize, coverMask,
                out layoutSizeW, out layoutSizeH, out layoutPosX, out layoutPosY,
                out layoutSx, out layoutSy, out layoutRot, out layoutSource);

            float expectW, expectH, expectX, expectY, expectSx, expectSy, expectRot;
            CharacterArtMath.ComputeMaskedArtLayout(
                Mathf.Max(1f, previewMaskSize.x), Mathf.Max(1f, previewMaskSize.y),
                art != null ? art.rect.width : 1f, art != null ? art.rect.height : 1f,
                framing.ToFraming(), coverMask,
                out expectW, out expectH, out expectX, out expectY,
                out expectSx, out expectSy, out expectRot);
            bool liveDiffers = CharacterArtMath.ArtLayoutDiffersFromFraming(
                layoutSizeW, layoutSizeH, layoutPosX, layoutPosY, layoutSx, layoutSy,
                expectW, expectH, expectX, expectY, expectSx, expectSy);
            if (liveDiffers)
            {
                EditorGUILayout.HelpBox(
                    string.Format(
                        "Scene Art ≠ framing.\nArt vivo: pos ({0:0.#},{1:0.#}) size {2:0.#}×{3:0.#} scale {4:0.##}\n"
                        + "Framing: pos ({5:0.#},{6:0.#}) size {7:0.#}×{8:0.#} scale {9:0.##}\n"
                        + "Fuente previa: {10}. Usá «Aplicar framing a Scene Art» o editá pan/zoom; "
                        + "tras Stop el Art de Play no debe mandar sobre la previa.",
                        layoutPosX, layoutPosY, layoutSizeW, layoutSizeH, layoutSx,
                        expectX, expectY, expectW, expectH, expectSx, layoutSource),
                    MessageType.Warning);
            }
            else
            {
                EditorGUILayout.LabelField(
                    string.Format("Previa = {0}: pos ({1:0.#},{2:0.#}) size {3:0.#}×{4:0.#} ×{5:0.##}",
                        layoutSource, layoutPosX, layoutPosY, layoutSizeW, layoutSizeH, layoutSx),
                    EditorStyles.miniLabel);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Aplicar framing a Scene Art",
                        "Reaplica Offset/Zoom/Rot/Flip de ESTA entrada al Mask/Art de Scene "
                        + "(asiento Portrait o Banner SuperCaida). Limpia Art residual tras Play/Stop."),
                    GUILayout.Height(22f)))
            {
                PushFramingToScene(character);
                buttonChanged = true;
                GUI.FocusControl(null);
                Repaint();
            }
            EditorGUILayout.EndHorizontal();

            Rect previewRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.ExpandWidth(true));
            previewRect.height = PreviewSize;
            previewRect.width = Mathf.Min(previewRect.width, PreviewSize * 1.8f);
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));

            bool inputChanged = HandlePreviewInput(previewRect, character, framing);
            CharacterPortraitMaskView previewView = FindMatchingMaskView(character, framing);
            // Captura literal Mask+Art → RenderTexture (sin fórmulas UV).
            MaskFramingPreviewDrawer.Draw(previewRect, previewView, art, previewMaskSize);

            if (MaskFramingPreviewDrawer.LastCaptureOk)
            {
                EditorGUILayout.LabelField(
                    "Previa = captura RT del Mask+Art (idéntica a Scene por construcción)",
                    EditorStyles.miniLabel);
            }
            else if (!string.IsNullOrEmpty(MaskFramingPreviewDrawer.LastCaptureError))
            {
                EditorGUILayout.HelpBox(
                    "Captura RT falló: " + MaskFramingPreviewDrawer.LastCaptureError,
                    MessageType.Warning);
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                string.Format("Off ({0:0.#},{1:0.#})  Z {2:0.##}  Rot {3:0}°  Flip {4}/{5}",
                    framing.Offset.x, framing.Offset.y, framing.Zoom,
                    framing.RotationDegrees,
                    framing.FlipHorizontal ? "H" : "-",
                    framing.FlipVertical ? "V" : "-"));
            if (GUILayout.Button("Reset", GUILayout.Width(64f)))
            {
                Undo.RecordObject(character, "Reset framing");
                framing.Offset = Vector2.zero;
                framing.Zoom = 1f;
                framing.RotationDegrees = 0f;
                framing.FlipHorizontal = false;
                framing.FlipVertical = false;
                EditorUtility.SetDirty(character);
                inputChanged = true;
            }
            EditorGUILayout.EndHorizontal();

            if (GUI.changed)
                EditorUtility.SetDirty(character);

            if (inputChanged)
                PushFramingToScene(character);

            return numericChanged || buttonChanged || inputChanged;
        }

        /// <summary>
        /// Dibuja el inspector por defecto, con un toggle de ojo al lado de Hold Art
        /// (SessionState; no serializa en el asset).
        /// </summary>
        private bool DrawPropertiesWithHoldPreviewToggle(CharacterDefinition character, bool showHoldPreviewToggle)
        {
            bool holdPreviewChanged = false;
            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.propertyPath == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.PropertyField(iterator, true);
                    continue;
                }

                if (iterator.name == "RewardFraming" || iterator.propertyPath == "RewardFraming")
                    continue;

                if (iterator.name == "ShopFraming" || iterator.propertyPath == "ShopFraming")
                    continue;

                if (showHoldPreviewToggle && (iterator.name == "HoldArt" || iterator.propertyPath == "HoldArt"))
                {
                    // PropertyField a ancho completo empuja/oculta un Toggle en Horizontal:
                    // reservar ancho a la derecha con GetControlRect + GUI.Toggle etiquetado.
                    bool on = CharacterArtEditorPreview.GetHoldPreview(character);
                    const float toggleW = 96f;
                    Rect line = EditorGUILayout.GetControlRect(true);
                    Rect propRect = new Rect(line.x, line.y, Mathf.Max(40f, line.width - toggleW - 6f), line.height);
                    Rect togRect = new Rect(propRect.xMax + 4f, line.y, toggleW, line.height);
                    EditorGUI.BeginProperty(propRect, new GUIContent("Hold Art"), iterator);
                    EditorGUI.PropertyField(propRect, iterator, new GUIContent("Hold Art"), true);
                    EditorGUI.EndProperty();

                    bool next = GUI.Toggle(
                        togRect,
                        on,
                        new GUIContent(
                            "VISUALIZAR",
                            "VISUALIZAR Hold Art en Inspector y Scene (solo editor; no se guarda ni afecta Play)"),
                        EditorStyles.miniButton);
                    if (next != on)
                    {
                        CharacterArtEditorPreview.SetHoldPreview(character, next);
                        holdPreviewChanged = true;
                        PushFramingToScene(character);
                        Repaint();
                    }

                    if (next && character.HoldArt == null)
                    {
                        EditorGUILayout.HelpBox(
                            "Hold Art vacío: la previa usa el fallback del pipeline (Master Art / legacy).",
                            MessageType.Info);
                    }

                    continue;
                }

                EditorGUILayout.PropertyField(iterator, true);
            }

            return holdPreviewChanged;
        }

        private bool DrawHoldPreviewControls(CharacterDefinition character)
        {
            SerializedProperty holdArt = serializedObject.FindProperty("HoldArt");
            if (holdArt == null)
                return false;

            bool on = CharacterArtEditorPreview.GetHoldPreview(character);
            const float toggleW = 96f;
            Rect line = EditorGUILayout.GetControlRect(true);
            Rect propRect = new Rect(line.x, line.y, Mathf.Max(40f, line.width - toggleW - 6f), line.height);
            Rect togRect = new Rect(propRect.xMax + 4f, line.y, toggleW, line.height);
            EditorGUI.BeginProperty(propRect, new GUIContent("Hold Art"), holdArt);
            EditorGUI.PropertyField(propRect, holdArt, new GUIContent("Hold Art"), true);
            EditorGUI.EndProperty();

            bool next = GUI.Toggle(
                togRect,
                on,
                new GUIContent(
                    "VISUALIZAR",
                    "VISUALIZAR Hold Art en Inspector y Scene (solo editor; no se guarda ni afecta Play)"),
                EditorStyles.miniButton);
            bool holdPreviewChanged = false;
            if (next != on)
            {
                CharacterArtEditorPreview.SetHoldPreview(character, next);
                holdPreviewChanged = true;
                PushFramingToScene(character);
                Repaint();
            }

            if (next && character.HoldArt == null)
            {
                EditorGUILayout.HelpBox(
                    "Hold Art vacío: la previa usa el fallback del pipeline (Master Art / legacy).",
                    MessageType.Info);
            }

            return holdPreviewChanged;
        }

        private static bool DrawTransformButtons(CharacterDefinition character, CharacterMaskFraming framing)
        {
            bool changed = false;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar 90° ↺", GUILayout.Height(22f)))
            {
                Undo.RecordObject(character, "Rotate framing CCW");
                framing.ApplyFraming(CharacterArtMath.WithRotationDelta(framing.ToFraming(), 90f));
                EditorUtility.SetDirty(character);
                changed = true;
            }
            if (GUILayout.Button("Rotar 90° ↻", GUILayout.Height(22f)))
            {
                Undo.RecordObject(character, "Rotate framing CW");
                framing.ApplyFraming(CharacterArtMath.WithRotationDelta(framing.ToFraming(), -90f));
                EditorUtility.SetDirty(character);
                changed = true;
            }
            if (GUILayout.Button("Flip H", GUILayout.Height(22f)))
            {
                Undo.RecordObject(character, "Flip framing H");
                framing.ApplyFraming(CharacterArtMath.WithFlipX(framing.ToFraming()));
                EditorUtility.SetDirty(character);
                changed = true;
            }
            if (GUILayout.Button("Flip V", GUILayout.Height(22f)))
            {
                Undo.RecordObject(character, "Flip framing V");
                framing.ApplyFraming(CharacterArtMath.WithFlipY(framing.ToFraming()));
                EditorUtility.SetDirty(character);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();
            return changed;
        }

        private const string PortraitMaskPath =
            "Assets/Malandro/Content/Masks/PortraitRoundedRect.asset";
        private const string SuperCaidaMaskPath =
            "Assets/Malandro/Content/Masks/SuperCaidaBannerMask.asset";

        /// <summary>
        /// Botones para crear MaskFramings desde el Inspector (ficha nueva no tiene lista usable).
        /// El dropdown Framing solo lista entradas existentes.
        /// </summary>
        private bool DrawAddDefaultFramingButtons(CharacterDefinition character)
        {
            bool hasPortrait = CharacterArtResolve.HasExactSituationFraming(
                character, CharacterArtSituation.Portrait);
            bool hasSuper = CharacterArtResolve.HasExactSituationFraming(
                character, CharacterArtSituation.SuperCaida);
            bool hasRival = CharacterArtResolve.HasExactSituationFraming(
                character, CharacterArtSituation.PortraitRival);

            if (hasPortrait && hasSuper && hasRival)
            {
                EditorGUILayout.LabelField(
                    "MaskFramings: Portrait + PortraitRival + SuperCaida OK.",
                    EditorStyles.miniLabel);
                return false;
            }

            bool changed = false;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Añadir Mask Framings", EditorStyles.boldLabel);

            if (!hasPortrait || !hasSuper)
            {
                if (GUILayout.Button(
                        new GUIContent(
                            "Crear framings por defecto (Portrait + SuperCaida)",
                            "Crea Portrait (PortraitRoundedRect) y SuperCaida (SuperCaidaBannerMask) si faltan."),
                        GUILayout.Height(26f)))
                {
                    Undo.RecordObject(character, "Create default MaskFramings");
                    MaskDefinition portraitMask = LoadMask(PortraitMaskPath);
                    MaskDefinition bannerMask = LoadMask(SuperCaidaMaskPath);
                    CharacterMaskFraming created;
                    bool ok = false;
                    if (!hasPortrait
                        && CharacterArtResolve.TryAddDefaultSituationFraming(
                            character, CharacterArtSituation.Portrait, portraitMask, out created))
                        ok = true;
                    if (!CharacterArtResolve.HasExactSituationFraming(
                            character, CharacterArtSituation.SuperCaida)
                        && CharacterArtResolve.TryAddDefaultSituationFraming(
                            character, CharacterArtSituation.SuperCaida, bannerMask, out created))
                        ok = true;
                    if (!ok)
                    {
                        EditorUtility.DisplayDialog(
                            "Malandro",
                            "No se pudieron crear los framings. Revisá que existan:\n"
                            + PortraitMaskPath + "\n" + SuperCaidaMaskPath,
                            "OK");
                    }
                    else
                    {
                        EditorUtility.SetDirty(character);
                        framingIndex = 0;
                        PushFramingToScene(character);
                        Repaint();
                        changed = true;
                        hasPortrait = CharacterArtResolve.HasExactSituationFraming(
                            character, CharacterArtSituation.Portrait);
                        hasSuper = CharacterArtResolve.HasExactSituationFraming(
                            character, CharacterArtSituation.SuperCaida);
                    }
                }
            }

            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(hasPortrait))
            {
                if (GUILayout.Button(
                        new GUIContent(
                            "Añadir framing Portrait",
                            "Situation Portrait + máscara PortraitRoundedRect."),
                        GUILayout.Height(24f)))
                {
                    if (TryAddSituationFraming(
                            character,
                            CharacterArtSituation.Portrait,
                            PortraitMaskPath,
                            "Add Portrait framing"))
                        changed = true;
                }
            }

            using (new EditorGUI.DisabledScope(hasSuper))
            {
                if (GUILayout.Button(
                        new GUIContent(
                            "Añadir framing SuperCaida",
                            "Situation SuperCaida + máscara SuperCaidaBannerMask."),
                        GUILayout.Height(24f)))
                {
                    if (TryAddSituationFraming(
                            character,
                            CharacterArtSituation.SuperCaida,
                            SuperCaidaMaskPath,
                            "Add SuperCaida framing"))
                        changed = true;
                }
            }
            EditorGUILayout.EndHorizontal();

            if (hasRival)
            {
                EditorGUILayout.LabelField(
                    "MaskFramings incluye PortraitRival (asientos RivalA/B).",
                    EditorStyles.miniLabel);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "Sin PortraitRival el asiento rival usa el framing Portrait (fallback).",
                    MessageType.Info);
                using (new EditorGUI.DisabledScope(!hasPortrait))
                {
                    if (GUILayout.Button(
                            new GUIContent(
                                "Añadir framing PortraitRival",
                                "Copia Mask/Offset/Zoom/Flip del Portrait."),
                            GUILayout.Height(24f)))
                    {
                        MaskDefinition fallbackMask = LoadMask(PortraitMaskPath);
                        Undo.RecordObject(character, "Add PortraitRival framing");
                        CharacterMaskFraming created;
                        if (!CharacterArtResolve.TryAddPortraitRivalFramingFromPortrait(
                                character, fallbackMask, out created))
                        {
                            EditorUtility.DisplayDialog(
                                "Malandro",
                                "No se pudo crear PortraitRival. Creá primero un framing Portrait.",
                                "OK");
                        }
                        else
                        {
                            EditorUtility.SetDirty(character);
                            framingIndex = character.MaskFramings.Length - 1;
                            PushFramingToScene(character);
                            Repaint();
                            changed = true;
                        }
                    }
                }
            }

            EditorGUILayout.EndVertical();
            return changed;
        }

        private bool TryAddSituationFraming(
            CharacterDefinition character,
            CharacterArtSituation situation,
            string maskPath,
            string undoLabel)
        {
            MaskDefinition mask = LoadMask(maskPath);
            Undo.RecordObject(character, undoLabel);
            CharacterMaskFraming created;
            if (!CharacterArtResolve.TryAddDefaultSituationFraming(
                    character, situation, mask, out created))
            {
                EditorUtility.DisplayDialog(
                    "Malandro",
                    "No se pudo crear el framing (" + situation + "). "
                    + "¿Ya existe o falta la máscara?\n" + maskPath,
                    "OK");
                return false;
            }

            EditorUtility.SetDirty(character);
            framingIndex = character.MaskFramings.Length - 1;
            PushFramingToScene(character);
            Repaint();
            return true;
        }

        private static MaskDefinition LoadMask(string path)
        {
            return AssetDatabase.LoadAssetAtPath<MaskDefinition>(path);
        }

        private static void PushFramingToScene(CharacterDefinition character)
        {
            // Reanuda Apply (Rect tool pudo haberlo suspendido) y sincroniza Scene/Prefab Mode.
            CharacterPortraitMaskView.SetSuspendFramingApply(false);
            CharacterPortraitMaskView.EditorRefreshViewsForCharacter(character);
            CharacterVisScreen.EditorRefreshAll();
            // Test Seat: aplicar Portrait aunque PreviewCharacter del asiento sea otro.
            ApplyFramingToTestSeatMask(character);
        }

        /// <summary>
        /// Si TestSeatCharacter es esta ficha y el asiento tiene Portrait Mask, aplica Portrait.
        /// (Seat Player no tiene máscara HUD; RivalA/Partner/RivalB sí.)
        /// </summary>
        private static void ApplyFramingToTestSeatMask(CharacterDefinition character)
        {
            CharacterPortraitMaskView testMask = FindTestSeatPortraitMask(character);
            if (testMask == null) return;
            bool hold = CharacterArtMath.UseHoldArtForEditorPreview(
                CharacterArtEditorPreview.GetHoldPreview(character),
                Application.isPlaying);
            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            CharacterArtSituation sit = layout != null
                ? MatchCastMath.PortraitSituationForSeat(layout.TestSeat)
                : CharacterArtSituation.Portrait;
            testMask.Apply(character, hold, sit, 0);
        }

        private static CharacterPortraitMaskView FindTestSeatPortraitMask(CharacterDefinition character)
        {
            if (character == null) return null;
            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (layout == null || layout.TestSeatCharacter != character) return null;

            // Player no tiene Portrait Mask en MatchCanvas; solo Partner/RivalA/RivalB.
            if (layout.TestSeat == SeatId.Player) return null;

            MatchUiRefs refs = Object.FindAnyObjectByType<MatchUiRefs>();
#if UNITY_EDITOR
            if (refs == null)
            {
                PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
                if (stage != null && stage.prefabContentsRoot != null)
                    refs = stage.prefabContentsRoot.GetComponent<MatchUiRefs>();
            }
#endif
            if (refs == null) return null;

            switch (layout.TestSeat)
            {
                case SeatId.Partner: return refs.PartnerPortraitMask;
                case SeatId.RivalA: return refs.RivalAPortraitMask;
                case SeatId.RivalB: return refs.RivalBPortraitMask;
                default: return null;
            }
        }

        private static void ResolvePreviewMaskSize(
            CharacterDefinition character,
            CharacterMaskFraming framing,
            out Vector2 size,
            out string source)
        {
            // Solo la vista cuya PreviewSituation coincide (Portrait ≠ Banner SuperCaida).
            CharacterPortraitMaskView view = FindMatchingMaskView(character, framing);
            if (view != null)
            {
                Vector2 seat = view.CurrentMaskRectSize;
                if (seat.x >= 1f && seat.y >= 1f)
                {
                    size = seat;
                    source = view.IsBannerMaskPreview
                        ? "Banner Mask (Prefab/Scene)"
                        : "Portrait Mask en " + view.SeatObjectNameOrParent();
                    return;
                }
            }

            if (framing != null && framing.Mask != null)
            {
                Vector2 def = framing.Mask.ResolvedSize;
                size = def.x >= 1f ? def : new Vector2(220f, 320f);
                source = "MaskDefinition (" + framing.Mask.name + ")";
                return;
            }

            size = new Vector2(220f, 320f);
            source = "fallback 220×320";
        }

        private static bool ResolvePreviewCoverMask(
            CharacterDefinition character,
            CharacterMaskFraming framing)
        {
            CharacterPortraitMaskView view = FindMatchingMaskView(character, framing);
            return view != null ? view.CoverMask : true;
        }

        private static CharacterPortraitMaskView FindMatchingMaskView(
            CharacterDefinition character,
            CharacterMaskFraming framing)
        {
            CharacterArtSituation wantSituation = framing != null
                ? framing.Situation
                : CharacterArtSituation.Portrait;
            // RivalA/B aplican PortraitRival; sin entrada propia usan framing Portrait (runtime).
            bool allowRivalFallbackToPortrait = wantSituation == CharacterArtSituation.Portrait
                && !CharacterArtResolve.HasExactSituationFraming(
                    character, CharacterArtSituation.PortraitRival);

            List<CharacterPortraitMaskView> views = CharacterPortraitMaskView.CollectEditorMaskViews();
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null) continue;

                bool uses = view.UsesCharacter(character)
                    || (!Application.isPlaying && view.ResolveEditModePreviewCharacter() == character);
                if (!uses) continue;

                CharacterArtSituation viewSit = view.ResolveApplySituation();
                if (!CharacterArtMath.PreviewSituationMatchesFraming(
                        viewSit, wantSituation, allowRivalFallbackToPortrait))
                    continue;
                return view;
            }

            // Portrait / PortraitRival + TestSeatCharacter: asiento de prueba.
            if (wantSituation == CharacterArtSituation.Portrait
                || wantSituation == CharacterArtSituation.PortraitRival)
            {
                CharacterPortraitMaskView test = FindTestSeatPortraitMask(character);
                if (test != null)
                {
                    CharacterArtSituation testSit = test.ResolveApplySituation();
                    if (CharacterArtMath.PreviewSituationMatchesFraming(
                            testSit, wantSituation, allowRivalFallbackToPortrait))
                        return test;
                }
            }

            return null;
        }

        /// <summary>
        /// Prefiere Art vivo solo de la misma situación (Portrait≠Banner). Si no hay vista, framing.
        /// </summary>
        private static void ResolvePreviewArtLayout(
            CharacterDefinition character,
            CharacterMaskFraming framing,
            Sprite art,
            Vector2 maskPixelSize,
            bool coverMask,
            out float sizeW,
            out float sizeH,
            out float posX,
            out float posY,
            out float scaleX,
            out float scaleY,
            out float rotationDegrees,
            out string source)
        {
            CharacterPortraitMaskView view = FindMatchingMaskView(character, framing);
            if (view != null
                && view.TryGetLiveArtLayout(
                    out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rotationDegrees))
            {
                source = view.IsBannerMaskPreview
                    ? "Scene Art (Banner Mask)"
                    : "Scene Art (" + view.SeatObjectNameOrParent() + ")";
                return;
            }

            float artW = art != null ? art.rect.width : 1f;
            float artH = art != null ? art.rect.height : 1f;
            CharacterArtMath.ComputeMaskedArtLayout(
                Mathf.Max(1f, maskPixelSize.x), Mathf.Max(1f, maskPixelSize.y),
                artW, artH, framing.ToFraming(), coverMask,
                out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rotationDegrees);
            source = "framing (sin vista Scene de esta situación)";
        }

        private const string MatchCanvasPrefabPath =
            "Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab";
        private const string SuperCaidaBannerPrefabPath =
            "Assets/Malandro/Prefabs/Combat/SuperCaidaBanner.prefab";
        private const string MalandroMatchScenePath =
            "Assets/Scenes/MalandroMatch.unity";

        private static void DrawSeatBindingHelp(CharacterDefinition character)
        {
            List<string> lines = BuildSeatBindingLines(character);
            List<CharacterPortraitMaskView> views = CharacterPortraitMaskView.CollectEditorMaskViews();
            bool hasLiveViews = views != null && views.Count > 0;

            if (!hasLiveViews)
            {
                EditorGUILayout.HelpBox(
                    "No hay Portrait Mask vivos en Editor.\n"
                    + "1) Abrí la escena Assets/Scenes/MalandroMatch.unity O el prefab MatchCanvas "
                    + "(doble clic / botón abajo).\n"
                    + "2) En MatchLayoutSettings: este personaje debe estar en Player Team o Rival Team "
                    + "(SeatA→Player/RivalA, SeatB→Partner/RivalB).\n"
                    + "3) Pulsá «Refrescar asientos desde equipos» (layout) o «Refrescar previa» abajo.\n"
                    + "Seat Player no tiene máscara HUD. SuperCaida → abrí SuperCaidaBanner.prefab.",
                    MessageType.Warning);
            }
            else if (lines.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "Aplica a: (ningún asiento muestra esta ficha todavía).\n"
                    + "• Metela en SeatA/SeatB del Team que sea Player/Rival Team en MatchLayoutSettings.\n"
                    + "• Pulsá «Refrescar previa desde equipos» abajo (o Refrescar en el Team/Layout).\n"
                    + "• Opcional: Test Seat = RivalA/B/Partner + Test Seat Character = esta ficha.\n"
                    + "Seat Player no tiene Portrait Mask. SuperCaida → SuperCaidaBanner.prefab.",
                    MessageType.Warning);
            }
            else
            {
                var sb = new StringBuilder();
                sb.AppendLine("Aplica a:");
                for (int i = 0; i < lines.Count; i++)
                    sb.AppendLine("• " + lines[i]);
                EditorGUILayout.HelpBox(sb.ToString().TrimEnd(), MessageType.None);
            }
        }

        private void DrawPreviewContextButtons(CharacterDefinition character)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(
                        "Refrescar previa desde equipos",
                        "Reaplica Player/Rival Team + Test Seat a los Portrait Mask vivos."),
                    GUILayout.Height(22f)))
            {
                MatchSeatCastPreview.RefreshSeats("character-inspector", log: true);
                PushFramingToScene(character);
                GUI.FocusControl(null);
                Repaint();
            }

            if (GUILayout.Button(
                    new GUIContent("Abrir MatchCanvas", "Prefab Mode — Portrait Masks de asiento."),
                    GUILayout.Height(22f)))
            {
                OpenPrefabOrScene(MatchCanvasPrefabPath, MalandroMatchScenePath);
            }

            if (GUILayout.Button(
                    new GUIContent(
                        "Abrir SuperCaidaBanner",
                        "Prefab Mode — Banner Mask para framing SuperCaida."),
                    GUILayout.Height(22f)))
            {
                OpenPrefabOrScene(SuperCaidaBannerPrefabPath, null);
            }
            EditorGUILayout.EndHorizontal();
        }

        private static void OpenPrefabOrScene(string prefabPath, string sceneFallback)
        {
            Object prefab = AssetDatabase.LoadAssetAtPath<Object>(prefabPath);
            if (prefab != null)
            {
                AssetDatabase.OpenAsset(prefab);
                return;
            }

            if (!string.IsNullOrEmpty(sceneFallback)
                && System.IO.File.Exists(sceneFallback))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    sceneFallback, UnityEditor.SceneManagement.OpenSceneMode.Single);
                return;
            }

            EditorUtility.DisplayDialog("Malandro", "No se encontró:\n" + prefabPath, "OK");
        }

        /// <summary>
        /// Aplica la ficha al Banner Mask vivo (Prefab Mode / Scene) sin cambiar PreviewCharacter.
        /// </summary>
        private static void EnsureBannerMaskShowsCharacter(
            CharacterDefinition character,
            CharacterMaskFraming framing)
        {
            if (character == null || framing == null) return;
            List<CharacterPortraitMaskView> views = CharacterPortraitMaskView.CollectEditorMaskViews();
            MaskDefinition bannerMask = framing.Mask != null
                ? framing.Mask
                : AssetDatabase.LoadAssetAtPath<MaskDefinition>(SuperCaidaMaskPath);
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null || !view.IsBannerMaskPreview) continue;
                if (CharacterVisScreen.ForeignToSelectedPreview(view, character)) continue;
                bool hold = CharacterArtEditorPreview.GetHoldPreview(character);
                view.Apply(character, hold, CharacterArtSituation.SuperCaida, 0, bannerMask);
            }
        }

        private static List<string> BuildSeatBindingLines(CharacterDefinition character)
        {
            var lines = new List<string>();
            if (character == null) return lines;

            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (layout != null && layout.TestSeatCharacter == character)
            {
                if (layout.TestSeat == SeatId.Player)
                {
                    lines.Add(
                        "Test Seat = Player (sin Portrait Mask HUD). "
                        + "Previa Portrait = framing de la ficha; usá RivalA/Partner/RivalB para Art vivo.");
                }
                else
                {
                    lines.Add(string.Format(
                        "{0} / SeatId.{1} (Test Seat → Portrait Mask)",
                        MatchCastMath.SeatObjectName(layout.TestSeat),
                        layout.TestSeat));
                }
            }

            // Cast en layout aunque aún no haya vistas vivas (ayuda a diagnosticar).
            if (layout != null)
            {
                SeatId[] seats = { SeatId.Partner, SeatId.RivalA, SeatId.RivalB };
                for (int s = 0; s < seats.Length; s++)
                {
                    CharacterDefinition cast = MatchCastResolver.CharacterFromTeamCast(
                        layout.PlayerTeam, layout.RivalTeam, seats[s]);
                    if (cast != character) continue;
                    string castLine = string.Format(
                        "Cast {0} ← {1} Seat{2} (MatchLayoutSettings)",
                        MatchCastMath.SeatObjectName(seats[s]),
                        MatchCastMath.SideForSeat(seats[s]) == TeamId.Us ? "Player Team" : "Rival Team",
                        MatchCastMath.SlotForSeat(seats[s]) == TeamSlot.A ? "A" : "B");
                    bool alreadyCast = false;
                    for (int j = 0; j < lines.Count; j++)
                    {
                        if (lines[j].Contains(MatchCastMath.SeatObjectName(seats[s])))
                        {
                            alreadyCast = true;
                            break;
                        }
                    }
                    if (!alreadyCast)
                        lines.Add(castLine);
                }
            }

            List<CharacterPortraitMaskView> views = CharacterPortraitMaskView.CollectEditorMaskViews();
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null || !view.UsesCharacter(character)) continue;
                string seatName = view.IsBannerMaskPreview
                    ? "Banner Mask / SuperCaida"
                    : view.SeatObjectNameOrParent();
                string how = view.PreviewCharacter == character
                    ? "PreviewCharacter"
                    : (!Application.isPlaying
                        && view.ResolveEditModePreviewCharacter() == character
                            ? "cast equipos"
                            : "Apply");
                Vector2 seatSize = view.CurrentMaskRectSize;
                string line = seatName + " (" + how + ", " + view.ResolveApplySituation() + ")";
                if (seatSize.x >= 1f && seatSize.y >= 1f)
                    line += string.Format(" — máscara {0:0}×{1:0}", seatSize.x, seatSize.y);

                if (view.DefaultMask != null)
                {
                    Vector2 def = view.DefaultMask.ResolvedSize;
                    if (CharacterArtMath.MaskAspectDiffers(seatSize.x, seatSize.y, def.x, def.y))
                    {
                        // Dato de layout vivo (anchors) vs tamaño de referencia del MaskDefinition;
                        // no implica asset roto — la previa usa el rect de Scene/Prefab.
                        line += string.Format(
                            " (rect vivo {0:0}×{1:0} ≠ ref MaskDefinition {2:0}×{3:0})",
                            seatSize.x, seatSize.y, def.x, def.y);
                    }
                }

                bool already = false;
                for (int j = 0; j < lines.Count; j++)
                {
                    if (lines[j].StartsWith(seatName, System.StringComparison.Ordinal)
                        || lines[j].Contains(seatName + " "))
                    {
                        already = true;
                        break;
                    }
                }
                if (!already)
                    lines.Add(line);
            }

            return lines;
        }

        private bool HandlePreviewInput(Rect previewRect, CharacterDefinition character, CharacterMaskFraming framing)
        {
            bool changed = false;
            Event e = Event.current;
            if (!previewRect.Contains(e.mousePosition) && e.type != EventType.MouseDrag && e.type != EventType.MouseUp)
                return false;

            if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(character, "Zoom framing");
                framing.ApplyFraming(CharacterArtMath.WithZoom(framing.ToFraming(), -e.delta.y * 0.05f));
                EditorUtility.SetDirty(character);
                e.Use();
                Repaint();
                changed = true;
            }

            if (e.type == EventType.MouseDown && e.button == 0 && previewRect.Contains(e.mousePosition))
            {
                dragging = true;
                draggingFraming = framing;
                lastMouse = e.mousePosition;
                e.Use();
            }

            if (e.type == EventType.MouseDrag && dragging && draggingFraming == framing)
            {
                Undo.RecordObject(character, "Pan framing");
                Vector2 delta = e.mousePosition - lastMouse;
                lastMouse = e.mousePosition;
                framing.ApplyFraming(CharacterArtMath.WithPan(framing.ToFraming(), delta.x, -delta.y));
                EditorUtility.SetDirty(character);
                e.Use();
                Repaint();
                changed = true;
            }

            if (e.type == EventType.MouseUp && e.button == 0 && draggingFraming == framing)
            {
                dragging = false;
                draggingFraming = null;
                e.Use();
            }

            return changed;
        }

        private void DrawRewardFramingPreview(CharacterDefinition character)
        {
            if (character.RewardFraming == null)
                character.RewardFraming = new CharacterRewardFraming();
            CharacterRewardFraming framing = character.RewardFraming;

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Reward framing — vista previa", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Seleccioná la ficha del personaje. La previa muestra el personaje dentro de la máscara Reward.\n"
                + "Arrastrá = pan. Rueda = zoom. No cambia Encuadre de combate ni Foto versus.",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            Vector2 offset = EditorGUILayout.Vector2Field("Offset (px locales de la máscara Reward)", framing.Offset);
            float zoom = EditorGUILayout.Slider("Zoom", framing.Zoom < CharacterArtMath.MinZoom ? 1f : framing.Zoom, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float rotation = EditorGUILayout.FloatField("Rotación (°)", framing.RotationDegrees);
            bool flipX = EditorGUILayout.Toggle("Flip horizontal", framing.FlipHorizontal);
            bool flipY = EditorGUILayout.Toggle("Flip vertical", framing.FlipVertical);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(character, "Edit Reward framing");
                framing.Offset = offset;
                framing.Zoom = zoom;
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(rotation);
                framing.FlipHorizontal = flipX;
                framing.FlipVertical = flipY;
                EditorUtility.SetDirty(character);
                PushRewardFramingToScene(character);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar -90°"))
            {
                Undo.RecordObject(character, "Rotate Reward framing");
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(framing.RotationDegrees - 90f);
                EditorUtility.SetDirty(character);
                PushRewardFramingToScene(character);
            }
            if (GUILayout.Button("Rotar +90°"))
            {
                Undo.RecordObject(character, "Rotate Reward framing");
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(framing.RotationDegrees + 90f);
                EditorUtility.SetDirty(character);
                PushRewardFramingToScene(character);
            }
            if (GUILayout.Button("Reset"))
            {
                Undo.RecordObject(character, "Reset Reward framing");
                framing.Offset = Vector2.zero;
                framing.Zoom = 1f;
                framing.RotationDegrees = 0f;
                framing.FlipHorizontal = false;
                framing.FlipVertical = false;
                EditorUtility.SetDirty(character);
                PushRewardFramingToScene(character);
            }
            EditorGUILayout.EndHorizontal();

            RewardMaskPreview maskPreview;
            ResolveRewardMask(out maskPreview);
            float previewH = 280f;
            float previewW = previewH * (maskPreview.RivalSize.x / Mathf.Max(1f, maskPreview.RivalSize.y));
            Rect previewRect = GUILayoutUtility.GetRect(previewW, previewH, GUILayout.ExpandWidth(false));
            Sprite art = character.ResolveArt(CharacterArtSituation.PortraitRival, false);
            if (art == null)
                art = character.ResolveArt(CharacterArtSituation.Portrait, false);
            if (art == null)
                art = character.MasterArt != null ? character.MasterArt : character.Portrait;
            DrawRewardPreview(previewRect, art, framing, maskPreview);
            HandleRewardPreviewInput(previewRect, character, framing, maskPreview.RivalSize);
        }

        private struct RewardMaskPreview
        {
            public Vector2 RivalSize;
            public Vector2 DrawnMaskSize;
            public Vector2 DrawnMaskCenter;
            public Sprite MaskSprite;
        }

        private static void ResolveRewardMask(out RewardMaskPreview preview)
        {
            preview = new RewardMaskPreview();
            preview.RivalSize = new Vector2(1009.39f, 1472.70f);
            preview.DrawnMaskSize = preview.RivalSize;
            preview.DrawnMaskCenter = Vector2.zero;
            preview.MaskSprite = null;
            bool preserveAspect = true;
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            bool foundRewardMask = false;
            RewardScreen[] screens = Object.FindObjectsByType<RewardScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < screens.Length; i++)
            {
                RewardScreen screen = screens[i];
                if (screen == null || screen.Portrait == null) continue;
                RectTransform mask = screen.Portrait.rectTransform.parent as RectTransform;
                if (mask != null && mask.rect.width > 1f && mask.rect.height > 1f)
                {
                    preview.RivalSize = new Vector2(mask.rect.width, mask.rect.height);
                    pivot = mask.pivot;
                }
                Image maskImage = mask != null ? mask.GetComponent<Image>() : null;
                if (maskImage != null)
                {
                    preview.MaskSprite = maskImage.sprite;
                    preserveAspect = maskImage.preserveAspect;
                }
                foundRewardMask = true;
                break;
            }

            if (!foundRewardMask)
            {
                CharacterVisScreen[] visScreens = Object.FindObjectsByType<CharacterVisScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < visScreens.Length; i++)
                {
                    CharacterVisScreen vis = visScreens[i];
                    if (vis == null || vis.RewardMask == null) continue;
                    RectTransform mask = vis.RewardMask;
                    if (mask.rect.width > 1f && mask.rect.height > 1f)
                    {
                        preview.RivalSize = new Vector2(mask.rect.width, mask.rect.height);
                        pivot = mask.pivot;
                    }
                    Image maskImage = mask.GetComponent<Image>();
                    if (maskImage != null)
                    {
                        preview.MaskSprite = maskImage.sprite;
                        preserveAspect = maskImage.preserveAspect;
                    }
                    break;
                }
            }

            if (preview.MaskSprite == null)
            {
                MaskDefinition maskDef = AssetDatabase.LoadAssetAtPath<MaskDefinition>("Assets/Malandro/Content/Masks/TeamPhotoMask.asset");
                if (maskDef != null)
                    preview.MaskSprite = maskDef.ResolvedMaskSprite;
            }

            Rect drawn = DrawnRewardMaskRect(preview.RivalSize, pivot, preview.MaskSprite, preserveAspect);
            preview.DrawnMaskSize = drawn.size;
            preview.DrawnMaskCenter = drawn.center;
        }

        /// <summary>
        /// Same drawn size Unity Image uses on FlowCanvas/Rival, including preserveAspect.
        /// Layout still uses the Rival rect; the mask clip uses this drawing rect.
        /// </summary>
        private static Rect DrawnRewardMaskRect(Vector2 rivalSize, Vector2 pivot, Sprite maskSprite, bool preserveAspect)
        {
            Rect rect = new Rect(-pivot.x * rivalSize.x, -pivot.y * rivalSize.y, rivalSize.x, rivalSize.y);
            if (!preserveAspect || maskSprite == null) return rect;

            Vector2 spriteSize = maskSprite.rect.size;
            if (spriteSize.x < 1f || spriteSize.y < 1f) return rect;

            float spriteRatio = spriteSize.x / spriteSize.y;
            float rectRatio = rect.width / Mathf.Max(1f, rect.height);
            if (spriteRatio > rectRatio)
            {
                float oldHeight = rect.height;
                rect.height = rect.width / spriteRatio;
                rect.y += (oldHeight - rect.height) * pivot.y;
            }
            else
            {
                float oldWidth = rect.width;
                rect.width = rect.height * spriteRatio;
                rect.x += (oldWidth - rect.width) * pivot.x;
            }

            return rect;
        }

        private static void DrawRewardPreview(
            Rect previewRect,
            Sprite art,
            CharacterRewardFraming framing,
            RewardMaskPreview maskPreview)
        {
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (art == null || art.texture == null) return;

            Vector2 rivalSize = maskPreview.RivalSize;
            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                rivalSize.x, rivalSize.y,
                art.rect.width, art.rect.height,
                framing.ToFraming(), true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            float scale = Mathf.Min(previewRect.width / Mathf.Max(1f, rivalSize.x), previewRect.height / Mathf.Max(1f, rivalSize.y));
            float canvasW = rivalSize.x * scale;
            float canvasH = rivalSize.y * scale;
            Rect canvasRect = new Rect(
                previewRect.x + (previewRect.width - canvasW) * 0.5f,
                previewRect.y + (previewRect.height - canvasH) * 0.5f,
                canvasW,
                canvasH);

            float drawW = sizeW * Mathf.Abs(sx) * scale;
            float drawH = sizeH * Mathf.Abs(sy) * scale;
            float cx = canvasRect.x - previewRect.x + canvasRect.width * 0.5f + posX * scale;
            float cy = canvasRect.y - previewRect.y + canvasRect.height * 0.5f - posY * scale;
            Rect artRect = new Rect(cx - drawW * 0.5f, cy - drawH * 0.5f, drawW, drawH);

            Vector2 maskSize = maskPreview.DrawnMaskSize;
            float maskW = maskSize.x * scale;
            float maskH = maskSize.y * scale;
            float maskCx = canvasRect.x - previewRect.x + canvasRect.width * 0.5f + maskPreview.DrawnMaskCenter.x * scale;
            float maskCy = canvasRect.y - previewRect.y + canvasRect.height * 0.5f - maskPreview.DrawnMaskCenter.y * scale;
            Rect maskPreviewRect = new Rect(maskCx - maskW * 0.5f, maskCy - maskH * 0.5f, maskW, maskH);

            Rect tex = art.textureRect;
            Rect uv = new Rect(
                tex.x / art.texture.width,
                tex.y / art.texture.height,
                tex.width / art.texture.width,
                tex.height / art.texture.height);
            if (sx < 0f)
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }
            if (sy < 0f)
            {
                uv.y += uv.height;
                uv.height = -uv.height;
            }

            GUI.BeginClip(previewRect);
            Matrix4x4 previous = GUI.matrix;
            try
            {
                GUIUtility.RotateAroundPivot(-rot, new Vector2(cx, cy));
                GUI.DrawTextureWithTexCoords(artRect, art.texture, uv, true);
            }
            finally
            {
                GUI.matrix = previous;
            }

            Color coverColor = new Color(0.12f, 0.12f, 0.14f, 1f);
            Rect canvasLocal = new Rect(
                canvasRect.x - previewRect.x,
                canvasRect.y - previewRect.y,
                canvasRect.width,
                canvasRect.height);
            if (maskPreviewRect.yMin > canvasLocal.yMin)
                EditorGUI.DrawRect(new Rect(canvasLocal.x, canvasLocal.y, canvasLocal.width, maskPreviewRect.yMin - canvasLocal.yMin), coverColor);
            if (maskPreviewRect.yMax < canvasLocal.yMax)
                EditorGUI.DrawRect(new Rect(canvasLocal.x, maskPreviewRect.yMax, canvasLocal.width, canvasLocal.yMax - maskPreviewRect.yMax), coverColor);
            if (maskPreviewRect.xMin > canvasLocal.xMin)
                EditorGUI.DrawRect(new Rect(canvasLocal.x, maskPreviewRect.y, maskPreviewRect.xMin - canvasLocal.xMin, maskPreviewRect.height), coverColor);
            if (maskPreviewRect.xMax < canvasLocal.xMax)
                EditorGUI.DrawRect(new Rect(maskPreviewRect.xMax, maskPreviewRect.y, canvasLocal.xMax - maskPreviewRect.xMax, maskPreviewRect.height), coverColor);

            Texture2D cover = GetRewardMaskCover(maskPreview.MaskSprite, maskPreviewRect);
            if (cover != null)
            {
                GUI.DrawTexture(maskPreviewRect, cover, ScaleMode.StretchToFill, true);
            }

            GUI.EndClip();
            Rect maskOutline = new Rect(
                previewRect.x + maskPreviewRect.x,
                previewRect.y + maskPreviewRect.y,
                maskPreviewRect.width,
                maskPreviewRect.height);
            Handles.DrawSolidRectangleWithOutline(maskOutline, Color.clear, new Color(1f, 1f, 1f, 0.35f));
        }

        private void HandleRewardPreviewInput(
            Rect previewRect,
            CharacterDefinition character,
            CharacterRewardFraming framing,
            Vector2 maskSize)
        {
            Event e = Event.current;
            if (e == null) return;
            float scale = Mathf.Min(previewRect.width / Mathf.Max(1f, maskSize.x), previewRect.height / Mathf.Max(1f, maskSize.y));
            if (scale < 0.0001f) scale = 1f;

            if (e.type == EventType.MouseDown && e.button == 0 && previewRect.Contains(e.mousePosition))
            {
                rewardDragging = true;
                rewardLastMouse = e.mousePosition;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && rewardDragging)
            {
                Vector2 delta = e.mousePosition - rewardLastMouse;
                rewardLastMouse = e.mousePosition;
                Undo.RecordObject(character, "Pan Reward framing");
                framing.Offset += new Vector2(delta.x / scale, -delta.y / scale);
                EditorUtility.SetDirty(character);
                PushRewardFramingToScene(character);
                e.Use();
                Repaint();
            }
            else if (e.type == EventType.MouseUp && rewardDragging)
            {
                rewardDragging = false;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(character, "Zoom Reward framing");
                float zoom = framing.Zoom < CharacterArtMath.MinZoom ? 1f : framing.Zoom;
                framing.Zoom = Mathf.Clamp(zoom - e.delta.y * 0.05f, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
                EditorUtility.SetDirty(character);
                PushRewardFramingToScene(character);
                e.Use();
                Repaint();
            }
        }

        private static Texture2D GetRewardMaskCover(Sprite maskSprite, Rect previewRect)
        {
            if (maskSprite == null || maskSprite.texture == null) return null;
            int width = Mathf.Max(8, Mathf.RoundToInt(previewRect.width));
            int height = Mathf.Max(8, Mathf.RoundToInt(previewRect.height));
            long key = width * 73856093L ^ height * 19349663L ^ maskSprite.GetEntityId().GetHashCode();
            Texture2D cached;
            if (RewardMaskCoverCache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Texture2D source = ReadableRewardMask(maskSprite.texture);
            if (source == null) return null;
            Rect spriteRect = maskSprite.textureRect;
            Color32[] pixels = new Color32[width * height];
            Color32 background = new Color32(20, 20, 20, 255);
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float maskY = spriteRect.y + v * spriteRect.height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float maskX = spriteRect.x + u * spriteRect.width;
                    float alpha = source.GetPixelBilinear(maskX / source.width, maskY / source.height).a;
                    background.a = (byte)Mathf.Clamp(Mathf.RoundToInt((1f - alpha) * 255f), 0, 255);
                    pixels[y * width + x] = background;
                }
            }

            Texture2D cover = new Texture2D(width, height, TextureFormat.RGBA32, false);
            cover.hideFlags = HideFlags.HideAndDontSave;
            cover.wrapMode = TextureWrapMode.Clamp;
            cover.filterMode = FilterMode.Bilinear;
            cover.SetPixels32(pixels);
            cover.Apply(false, true);
            RewardMaskCoverCache[key] = cover;
            if (source != maskSprite.texture)
                Object.DestroyImmediate(source);
            return cover;
        }

        private static Texture2D ReadableRewardMask(Texture texture)
        {
            Texture2D readable = texture as Texture2D;
            if (readable != null)
            {
                try
                {
                    readable.GetPixel(0, 0);
                    return readable;
                }
                catch (UnityException)
                {
                }
            }

            RenderTexture rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(texture, rt);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0f, 0f, texture.width, texture.height), 0, 0);
            copy.Apply(false, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            return copy;
        }

        private void DrawShopFramingPreview(CharacterDefinition character)
        {
            if (character.ShopFraming == null)
                character.ShopFraming = new CharacterShopFraming();
            CharacterShopFraming framing = character.ShopFraming;

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Shop framing — vista previa", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Seleccioná la ficha del personaje. La previa muestra el personaje dentro de la máscara de tienda.\n"
                + "Arrastrá = pan. Rueda = zoom. No cambia Encuadre de combate, Foto versus ni Reward framing.",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            Vector2 offset = EditorGUILayout.Vector2Field("Offset (px locales de la máscara de tienda)", framing.Offset);
            float zoom = EditorGUILayout.Slider("Zoom tienda", framing.Zoom < CharacterArtMath.MinZoom ? 1f : framing.Zoom, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float rotation = EditorGUILayout.FloatField("Rotación tienda (°)", framing.RotationDegrees);
            bool flipX = EditorGUILayout.Toggle("Flip horizontal tienda", framing.FlipHorizontal);
            bool flipY = EditorGUILayout.Toggle("Flip vertical tienda", framing.FlipVertical);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(character, "Edit Shop framing");
                framing.Offset = offset;
                framing.Zoom = zoom;
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(rotation);
                framing.FlipHorizontal = flipX;
                framing.FlipVertical = flipY;
                EditorUtility.SetDirty(character);
                PushShopFramingToScene(character);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar tienda -90°"))
            {
                Undo.RecordObject(character, "Rotate Shop framing");
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(framing.RotationDegrees - 90f);
                EditorUtility.SetDirty(character);
                PushShopFramingToScene(character);
            }
            if (GUILayout.Button("Rotar tienda +90°"))
            {
                Undo.RecordObject(character, "Rotate Shop framing");
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(framing.RotationDegrees + 90f);
                EditorUtility.SetDirty(character);
                PushShopFramingToScene(character);
            }
            if (GUILayout.Button("Reset tienda"))
            {
                Undo.RecordObject(character, "Reset Shop framing");
                framing.Offset = Vector2.zero;
                framing.Zoom = 1f;
                framing.RotationDegrees = 0f;
                framing.FlipHorizontal = false;
                framing.FlipVertical = false;
                EditorUtility.SetDirty(character);
                PushShopFramingToScene(character);
            }
            EditorGUILayout.EndHorizontal();

            RewardMaskPreview maskPreview;
            ResolveShopMask(out maskPreview);
            float previewH = 280f;
            float previewW = previewH * (maskPreview.RivalSize.x / Mathf.Max(1f, maskPreview.RivalSize.y));
            Rect previewRect = GUILayoutUtility.GetRect(previewW, previewH, GUILayout.ExpandWidth(false));
            Sprite art = character.ResolveArt(CharacterArtSituation.Portrait, false);
            if (art == null)
                art = character.MasterArt != null ? character.MasterArt : character.Portrait;
            CharacterRewardFraming previewFraming = new CharacterRewardFraming
            {
                Offset = framing.Offset,
                Zoom = framing.Zoom,
                RotationDegrees = framing.RotationDegrees,
                FlipHorizontal = framing.FlipHorizontal,
                FlipVertical = framing.FlipVertical
            };
            DrawRewardPreview(previewRect, art, previewFraming, maskPreview);
            HandleShopPreviewInput(previewRect, character, framing, maskPreview.RivalSize);
        }

        private static void ResolveShopMask(out RewardMaskPreview preview)
        {
            preview = new RewardMaskPreview();
            preview.RivalSize = new Vector2(900f, 1400f);
            preview.DrawnMaskSize = preview.RivalSize;
            preview.DrawnMaskCenter = Vector2.zero;
            preview.MaskSprite = null;
            bool preserveAspect = false;
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            StoreScreen[] screens = Object.FindObjectsByType<StoreScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < screens.Length; i++)
            {
                StoreScreen screen = screens[i];
                if (screen == null || screen.PortraitMask == null) continue;
                RectTransform mask = screen.PortraitMask;
                if (mask.rect.width > 1f && mask.rect.height > 1f)
                {
                    preview.RivalSize = new Vector2(mask.rect.width, mask.rect.height);
                    pivot = mask.pivot;
                }
                Image maskImage = screen.PortraitMaskImage != null ? screen.PortraitMaskImage : mask.GetComponent<Image>();
                if (maskImage != null)
                {
                    preview.MaskSprite = maskImage.sprite;
                    preserveAspect = maskImage.preserveAspect;
                }
                break;
            }

            if (preview.MaskSprite == null)
            {
                MaskDefinition maskDef = AssetDatabase.LoadAssetAtPath<MaskDefinition>("Assets/Malandro/Content/Masks/ShopPortraitMask.asset");
                if (maskDef != null)
                    preview.MaskSprite = maskDef.ResolvedMaskSprite;
            }

            Rect drawn = DrawnRewardMaskRect(preview.RivalSize, pivot, preview.MaskSprite, preserveAspect);
            preview.DrawnMaskSize = drawn.size;
            preview.DrawnMaskCenter = drawn.center;
        }

        private void HandleShopPreviewInput(
            Rect previewRect,
            CharacterDefinition character,
            CharacterShopFraming framing,
            Vector2 maskSize)
        {
            Event e = Event.current;
            if (e == null) return;
            float scale = Mathf.Min(previewRect.width / Mathf.Max(1f, maskSize.x), previewRect.height / Mathf.Max(1f, maskSize.y));
            if (scale < 0.0001f) scale = 1f;

            if (e.type == EventType.MouseDown && e.button == 0 && previewRect.Contains(e.mousePosition))
            {
                shopDragging = true;
                shopLastMouse = e.mousePosition;
                e.Use();
            }

            if (shopDragging && e.type == EventType.MouseDrag && e.button == 0)
            {
                Vector2 delta = e.mousePosition - shopLastMouse;
                shopLastMouse = e.mousePosition;
                Undo.RecordObject(character, "Pan Shop framing");
                framing.Offset += new Vector2(delta.x / scale, -delta.y / scale);
                EditorUtility.SetDirty(character);
                PushShopFramingToScene(character);
                e.Use();
                Repaint();
            }

            if (e.type == EventType.MouseUp && e.button == 0)
                shopDragging = false;

            if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(character, "Zoom Shop framing");
                float next = framing.Zoom - e.delta.y * 0.03f;
                if (next < CharacterArtMath.MinZoom) next = CharacterArtMath.MinZoom;
                if (next > CharacterArtMath.MaxZoom) next = CharacterArtMath.MaxZoom;
                framing.Zoom = next;
                EditorUtility.SetDirty(character);
                PushShopFramingToScene(character);
                e.Use();
                Repaint();
            }
        }

        private static void PushShopFramingToScene(CharacterDefinition character)
        {
            if (character == null || EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            StoreScreen[] screens = Object.FindObjectsByType<StoreScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < screens.Length; i++)
            {
                StoreScreen screen = screens[i];
                if (screen == null || screen.Shopkeeper != character) continue;
                screen.RefreshShopFraming(character);
                EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
            }

            CharacterVisScreen.EditorRefreshAll();
        }

        private static void PushRewardFramingToScene(CharacterDefinition character)
        {
            if (character == null || EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            RewardScreen[] screens = Object.FindObjectsByType<RewardScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < screens.Length; i++)
            {
                RewardScreen screen = screens[i];
                if (screen == null || screen.PreviewCharacter != character) continue;
                screen.RefreshRewardFraming(character);
                EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
            }

            CharacterVisScreen.EditorRefreshAll();
        }

    }
}
