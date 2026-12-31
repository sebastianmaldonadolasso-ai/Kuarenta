using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Inspector de ítem: códex multi-idioma, máscara + arte, previa en Powerup 0/1.
    /// Edita MaskFramings vía SerializedProperty para que Save persista MaskSize/Offset.
    /// </summary>
    [CustomEditor(typeof(ItemDefinition))]
    public sealed class ItemDefinitionArtEditor : UnityEditor.Editor
    {
        private const float PreviewSize = 200f;
        private const string ItemIconMaskPath =
            "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset";
        private const string MatchCanvasPrefabPath =
            "Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab";

        private int framingIndex;
        private bool draggingArt;
        private Vector2 lastMouse;

        public override void OnInspectorGUI()
        {
            ItemDefinition item = (ItemDefinition)target;

            serializedObject.Update();
            SerializedProperty tierProp = serializedObject.FindProperty("Tier");
            int tierBefore = tierProp != null ? tierProp.intValue : 0;

            // Draw Tier alone with its own change check (enum EndChangeCheck is flaky).
            bool tierFieldChanged = false;
            if (tierProp != null)
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(
                    tierProp,
                    new GUIContent(
                        "Tier / Rareza",
                        "Gris/Azul/Morado/Dorado → Assets/Items/base → Powerup Tier Base."),
                    true);
                tierFieldChanged = EditorGUI.EndChangeCheck();
            }

            EditorGUI.BeginChangeCheck();
            DrawDefaultItemProperties(skipTier: true);
            bool defaultChanged = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();

            int tierAfter = tierProp != null ? tierProp.intValue : tierBefore;
            bool tierChanged = tierFieldChanged || tierAfter != tierBefore;
            if (tierChanged)
            {
                ItemTier tier = ItemMath.ClampTier((ItemTier)tierAfter);
                Debug.Log(
                    "[Malandro] Tier SerializedProperty change: "
                    + (ItemTier)tierBefore + " → " + tier
                    + " (int " + tierBefore + " → " + tierAfter + ")");
                PushTierBaseToScene(item, tier);
                Repaint();
            }

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Encuadre — máscara + arte (como personajes)", EditorStyles.boldLabel);

            EditorGUILayout.HelpBox(
                "Powerup 0 / Powerup 1 = slots inferiores del HUD.\n"
                + "Item Mask del Powerup usa el tamaño estándar del slot. Un ítem nuevo llena el mismo cuadro sin ajustar Mask Size.\n"
                + "Rect Tool en Item Mask puede mover la máscara. «Aplicar a Powerup» reaplica el tamaño estándar. Offset, pan y zoom siguen en la ficha.\n"
                + "Códex Description: pestañas EN/PT/FR/ES (+ locale). Ítems no usan Hold Art.\n"
                + "Tier (Gris/Azul/Morado/Dorado) → fondo Assets/Items/base/{gris|azul|…}.png detrás del Art.\n"
                + "Tipo + Cooldown: Cantidad pertenece a la Unidad. Por turno espera Cantidad turnos tuyos. Por partida = usos en la pelea.\n"
                + "Arte: Assets/Items/<categoría>/resources/.",
                MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent("Abrir MatchCanvas", "Prefab Mode — Powerup 0/1."),
                    GUILayout.Height(22f)))
            {
                Object prefab = AssetDatabase.LoadAssetAtPath<Object>(MatchCanvasPrefabPath);
                if (prefab != null) AssetDatabase.OpenAsset(prefab);
                else
                    EditorUtility.DisplayDialog("Malandro", "No se encontró:\n" + MatchCanvasPrefabPath, "OK");
            }
            if (GUILayout.Button(
                    new GUIContent(
                        "Aplicar a Powerup 0/1",
                        "Reaplica máscara/arte + Tier Base a Powerup 0/1."),
                    GUILayout.Height(22f)))
            {
                PushFramingToScene(item);
                PushTierBaseToScene(item, item.Tier);
                defaultChanged = true;
            }
            EditorGUILayout.EndHorizontal();

            if (item.MasterArt == null)
            {
                EditorGUILayout.HelpBox(
                    "Master Art vacío: asigná un Sprite (p. ej. Assets/Items/.../resources/).",
                    MessageType.Warning);
            }

            bool addedFraming = DrawAddDefaultFramingButtons(item);
            if (addedFraming)
                defaultChanged = true;

            SerializedProperty framingsProp = serializedObject.FindProperty("MaskFramings");
            if (framingsProp == null || !framingsProp.isArray || framingsProp.arraySize == 0)
            {
                EditorGUILayout.HelpBox(
                    "Mask Framings vacío: usá «Crear máscara por defecto».",
                    MessageType.Warning);
                if (defaultChanged)
                    PushFramingToScene(item);
                return;
            }

            framingIndex = Mathf.Clamp(framingIndex, 0, framingsProp.arraySize - 1);
            string[] labels = new string[framingsProp.arraySize];
            for (int i = 0; i < labels.Length; i++)
            {
                ItemMaskFraming f = item.MaskFramings != null && i < item.MaskFramings.Length
                    ? item.MaskFramings[i]
                    : null;
                string maskName = f != null && f.Mask != null ? f.Mask.name : "(sin máscara)";
                string sit = f != null ? f.ResolvedKey : "?";
                labels[i] = i + ": " + sit + " / " + maskName;
            }

            EditorGUI.BeginChangeCheck();
            framingIndex = EditorGUILayout.Popup("Framing", framingIndex, labels);
            bool framingSelectionChanged = EditorGUI.EndChangeCheck();

            SerializedProperty entryProp = framingsProp.GetArrayElementAtIndex(framingIndex);
            ItemMaskFraming framing = item.MaskFramings[framingIndex];
            if (entryProp == null || framing == null)
            {
                EditorGUILayout.HelpBox("Entrada de framing nula.", MessageType.Warning);
                if (defaultChanged)
                    PushFramingToScene(item);
                return;
            }

            EditorGUILayout.LabelField(
                "Máscara asset: " + (framing.Mask != null ? framing.Mask.name : "(ninguna)")
                + "   |   Situación: " + framing.ResolvedKey,
                EditorStyles.boldLabel);

            bool maskChanged = DrawMaskControlsSerialized(entryProp);
            bool artChanged = DrawArtControlsSerialized(entryProp);
            bool buttonChanged = DrawArtTransformButtonsSerialized(entryProp, framing);

            if (maskChanged || artChanged || buttonChanged)
            {
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(item);
            }

            framing = item.MaskFramings[framingIndex];

            Sprite art = item.ResolveArt(framing.Situation);
            if (art == null)
                art = item.MasterArt;

            Rect previewRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.ExpandWidth(true));
            previewRect.height = PreviewSize;
            previewRect.width = Mathf.Min(previewRect.width, PreviewSize * 1.6f);
            if (framing.Situation == ItemArtSituation.Reward)
                DrawRewardPreview(previewRect, framing, art, item.Tier);
            else
                DrawFramedPreview(previewRect, framing, art, item.Tier);

            bool inputChanged = HandleArtPreviewInputSerialized(previewRect, entryProp, framing);
            if (inputChanged)
            {
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(item);
                framing = item.MaskFramings[framingIndex];
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                string.Format(
                    "Mask ({0:0.#},{1:0.#}) □{2:0}  |  Art Off ({3:0.#},{4:0.#}) Z {5:0.##}",
                    framing.MaskOffset.x, framing.MaskOffset.y, ItemMath.DefaultSquareMaskSize,
                    framing.Offset.x, framing.Offset.y, framing.Zoom),
                EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            if (defaultChanged || maskChanged || artChanged || framingSelectionChanged
                || buttonChanged || inputChanged)
                PushFramingToScene(item);
        }

        private void DrawDefaultItemProperties(bool skipTier = false)
        {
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

                if (iterator.name == "Tier" || iterator.propertyPath == "Tier")
                {
                    if (skipTier) continue;
                    EditorGUILayout.PropertyField(
                        iterator,
                        new GUIContent(
                            "Tier",
                            "Rareza visual. Cambia el fondo Tier Base en Powerup 0/1 (Assets/Items/base)."),
                        true);
                    continue;
                }

                if (iterator.name == "TypeFlags" || iterator.propertyPath == "TypeFlags")
                {
                    DrawTypeFlagsAndCooldown(iterator);
                    continue;
                }

                // Cooldown fields: solo vía DrawTypeFlagsAndCooldown (Consumable o Cooldown).
                if (iterator.name == "CooldownKind" || iterator.propertyPath == "CooldownKind"
                    || iterator.name == "CooldownCount" || iterator.propertyPath == "CooldownCount")
                    continue;

                if (iterator.name == "EffectKind" || iterator.propertyPath == "EffectKind")
                {
                    DrawEffectBlock();
                    continue;
                }

                if (iterator.name == "EffectDurationTurns" || iterator.propertyPath == "EffectDurationTurns"
                    || iterator.name == "EffectDurationUnit" || iterator.propertyPath == "EffectDurationUnit"
                    || iterator.name == "ExtraCaidaDamage" || iterator.propertyPath == "ExtraCaidaDamage"
                    || iterator.name == "Multiplicador" || iterator.propertyPath == "Multiplicador"
                    || iterator.name == "HealHp" || iterator.propertyPath == "HealHp"
                    || iterator.name == "CartonCardsRequired" || iterator.propertyPath == "CartonCardsRequired"
                    || iterator.name == "CartonStrikeDamage" || iterator.propertyPath == "CartonStrikeDamage"
                    || iterator.name == "AiMinTableCards"
                    || iterator.name == "PlayerMinTableCards"
                    || iterator.name == "AiBlockOnlyUsableItems"
                    || iterator.name == "CardBlockCount"
                    || iterator.name == "Estado"
                    || iterator.name == "PoisonDamagePerTurn"
                    || iterator.name == "PoisonAmount"
                    || iterator.name == "PoisonDurationRounds"
                    || iterator.name == "CleanseFallbackHealHp"
                    || iterator.name == "AiHoldCleanse"
                    || iterator.name == "AiStatusOnlyOnCaida")
                    continue;

                if (iterator.name == "Id" || iterator.propertyPath == "Id")
                {
                    EditorGUILayout.PropertyField(
                        iterator,
                        new GUIContent("Id", "Único. Al duplicar el asset se asigna uno nuevo si choca."),
                        true);
                    ItemDefinition current = (ItemDefinition)target;
                    if (ItemDefinitionIdGuard.HasDuplicateId(current))
                    {
                        EditorGUILayout.HelpBox(
                            "Id duplicado: «" + current.ResolvedId
                            + "». Cambiá el Id o usá «Asignar Id único».",
                            MessageType.Error);
                        if (GUILayout.Button("Asignar Id único", GUILayout.Height(20f)))
                            ItemDefinitionIdGuard.AssignUniqueId(current);
                    }

                    continue;
                }

                if (iterator.name == "MaskFramings" || iterator.propertyPath == "MaskFramings")
                {
                    EditorGUILayout.HelpBox(
                        "Mask Framings: usá los controles de Máscara/Arte de abajo (serializan al Save).",
                        MessageType.None);
                    continue;
                }

                if (iterator.name == "CodexDescription" || iterator.propertyPath == "CodexDescription")
                {
                    EditorGUILayout.PropertyField(
                        iterator,
                        new GUIContent(
                            "Codex Description",
                            "Qué hace el ítem. Pestañas EN / PT / FR / ES (+ locale)."),
                        true);
                    continue;
                }

                if (iterator.name == "CodexStory" || iterator.propertyPath == "CodexStory")
                {
                    EditorGUILayout.PropertyField(
                        iterator,
                        new GUIContent("Codex Story", "Historia / lore del ítem."),
                        true);
                    continue;
                }

                if (iterator.name == "Precio" || iterator.propertyPath == "Precio")
                {
                    EditorGUILayout.PropertyField(
                        iterator,
                        new GUIContent(
                            "Precio",
                            "Vacío = precio estándar del tier. Un número reemplaza ese estándar."),
                        true);
                    ItemDefinition priced = (ItemDefinition)target;
                    EditorGUILayout.LabelField(
                        "Precio en tienda: " + priced.ResolvedShopPriceText,
                        EditorStyles.miniLabel);
                    continue;
                }

                if (iterator.name == "RivalItem")
                {
                    var rivalLabel = new GUIContent("Ítem de rival", iterator.tooltip);
                    bool owned = serializedObject.FindProperty("ExclusiveCharacter").objectReferenceValue != null
                        || serializedObject.FindProperty("ExclusiveTeam").objectReferenceValue != null;
                    bool locked = owned || (iterator.boolValue
                        && ItemPoolRosterSync.InRivalFolder(AssetDatabase.GetAssetPath(target)));
                    if (locked)
                    {
                        using (new EditorGUI.DisabledScope(true))
                            EditorGUILayout.Toggle(rivalLabel, true);
                    }
                    else
                    {
                        EditorGUILayout.PropertyField(iterator, rivalLabel, true);
                    }
                    if (owned || iterator.boolValue)
                    {
                        EditorGUILayout.HelpBox(
                            owned
                                ? "Su dueño lo lleva y lo usa como rival. Solo se obtiene al vencerlo: sale en una de las dos recompensas si la tabla de tiers de Reward ofrece su tier o uno superior (interruptor Rival Items Respect Tiers). Fuera del pool general y de la tienda."
                                : "Asigná Exclusive Character o Exclusive Team para que alguien lo lleve y lo suelte. Mientras tanto queda fuera del pool general.",
                            owned ? MessageType.Info : MessageType.Warning);
                    }
                    continue;
                }

                EditorGUILayout.PropertyField(iterator, true);
            }
        }

        private void DrawEffectBlock()
        {
            SerializedProperty kindProp = serializedObject.FindProperty("EffectKind");
            SerializedProperty turnsProp = serializedObject.FindProperty("EffectDurationTurns");
            SerializedProperty unitProp = serializedObject.FindProperty("EffectDurationUnit");
            SerializedProperty dmgProp = serializedObject.FindProperty("ExtraCaidaDamage");
            SerializedProperty multProp = serializedObject.FindProperty("Multiplicador");
            SerializedProperty healProp = serializedObject.FindProperty("HealHp");
            SerializedProperty cartonCardsProp = serializedObject.FindProperty("CartonCardsRequired");
            SerializedProperty cartonDamageProp = serializedObject.FindProperty("CartonStrikeDamage");
            if (kindProp == null || turnsProp == null || unitProp == null || dmgProp == null || multProp == null) return;

            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Efecto de combate", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Reusable: duplicá este asset, cambiá nombre / Id / arte / X / Y. "
                + "No hace falta código nuevo.\n"
                + "Al activar: durante X turnos, caída tuya o de tu compañero hace +Y. "
                + "Multiplicador 0, 1 o vacío no aplica. 2 duplica el daño de caída "
                + "después de sumar los bonos planos. Varios multiplicadores activos se multiplican en secuencia. "
                + (kindProp.enumValueIndex == (int)ItemEffectKind.StatusOnCaida
                    ? "El cooldown empieza cuando termina la ventana del efecto. "
                    : "El cooldown corre desde que se usa el ítem, en paralelo con el efecto. ")
                + "Mientras dura el efecto el ítem no se puede volver a usar.",
                MessageType.Info);

            string[] kindLabels =
            {
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.None),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.CaidaBonus),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.CardReveal),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.CardSwap),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.HandRefresh),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.HpRecover),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.CartonStrike),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.PartnerCaidaDouble),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.EvenCaidaRankBase),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.CaptureThreeHeal),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.FirstHandRankBias),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.RankSevenKnockdownBonus),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.FirstIncomingKnockdownBlock),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.PartnerRankEcho),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.TableFaceDown),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.ItemBlock),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.CardBlock),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.ItemSpreadToPartner),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.StatusOnCaida),
                ItemEffectMath.KindDisplaySpanish(ItemEffectKind.StatusCleanse)
            };
            int kindIndex = (int)ItemEffectMath.ClampKind((ItemEffectKind)kindProp.enumValueIndex);
            kindProp.enumValueIndex = EditorGUILayout.Popup(
                new GUIContent("Efecto", "Ninguno o bono de daño en caída."),
                kindIndex,
                kindLabels);

            ItemEffectKind kind = ItemEffectMath.ClampKind((ItemEffectKind)kindProp.enumValueIndex);
            DrawEstadoField();
            if (kind == ItemEffectKind.CaidaBonus)
            {
                turnsProp.intValue = ItemEffectMath.ClampDurationTurns(
                    EditorGUILayout.IntField(
                        new GUIContent(
                            "Duración (turnos X)",
                            "Cuántos turnos dura el bono. El turno de activación cuenta."),
                        turnsProp.intValue));
                dmgProp.intValue = ItemEffectMath.ClampExtraCaidaDamage(
                    EditorGUILayout.IntField(
                        new GUIContent(
                            "Daño extra caída (Y)",
                            "Se suma al daño normal de caída / supercaída del equipo."),
                        dmgProp.intValue));
                multProp.intValue = ItemEffectMath.ClampCaidaMultiplier(
                    EditorGUILayout.IntField(
                        new GUIContent(
                            "Multiplicador",
                            "0, 1 o vacío = inactivo. 2 duplica el daño de caída después de los bonos planos."),
                        multProp.intValue));
                EditorGUILayout.LabelField(
                    ItemEffectMath.CaidaBonusResumenSpanish(
                        turnsProp.intValue, dmgProp.intValue, multProp.intValue),
                    EditorStyles.miniLabel);
            }
            else if (kind == ItemEffectKind.CardSwap)
            {
                EditorGUILayout.LabelField(
                    ItemEffectMath.CardSwapResumenSpanish(),
                    EditorStyles.wordWrappedMiniLabel);
            }
            else if (kind == ItemEffectKind.HandRefresh)
            {
                EditorGUILayout.LabelField(
                    ItemEffectMath.HandRefreshResumenSpanish(),
                    EditorStyles.wordWrappedMiniLabel);
            }
            else if (kind == ItemEffectKind.HpRecover)
            {
                if (healProp != null)
                {
                    healProp.intValue = ItemEffectMath.ClampHealHp(
                        EditorGUILayout.IntField(
                            new GUIContent(
                                "HP a recuperar",
                                "HP que recupera el equipo que activa. No pasa del máximo."),
                            healProp.intValue));
                }

                EditorGUILayout.LabelField(
                    ItemEffectMath.HpRecoverResumenSpanish(
                        healProp != null ? healProp.intValue : ItemEffectMath.DefaultHealHp),
                    EditorStyles.wordWrappedMiniLabel);
            }
            else if (kind == ItemEffectKind.PartnerCaidaDouble)
            {
                EditorGUILayout.HelpBox(
                    "Amuleto pasivo. Si el jugador del equipo hace caída y el compañero hace caída en su turno siguiente, esa caída del compañero hace daño doble. Si el compañero no cae, el doble se pierde hasta otra caída del jugador. No se activa con click y no expira mientras esté equipado.",
                    MessageType.Info);
            }
            else if (kind == ItemEffectKind.EvenCaidaRankBase)
            {
                EditorGUILayout.HelpBox(
                    "Amuleto pasivo. Si el equipo hace caída o supercaída con 2, 4 o 6, el daño base pasa a ser ese valor. Después siguen el arrastre, los ítems y Tortilla. As, figuras, 3, 5 y 7 no lo activan. No se activa con click y dura mientras esté equipado.",
                    MessageType.Info);
            }
            else if (kind == ItemEffectKind.CaptureThreeHeal)
            {
                EditorGUILayout.HelpBox(
                    "Amuleto pasivo. Si el equipo recoge 3 cartas o más en una misma jugada, recupera 3 de vida. Cuentan la carta jugada, las de la mesa de esa captura y el arrastre. No pasa de 40. Si ya está en 40, no cura. Vale para igual, suma, caída y supercaída. Una captura de 2 no cura. No se activa con click y dura mientras esté equipado.",
                    MessageType.Info);
            }
            else if (kind == ItemEffectKind.FirstHandRankBias)
            {
                EditorGUILayout.HelpBox(
                    "Amuleto pasivo. Solo en la primera mano de cada ronda, y solo el primer asiento del equipo: un rango que esa mano todavía no tiene pesa 1.6 y un rango ya presente pesa 1. El mismo número con otro palo cuenta como repetido. No garantiza cinco rangos distintos. Compañero y Rival B no reciben el sesgo. Los repartos posteriores de la ronda siguen al azar. No se activa con click y dura mientras esté equipado.",
                    MessageType.Info);
            }
            else if (kind == ItemEffectKind.RankSevenKnockdownBonus)
            {
                EditorGUILayout.HelpBox(
                    "Amuleto pasivo. Si el equipo hace caída o supercaída sobre un 7, suma 7 de daño. El +7 entra después del daño base y antes del arrastre, los ítems y Tortilla, así que el doble también lo duplica. Una caída que no sea sobre 7 no recibe el extra. No se activa con click y dura mientras esté equipado.",
                    MessageType.Info);
            }
            else if (kind == ItemEffectKind.FirstIncomingKnockdownBlock)
            {
                EditorGUILayout.HelpBox(
                    "Amuleto pasivo. La primera caída o supercaída de cada ronda que dañaría al equipo portador no hace daño de caída. Las siguientes de esa ronda sí dañan. Si esa jugada también hace limpia, la limpia sí daña. Se reinicia al empezar cada ronda. No se activa con click y dura mientras esté equipado.",
                    MessageType.Info);
            }
            else if (kind == ItemEffectKind.PartnerRankEcho)
            {
                EditorGUILayout.HelpBox(
                    "Amuleto pasivo. En cada mano, también en la segunda de la ronda, primero se completa la mano del primer asiento y después se reparte al compañero. Por cada valor distinto de esa mano hay 30% de que el compañero reciba una carta de ese valor si todavía no la tiene. La carta sale solo de las que todavía no se han entregado a ningún asiento. El compañero sigue con 5 cartas. Tazo no se deshace. No se activa con click y dura mientras esté equipado.",
                    MessageType.Info);
            }
            else if (kind == ItemEffectKind.CartonStrike)
            {
                if (cartonCardsProp != null)
                {
                    cartonCardsProp.intValue = ItemEffectMath.ClampCartonCardsRequired(
                        EditorGUILayout.IntField(
                            new GUIContent(
                                "Cartas de cartón",
                                "Cartas que se exigen y se quitan del cartón del equipo que activa."),
                            cartonCardsProp.intValue));
                }

                if (cartonDamageProp != null)
                {
                    cartonDamageProp.intValue = ItemEffectMath.ClampCartonStrikeDamage(
                        EditorGUILayout.IntField(
                            new GUIContent(
                                "Daño al rival",
                                "HP que pierde el equipo rival al activar."),
                            cartonDamageProp.intValue));
                }

                EditorGUILayout.LabelField(
                    ItemEffectMath.CartonStrikeResumenSpanish(
                        cartonCardsProp != null
                            ? cartonCardsProp.intValue
                            : ItemEffectMath.DefaultCartonCardsRequired,
                        cartonDamageProp != null
                            ? cartonDamageProp.intValue
                            : ItemEffectMath.DefaultCartonStrikeDamage),
                    EditorStyles.wordWrappedMiniLabel);
            }
            else if (kind == ItemEffectKind.TableFaceDown)
            {
                SerializedProperty playerMinProp = serializedObject.FindProperty("PlayerMinTableCards");
                if (playerMinProp != null)
                    playerMinProp.intValue = Mathf.Max(1, EditorGUILayout.IntField(
                        new GUIContent("Jugador: mínimo en mesa", playerMinProp.tooltip), playerMinProp.intValue));
                SerializedProperty aiMinProp = serializedObject.FindProperty("AiMinTableCards");
                if (aiMinProp != null)
                    aiMinProp.intValue = Mathf.Max(0, EditorGUILayout.IntField(
                        new GUIContent("Rival: mínimo en mesa", aiMinProp.tooltip), aiMinProp.intValue));
                EditorGUILayout.LabelField(
                    ItemEffectMath.TableFaceDownResumenSpanish()
                    + " La animación se ajusta en TableCard.prefab (TwoFaceCardVisual). El aspecto apagado, en MatchCanvas (Item Inactive Tint / Opacity).",
                    EditorStyles.wordWrappedMiniLabel);
            }
            else if (kind == ItemEffectKind.ItemSpreadToPartner)
            {
                EditorGUILayout.HelpBox(
                    "Amuleto pasivo. Cualquier ítem del equipo que aplique un efecto a un rival individual, elegido o automático, alcanza también al compañero de ese rival con un solo uso. "
                    + "Revelar mano: se ven las dos manos durante el mismo tiempo; usado sobre el propio compañero no se extiende. "
                    + "Bloquear cartas: el segundo rival recibe su propio bloqueo al azar solo si cumple el mínimo de cartas y no está ya bloqueado. "
                    + "Los ítems que ya afectan a todo el equipo rival no se duplican. No se activa con click y dura mientras esté equipado.",
                    MessageType.Info);
            }
            else if (kind == ItemEffectKind.CardBlock)
            {
                SerializedProperty countProp = serializedObject.FindProperty("CardBlockCount");
                countProp.intValue = EditorGUILayout.IntSlider(
                    new GUIContent("Cartas bloqueadas", countProp.tooltip),
                    countProp.intValue, CardBlockMath.MinCount, CardBlockMath.MaxCount);
                EditorGUILayout.LabelField(
                    CardBlockMath.ResumenSpanish(countProp.intValue)
                    + " La X (objeto Blocked Mark) y el oscurecido (Blocked Darkening) se ajustan en el prefab HandCard.",
                    EditorStyles.wordWrappedMiniLabel);
            }
            else if (kind == ItemEffectKind.ItemBlock)
            {
                SerializedProperty usableProp = serializedObject.FindProperty("AiBlockOnlyUsableItems");
                EditorGUILayout.PropertyField(
                    usableProp, new GUIContent("Rival: solo si hay ítems usables", usableProp.tooltip));
                EditorGUILayout.LabelField(
                    ItemEffectMath.ItemBlockResumenSpanish()
                    + " La X se ajusta en MatchCanvas, dentro de Powerup 0/1 y Rival Powerup 0/1 (objeto Blocked Mark). "
                    + "El aspecto apagado, en MatchCanvas (Item Inactive Tint / Opacity).",
                    EditorStyles.wordWrappedMiniLabel);
            }
            else if (kind == ItemEffectKind.StatusOnCaida || kind == ItemEffectKind.StatusCleanse)
            {
                SerializedProperty estadoProp = serializedObject.FindProperty("Estado");
                SerializedProperty poisonDmgProp = serializedObject.FindProperty("PoisonDamagePerTurn");
                SerializedProperty poisonAmtProp = serializedObject.FindProperty("PoisonAmount");
                SerializedProperty poisonRoundsProp = serializedObject.FindProperty("PoisonDurationRounds");
                TeamStatusKind status = estadoProp != null
                    ? TeamStatusMath.Clamp((TeamStatusKind)estadoProp.intValue)
                    : TeamStatusKind.None;
                if (kind == ItemEffectKind.StatusOnCaida)
                {
                    EditorGUILayout.LabelField("Efecto activo del ítem", EditorStyles.boldLabel);
                    turnsProp.intValue = ItemEffectMath.ClampDurationTurns(
                        EditorGUILayout.IntField(
                            new GUIContent(
                                "Efecto activo (turnos)",
                                "Cuántos turnos de quien lo usa dura la ventana. 1 = desde que se usa hasta que vuelve su turno. Una caída en esa ventana aplica el Estado."),
                            turnsProp.intValue));
                }

                if (status == TeamStatusKind.Poison && poisonDmgProp != null && poisonAmtProp != null
                    && kind == ItemEffectKind.StatusOnCaida)
                {
                    EditorGUILayout.Space(4f);
                    EditorGUILayout.LabelField("Poison aplicado (independiente del ítem)", EditorStyles.boldLabel);
                    poisonDmgProp.intValue = TeamStatusMath.ClampPoisonDamagePerTurn(
                        EditorGUILayout.IntField(
                            new GUIContent(
                                "Daño por carta lanzada",
                                "Vida que pierde el equipo envenenado cada vez que uno de sus dos jugadores lanza una carta, por cada unidad."),
                            poisonDmgProp.intValue));
                    poisonAmtProp.intValue = TeamStatusMath.ClampPoisonAmount(
                        EditorGUILayout.IntField(
                            new GUIContent(
                                "Cantidad",
                                "Unidades que suma esta fuente. Se apilan con otras fuentes. Sin tope."),
                            poisonAmtProp.intValue));
                    poisonRoundsProp.intValue = TeamStatusMath.ClampPoisonDurationRounds(
                        EditorGUILayout.IntField(
                            new GUIContent("Duración Poison (rondas)", poisonRoundsProp.tooltip),
                            poisonRoundsProp.intValue));
                }

                if (kind == ItemEffectKind.StatusOnCaida)
                {
                    SerializedProperty onlyCaidaProp = serializedObject.FindProperty("AiStatusOnlyOnCaida");
                    EditorGUILayout.PropertyField(
                        onlyCaidaProp, new GUIContent("Rival: solo si puede hacer caída", onlyCaidaProp.tooltip));
                    EditorGUILayout.LabelField(
                        ItemEffectMath.StatusOnCaidaResumenSpanish(
                            turnsProp.intValue,
                            status,
                            poisonAmtProp != null ? poisonAmtProp.intValue : TeamStatusMath.DefaultPoisonAmount,
                            poisonDmgProp != null ? poisonDmgProp.intValue : TeamStatusMath.DefaultPoisonDamagePerTurn,
                            poisonRoundsProp.intValue),
                        EditorStyles.wordWrappedMiniLabel);
                }
                else
                {
                    SerializedProperty fallbackProp = serializedObject.FindProperty("CleanseFallbackHealHp");
                    fallbackProp.intValue = ItemEffectMath.ClampCleanseFallbackHealHp(
                        EditorGUILayout.IntField(
                            new GUIContent("Curación sin " + (status == TeamStatusKind.None ? "estado" : TeamStatusMath.DisplaySpanish(status)), fallbackProp.tooltip),
                            fallbackProp.intValue));
                    if (fallbackProp.intValue > 0)
                    {
                        SerializedProperty holdProp = serializedObject.FindProperty("AiHoldCleanse");
                        EditorGUILayout.PropertyField(
                            holdProp, new GUIContent("Rival: guardarlo para limpiar", holdProp.tooltip));
                    }
                    EditorGUILayout.LabelField(
                        ItemEffectMath.StatusCleanseResumenSpanish(status, fallbackProp.intValue),
                        EditorStyles.wordWrappedMiniLabel);
                }
            }
            else if (kind == ItemEffectKind.CardReveal)
            {
                turnsProp.intValue = ItemEffectMath.ClampDurationTurns(
                    EditorGUILayout.IntField(
                        new GUIContent(
                            "Duración",
                            "Cuántas unidades dura la revelación."),
                        turnsProp.intValue));
                unitProp.enumValueIndex = (int)ItemEffectMath.ClampDurationUnit(
                    (ItemEffectDurationUnit)EditorGUILayout.Popup(
                        new GUIContent("Duración unidad", "Turnos o manos."),
                        (int)ItemEffectMath.ClampDurationUnit((ItemEffectDurationUnit)unitProp.enumValueIndex),
                        new[] { "Turnos", "Manos" }));
                EditorGUILayout.LabelField(
                    ItemEffectMath.CardRevealResumenSpanish(
                        turnsProp.intValue,
                        (ItemEffectDurationUnit)unitProp.enumValueIndex),
                    EditorStyles.miniLabel);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawEstadoField()
        {
            SerializedProperty estadoProp = serializedObject.FindProperty("Estado");
            if (estadoProp == null) return;
            // Ampliar esta lista junto con TeamStatusKind.
            string[] labels =
            {
                TeamStatusMath.DisplaySpanish(TeamStatusKind.None),
                TeamStatusMath.DisplaySpanish(TeamStatusKind.Poison)
            };
            int current = (int)TeamStatusMath.Clamp((TeamStatusKind)estadoProp.intValue);
            int next = EditorGUILayout.Popup(
                new GUIContent("Estado", estadoProp.tooltip),
                current,
                labels);
            estadoProp.intValue = (int)TeamStatusMath.Clamp((TeamStatusKind)next);
        }

        private static readonly ItemTypeFlags[] TypeChoices =
        {
            ItemTypeFlags.None,
            ItemTypeFlags.Consumable,
            ItemTypeFlags.Cooldown,
            ItemTypeFlags.Special
        };

        private static readonly string[] TypeChoiceLabels =
        {
            "None",
            "Consumable",
            "Cooldown",
            "Special"
        };

        private void DrawTypeFlagsAndCooldown(SerializedProperty typeFlagsProp)
        {
            ItemTypeFlags current = ItemMath.ClampTypeFlags((ItemTypeFlags)typeFlagsProp.intValue);
            int choice = 0;
            for (int i = 0; i < TypeChoices.Length; i++)
            {
                if (TypeChoices[i] == current) choice = i;
            }

            int next = EditorGUILayout.Popup(
                new GUIContent(
                    "Tipo",
                    "Una sola opción: None, Consumable, Cooldown o Special. Mismo asset al equipar (jugador o rival)."),
                choice,
                TypeChoiceLabels);
            typeFlagsProp.intValue = (int)TypeChoices[Mathf.Clamp(next, 0, TypeChoices.Length - 1)];

            ItemTypeFlags chosen = TypeChoices[Mathf.Clamp(next, 0, TypeChoices.Length - 1)];
            if (!ItemMath.UsesCooldownSettings(chosen))
                return;

            SerializedProperty kindProp = serializedObject.FindProperty("CooldownKind");
            SerializedProperty countProp = serializedObject.FindProperty("CooldownCount");
            if (kindProp == null || countProp == null) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Cooldown", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Jugador y rivales (mismo asset al equipar).\n"
                + "• Cantidad pertenece a la Unidad.\n"
                + "• Por turno = vuelve a estar disponible Cantidad turnos tuyos después de usarlo (1 = en tu próximo turno; el compañero no cuenta).\n"
                + "• Por partida = Cantidad usos en toda la pelea.\n"
                + "• Por mano / ronda / run = tras usar, espera esa unidad × Cantidad.",
                MessageType.Info);

            ItemCooldownKind kind = ItemMath.ClampCooldownKind((ItemCooldownKind)kindProp.enumValueIndex);
            string[] kindLabels =
            {
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorMano),
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorTurno),
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorRonda),
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorPartida),
                ItemMath.CooldownKindDisplaySpanish(ItemCooldownKind.PorRun)
            };
            int kindIndex = (int)kind;
            int nextKind = EditorGUILayout.Popup(
                new GUIContent(
                    "Unidad",
                    "Por turno = espera turnos tuyos. Por partida = usos en la pelea. Mano/ronda/run = espera esa unidad."),
                kindIndex,
                kindLabels);
            kindProp.enumValueIndex = nextKind;
            kind = ItemMath.ClampCooldownKind((ItemCooldownKind)kindProp.enumValueIndex);

            string countTip = ItemCooldownMath.IsMatchUseBudget(kind)
                ? "Usos máximos en la pelea."
                : "Cuántas unidades esperar tras usar (p. ej. 2 turnos, 2 manos, 1 ronda).";
            countProp.intValue = ItemMath.ClampCooldownCount(
                EditorGUILayout.IntField(
                    new GUIContent("Cantidad", countTip),
                    countProp.intValue));

            EditorGUILayout.LabelField(
                ItemCooldownMath.CooldownResumenSpanish(kind, countProp.intValue),
                EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        private static bool DrawMaskControlsSerialized(SerializedProperty entryProp)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Máscara (cuadrada)", EditorStyles.boldLabel);
            SerializedProperty maskOffset = entryProp.FindPropertyRelative("MaskOffset");

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(maskOffset, new GUIContent("Mask Offset"));
            EditorGUILayout.LabelField(
                new GUIContent(
                    "Mask Size",
                    "El Powerup usa este tamaño estándar para todo ítem."),
                new GUIContent(ItemMath.DefaultSquareMaskSize.ToString("0.###")));
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUILayout.EndVertical();
            return changed;
        }

        private static bool artClipboardHasValue;
        private static Vector2 artClipboardOffset;
        private static float artClipboardZoom = 1f;
        private static float artClipboardRotation;
        private static bool artClipboardFlipH;
        private static bool artClipboardFlipV;

        private static bool DrawArtControlsSerialized(SerializedProperty entryProp)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Arte (dentro de la máscara)", EditorStyles.boldLabel);
            SerializedProperty offset = entryProp.FindPropertyRelative("Offset");
            SerializedProperty zoom = entryProp.FindPropertyRelative("Zoom");
            SerializedProperty rot = entryProp.FindPropertyRelative("RotationDegrees");
            SerializedProperty flipX = entryProp.FindPropertyRelative("FlipHorizontal");
            SerializedProperty flipY = entryProp.FindPropertyRelative("FlipVertical");

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(offset, new GUIContent("Art Offset"));
            EditorGUILayout.PropertyField(zoom, new GUIContent("Zoom"));
            EditorGUILayout.PropertyField(rot, new GUIContent("Rotation"));
            EditorGUILayout.PropertyField(flipX, new GUIContent("Flip H"));
            EditorGUILayout.PropertyField(flipY, new GUIContent("Flip V"));
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent("Copiar", "Guarda Art Offset, Zoom, Rotation, Flip H y Flip V."),
                    GUILayout.Height(22f)))
            {
                artClipboardOffset = offset.vector2Value;
                artClipboardZoom = zoom.floatValue;
                artClipboardRotation = rot.floatValue;
                artClipboardFlipH = flipX.boolValue;
                artClipboardFlipV = flipY.boolValue;
                artClipboardHasValue = true;
            }

            using (new EditorGUI.DisabledScope(!artClipboardHasValue))
            {
                if (GUILayout.Button(
                        new GUIContent("Pegar", "Aplica el arte copiado a este framing. No cambia la máscara."),
                        GUILayout.Height(22f)))
                {
                    ItemDefinition item = entryProp.serializedObject.targetObject as ItemDefinition;
                    if (item != null)
                        Undo.RecordObject(item, "Paste item art framing");
                    offset.vector2Value = artClipboardOffset;
                    zoom.floatValue = artClipboardZoom;
                    rot.floatValue = artClipboardRotation;
                    flipX.boolValue = artClipboardFlipH;
                    flipY.boolValue = artClipboardFlipV;
                    changed = true;
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return changed;
        }

        private static void DrawFramedPreview(
            Rect previewRect,
            ItemMaskFraming framing,
            Sprite art,
            ItemTier tier)
        {
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));
            float side = ItemMath.DefaultSquareMaskSize;
            float scale = Mathf.Min(previewRect.width, previewRect.height) / Mathf.Max(side, 1f) * 0.72f;
            float drawSide = side * scale;
            Rect maskRect = new Rect(
                previewRect.x + (previewRect.width - drawSide) * 0.5f + framing.MaskOffset.x * scale * 0.15f,
                previewRect.y + (previewRect.height - drawSide) * 0.5f - framing.MaskOffset.y * scale * 0.15f,
                drawSide,
                drawSide);

            // Fondo de rareza (Assets/Items/base) — sin relleno sólido.
            Sprite tierBase = ItemTierBaseResolve.Resolve(tier);
            if (tierBase != null && tierBase.texture != null)
            {
                Rect uv = new Rect(
                    tierBase.rect.x / tierBase.texture.width,
                    tierBase.rect.y / tierBase.texture.height,
                    tierBase.rect.width / tierBase.texture.width,
                    tierBase.rect.height / tierBase.texture.height);
                GUI.DrawTextureWithTexCoords(maskRect, tierBase.texture, uv, true);
            }

            if (art != null)
            {
                ArtFraming af = framing.ToFraming();
                float artW = Mathf.Max(1f, art.rect.width);
                float artH = Mathf.Max(1f, art.rect.height);
                float sizeW, sizeH, posX, posY, scaleX, scaleY, rot;
                CharacterArtMath.ComputeMaskedArtLayout(
                    side, side, artW, artH, af, coverMask: true,
                    out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rot);

                Rect artRect = new Rect(
                    maskRect.x + maskRect.width * 0.5f + posX * scale - sizeW * scale * 0.5f * Mathf.Abs(scaleX),
                    maskRect.y + maskRect.height * 0.5f - posY * scale - sizeH * scale * 0.5f * Mathf.Abs(scaleY),
                    sizeW * scale * Mathf.Abs(scaleX),
                    sizeH * scale * Mathf.Abs(scaleY));

                GUI.BeginClip(maskRect);
                Rect clipped = new Rect(
                    artRect.x - maskRect.x,
                    artRect.y - maskRect.y,
                    artRect.width,
                    artRect.height);
                if (art.texture != null)
                {
                    Rect uv = new Rect(
                        art.rect.x / art.texture.width,
                        art.rect.y / art.texture.height,
                        art.rect.width / art.texture.width,
                        art.rect.height / art.texture.height);
                    GUI.DrawTextureWithTexCoords(clipped, art.texture, uv, true);
                }
                GUI.EndClip();
            }
            else if (tierBase == null)
            {
                EditorGUI.LabelField(maskRect, "Sin arte", EditorStyles.centeredGreyMiniLabel);
            }

            Handles.BeginGUI();
            Handles.color = new Color(0.85f, 0.85f, 0.9f, 0.9f);
            Handles.DrawSolidRectangleWithOutline(
                maskRect, new Color(0, 0, 0, 0), new Color(0.9f, 0.9f, 1f, 0.7f));
            Handles.EndGUI();
        }

        private float rewardPreviewScale = 1f;

        /// <summary>
        /// La pantalla de reward no recorta el arte con la máscara cuadrada.
        /// El ícono se dibuja entero, con el rombo de la rareza, igual que Pantalla de reward.
        /// </summary>
        private void DrawRewardPreview(
            Rect previewRect,
            ItemMaskFraming framing,
            Sprite art,
            ItemTier tier)
        {
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));

            Vector2 iconRest = new Vector2(12f, 252f);
            float iconRestScale = 1.4066f;
            Vector2 iconSize = new Vector2(280f, 280f);
            Vector2 diamondPos = new Vector2(16f, 241f);
            Vector2 diamondSize = new Vector2(120f, 120f);
            float diamondScale = 4.099f;

            ItemVisScreen screen = Object.FindAnyObjectByType<ItemVisScreen>();
            RewardItemOption reward = screen != null ? screen.RewardPreview : null;
            if (reward != null && reward.Icon != null && reward.IconRestStored)
            {
                iconRest = reward.IconRestPosition;
                iconRestScale = Mathf.Abs(reward.IconRestScale.x);
                if (iconRestScale < 0.001f) iconRestScale = 1f;
                iconSize = reward.Icon.rectTransform.sizeDelta;
                if (reward.Diamond != null)
                {
                    RectTransform diamondRect = reward.Diamond.rectTransform;
                    diamondPos = diamondRect.anchoredPosition;
                    diamondSize = diamondRect.sizeDelta;
                    diamondScale = Mathf.Abs(diamondRect.localScale.x);
                    if (diamondScale < 0.001f) diamondScale = 1f;
                }
            }

            Sprite diamond = LoadRewardDiamond(tier);
            Rect diamondBox = SceneBox(diamondPos, diamondSize * diamondScale);
            Rect diamondDraw = diamond != null ? PreserveAspect(diamondBox, diamond) : diamondBox;

            float zoom = framing.Zoom < 0.1f ? 0.1f : framing.Zoom;
            Vector2 iconCenter = iconRest + framing.Offset;
            Rect iconBox = SceneBox(iconCenter, iconSize * iconRestScale * zoom);
            Rect iconDraw = art != null ? PreserveAspect(iconBox, art) : iconBox;

            Rect content = diamondDraw;
            if (art != null)
                content = Union(content, iconDraw);
            content = Expand(content, 24f);

            float scale = Mathf.Min(
                (previewRect.width - 12f) / Mathf.Max(1f, content.width),
                (previewRect.height - 12f) / Mathf.Max(1f, content.height));
            if (scale < 0.01f) scale = 0.01f;
            rewardPreviewScale = scale;

            Vector2 previewCenter = previewRect.center;
            Vector2 contentCenter = content.center;
            if (diamond != null)
                DrawSprite(MapSceneRect(diamondDraw, contentCenter, previewCenter, scale), diamond);

            if (art != null)
            {
                Rect mapped = MapSceneRect(iconDraw, contentCenter, previewCenter, scale);
                DrawSpriteTransformed(
                    mapped,
                    art,
                    framing.RotationDegrees,
                    framing.FlipHorizontal,
                    framing.FlipVertical);
            }
            else
            {
                EditorGUI.LabelField(previewRect, "Sin arte", EditorStyles.centeredGreyMiniLabel);
            }
        }

        private static Rect SceneBox(Vector2 center, Vector2 size)
        {
            return new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y);
        }

        private static Rect PreserveAspect(Rect box, Sprite sprite)
        {
            float aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            float boxAspect = box.width / Mathf.Max(1f, box.height);
            if (boxAspect > aspect)
            {
                float width = box.height * aspect;
                return new Rect(box.x + (box.width - width) * 0.5f, box.y, width, box.height);
            }

            float height = box.width / Mathf.Max(0.001f, aspect);
            return new Rect(box.x, box.y + (box.height - height) * 0.5f, box.width, height);
        }

        private static Rect Union(Rect a, Rect b)
        {
            float xMin = Mathf.Min(a.xMin, b.xMin);
            float yMin = Mathf.Min(a.yMin, b.yMin);
            float xMax = Mathf.Max(a.xMax, b.xMax);
            float yMax = Mathf.Max(a.yMax, b.yMax);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static Rect Expand(Rect rect, float pad)
        {
            return new Rect(rect.x - pad, rect.y - pad, rect.width + pad * 2f, rect.height + pad * 2f);
        }

        private static Rect MapSceneRect(Rect scene, Vector2 contentCenter, Vector2 previewCenter, float scale)
        {
            float x = previewCenter.x + (scene.x - contentCenter.x) * scale;
            float y = previewCenter.y - (scene.yMax - contentCenter.y) * scale;
            return new Rect(x, y, scene.width * scale, scene.height * scale);
        }

        private static Sprite LoadRewardDiamond(ItemTier tier)
        {
            string path;
            switch (ItemMath.ClampTier(tier))
            {
                case ItemTier.Azul:
                    path = "Assets/Art/UI/versus_screen/items/big_item_bg_azul.png";
                    break;
                case ItemTier.Morado:
                    path = "Assets/Art/UI/versus_screen/items/big_item_bg_morado.png";
                    break;
                case ItemTier.Dorado:
                    path = "Assets/Art/UI/versus_screen/items/big_item_bg_dorado.png";
                    break;
                default:
                    path = "Assets/Art/UI/versus_screen/items/big_item_bg_gris.png";
                    break;
            }

            Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (direct != null) return direct;
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            if (all == null) return null;
            for (int i = 0; i < all.Length; i++)
            {
                Sprite sprite = all[i] as Sprite;
                if (sprite != null) return sprite;
            }

            return null;
        }

        private static void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect uv = new Rect(
                sprite.rect.x / sprite.texture.width,
                sprite.rect.y / sprite.texture.height,
                sprite.rect.width / sprite.texture.width,
                sprite.rect.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(rect, sprite.texture, uv, true);
        }

        private static void DrawSpriteTransformed(
            Rect rect,
            Sprite sprite,
            float rotationDegrees,
            bool flipX,
            bool flipY)
        {
            Matrix4x4 previous = GUI.matrix;
            Vector2 pivot = rect.center;
            if (flipX || flipY)
            {
                GUIUtility.ScaleAroundPivot(
                    new Vector2(flipX ? -1f : 1f, flipY ? -1f : 1f),
                    pivot);
            }

            if (Mathf.Abs(rotationDegrees) > 0.01f)
                GUIUtility.RotateAroundPivot(-rotationDegrees, pivot);
            DrawSprite(rect, sprite);
            GUI.matrix = previous;
        }

        private bool DrawAddDefaultFramingButtons(ItemDefinition item)
        {
            bool hasSquare = ItemArtResolve.HasExactSituationFraming(item, ItemArtSituation.Icon);
            bool hasReward = ItemArtResolve.HasExactSituationFraming(item, ItemArtSituation.Reward);
            if (hasSquare && hasReward)
            {
                EditorGUILayout.LabelField(
                    "MaskFramings: máscara cuadrada y pantalla de reward.",
                    EditorStyles.miniLabel);
                return false;
            }

            bool changed = false;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Añadir Mask Framings", EditorStyles.boldLabel);
            if (GUILayout.Button(
                    new GUIContent(
                        "Crear máscara por defecto",
                        "Máscara cuadrada compartida y framing de la pantalla de reward. No reemplaza un framing ya creado."),
                    GUILayout.Height(26f)))
            {
                MaskDefinition mask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(ItemIconMaskPath);
                if (mask == null)
                {
                    EditorUtility.DisplayDialog(
                        "Malandro",
                        "No se encontró la máscara:\n" + ItemIconMaskPath
                        + "\nCorré Malandro → Ensure Item Slots Editable.",
                        "OK");
                }
                else
                {
                    Undo.RecordObject(item, "Create default Item MaskFraming");
                    ItemMaskFraming createdSquare = null;
                    ItemMaskFraming createdReward = null;
                    bool addedSquare = !hasSquare && ItemArtResolve.TryAddDefaultSituationFraming(
                        item, ItemArtSituation.Icon, mask, out createdSquare);
                    bool addedReward = !hasReward && ItemArtResolve.TryAddDefaultSituationFraming(
                        item, ItemArtSituation.Reward, mask, out createdReward);
                    if (addedReward && createdReward != null)
                    {
                        createdReward.Offset = Vector2.zero;
                        createdReward.Zoom = 1f;
                    }

                    if (addedSquare || addedReward)
                    {
                        EditorUtility.SetDirty(item);
                        serializedObject.Update();
                        framingIndex = 0;
                        PushFramingToScene(item);
                        Repaint();
                        changed = true;
                    }
                }
            }
            EditorGUILayout.EndVertical();
            return changed;
        }

        private bool DrawArtTransformButtonsSerialized(SerializedProperty entryProp, ItemMaskFraming framing)
        {
            bool changed = false;
            SerializedProperty offset = entryProp.FindPropertyRelative("Offset");
            SerializedProperty zoom = entryProp.FindPropertyRelative("Zoom");
            SerializedProperty rot = entryProp.FindPropertyRelative("RotationDegrees");
            SerializedProperty flipX = entryProp.FindPropertyRelative("FlipHorizontal");
            SerializedProperty flipY = entryProp.FindPropertyRelative("FlipVertical");

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar 90° ↺", GUILayout.Height(22f)))
            {
                ArtFraming next = CharacterArtMath.WithRotationDelta(framing.ToFraming(), 90f);
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                changed = true;
            }
            if (GUILayout.Button("Rotar 90° ↻", GUILayout.Height(22f)))
            {
                ArtFraming next = CharacterArtMath.WithRotationDelta(framing.ToFraming(), -90f);
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                changed = true;
            }
            if (GUILayout.Button("Flip H", GUILayout.Height(22f)))
            {
                ArtFraming next = CharacterArtMath.WithFlipX(framing.ToFraming());
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                changed = true;
            }
            if (GUILayout.Button("Flip V", GUILayout.Height(22f)))
            {
                ArtFraming next = CharacterArtMath.WithFlipY(framing.ToFraming());
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();
            return changed;
        }

        private bool HandleArtPreviewInputSerialized(
            Rect previewRect,
            SerializedProperty entryProp,
            ItemMaskFraming framing)
        {
            bool changed = false;
            Event e = Event.current;
            if (!previewRect.Contains(e.mousePosition) && e.type != EventType.MouseDrag && e.type != EventType.MouseUp)
                return false;

            SerializedProperty offset = entryProp.FindPropertyRelative("Offset");
            SerializedProperty zoom = entryProp.FindPropertyRelative("Zoom");
            SerializedProperty rot = entryProp.FindPropertyRelative("RotationDegrees");
            SerializedProperty flipX = entryProp.FindPropertyRelative("FlipHorizontal");
            SerializedProperty flipY = entryProp.FindPropertyRelative("FlipVertical");

            if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                ArtFraming next = CharacterArtMath.WithZoom(framing.ToFraming(), -e.delta.y * 0.05f);
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                e.Use();
                Repaint();
                changed = true;
            }

            if (e.type == EventType.MouseDown && e.button == 0 && previewRect.Contains(e.mousePosition))
            {
                draggingArt = true;
                lastMouse = e.mousePosition;
                e.Use();
            }

            if (e.type == EventType.MouseDrag && draggingArt)
            {
                Vector2 delta = e.mousePosition - lastMouse;
                lastMouse = e.mousePosition;
                float panScale = framing.Situation == ItemArtSituation.Reward
                    ? Mathf.Max(0.01f, rewardPreviewScale)
                    : 1f;
                ArtFraming next = CharacterArtMath.WithPan(
                    framing.ToFraming(), delta.x / panScale, -delta.y / panScale);
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                e.Use();
                Repaint();
                changed = true;
            }

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                draggingArt = false;
                e.Use();
            }

            return changed;
        }

        private static void WriteArtFraming(
            SerializedProperty offset,
            SerializedProperty zoom,
            SerializedProperty rot,
            SerializedProperty flipX,
            SerializedProperty flipY,
            ArtFraming framing)
        {
            offset.vector2Value = new Vector2(framing.OffsetX, framing.OffsetY);
            zoom.floatValue = framing.Zoom;
            rot.floatValue = framing.RotationDegrees;
            flipX.boolValue = framing.FlipX;
            flipY.boolValue = framing.FlipY;
        }

        private static void PushFramingToScene(ItemDefinition item)
        {
            if (item == null) return;
            ItemArtEditorPreview.SetLivePreview(item);
            ItemSlotView.EditorRefreshAllSlotsFromTeam();
            ItemSlotView.EditorApplyItemToAllSlots(item, onlyMatching: true);
            AmuletSlotView.EditorRefreshAll();
            AmuletSlotView.EditorApplyItemToMatchingSlots(item);
            ItemVisScreen.EditorRefreshAll();
            EditorApplication.delayCall += () =>
            {
                if (item == null) return;
                ItemSlotView.EditorRefreshAllSlotsFromTeam();
                ItemSlotView.EditorApplyItemToAllSlots(item, onlyMatching: true);
                AmuletSlotView.EditorRefreshAll();
                AmuletSlotView.EditorApplyItemToMatchingSlots(item);
                ItemVisScreen.EditorRefreshAll();
            };
        }

        private static void PushTierBaseToScene(ItemDefinition item, ItemTier tier)
        {
            if (item == null) return;
            ItemArtEditorPreview.SetLivePreview(item);
            // Hard path: MatchCanvas/Powerup 0|1/Item Mask/Tier Base (not only FindObjects).
            int n = ItemTierBaseSceneApply.ApplyTier(tier);
            ItemSlotView.EditorApplyTierBaseToAllSlots(item, tier);
            AmuletSlotView.EditorRefreshAll();
            AmuletSlotView.EditorApplyItemToMatchingSlots(item);
            ItemVisScreen.EditorRefreshAll();
            EditorApplication.delayCall += () =>
            {
                if (item == null) return;
                ItemTierBaseSceneApply.ApplyTier(tier);
                ItemSlotView.EditorApplyTierBaseToAllSlots(item, tier);
                AmuletSlotView.EditorRefreshAll();
                AmuletSlotView.EditorApplyItemToMatchingSlots(item);
                ItemVisScreen.EditorRefreshAll();
            };
            if (n == 0)
            {
                Debug.LogWarning(
                    "[Malandro] PushTierBaseToScene: path apply got 0 images. "
                    + "Try «Abrir MatchCanvas» or open MalandroMatch, then Tier / Aplicar again.");
            }
        }
    }
}
