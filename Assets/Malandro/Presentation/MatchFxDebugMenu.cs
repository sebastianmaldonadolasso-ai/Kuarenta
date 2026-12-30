using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Menú debug de FX (F5). Solo Editor / Development builds.
    /// Prefab editable: botones hijos bajo Panel (jugador / compañero / rivales).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchFxDebugMenu : MonoBehaviour
    {
        [Header("Editable")]
        [Tooltip("Panel con los botones. F5 lo muestra/oculta.")]
        public GameObject Panel;

        [Tooltip("Us SeatA → jugador.")]
        public Button SuperCaidaPlayerButton;
        [Tooltip("Us SeatB → compañero.")]
        public Button SuperCaidaPartnerButton;
        [Tooltip("Them SeatA → Rival 1.")]
        public Button SuperCaidaRival1Button;
        [Tooltip("Them SeatB → Rival 2.")]
        public Button SuperCaidaRival2Button;

        [Tooltip("Mensaje si el asiento no tiene ficha/arte (no rompe).")]
        public Text StatusLabel;

        [Tooltip("Legacy: un solo botón (se cablea a compañero si los cuatro nuevos están vacíos).")]
        public Button SuperCaidaButton;

        [Tooltip("Fallback legacy si no hay equipo (p. ej. Tio). Preferí botones por asiento.")]
        public CharacterDefinition PreviewCharacter;

        [Tooltip("Library de presentación (sprites VFX / SFX).")]
        public MatchPresentationLibrary Library;

        [Header("Opcional")]
        public MatchFxOverlay Overlay;
        public MatchLayoutSettings Layout;
        [Tooltip("Para leer PreviewCharacter de cada PortraitMask (fallback asiento vacío).")]
        public MatchUiRefs UiRefs;
        [Tooltip("DEBUG: toggle Inspector/F5 para AI Always Hold (Partner/Rivales, 1×/ronda).")]
        public Toggle AiAlwaysHoldToggle;
        [Tooltip("Alternativa al Toggle: botón que invierte AI Always Hold.")]
        public Button AiAlwaysHoldButton;
        [Tooltip("DEBUG Play: randomiza los dos ítems del jugador solo en esta partida.")]
        public Button RandomizeItemsButton;

        [Tooltip("DEBUG Play: termina la partida como victoria y abre resultados.")]
        public Button WinMatchButton;

        [Tooltip("DEBUG Play: termina la partida como derrota y abre resultados.")]
        public Button LoseMatchButton;

        [Tooltip("DEBUG Play: deja al jugador con 10 de vida.")]
        public Button LowHealthButton;

        private bool wired;
        private readonly System.Random itemRandom = new System.Random();

        private void Awake()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
                return;
            }
#endif
            if (Panel != null)
                Panel.SetActive(false);
            EnsureOnTop();
            WireButtons();
            ClearStatus();
        }

        private void Update()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || Panel == null) return;
            if (keyboard.f5Key.wasPressedThisFrame)
            {
                bool next = !Panel.activeSelf;
                Panel.SetActive(next);
                if (next)
                {
                    EnsureOnTop();
                    RefreshAiAlwaysHoldUi();
                }
            }
        }

        /// <summary>
        /// Canvas propio sobre el HUD y los efectos, con su raycaster para recibir los clics.
        /// Solo el cursor del juego queda encima.
        /// </summary>
        public void EnsureOnTop()
        {
            Canvas canvas = GetComponent<Canvas>();
            int authored = MatchFxDebugMath.DefaultSortingOrder;
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            else if (canvas.overrideSorting) authored = canvas.sortingOrder;
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            Canvas root = canvas.rootCanvas;
            MatchUiRefs refs = UiRefs != null ? UiRefs : GetComponentInParent<MatchUiRefs>();
            Canvas cursor = refs != null && refs.CursorRect != null ? refs.CursorRect.GetComponent<Canvas>() : null;

            int highest = root != null ? root.sortingOrder : 0;
            if (root != null)
            {
                foreach (Canvas other in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (other == cursor || other.transform.IsChildOf(transform)) continue;
                    if (other.overrideSorting && other.sortingOrder > highest) highest = other.sortingOrder;
                }
            }

            int order = MatchFxDebugMath.ResolveSortingOrder(authored, highest);
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
            if (cursor != null)
            {
                cursor.overrideSorting = true;
                cursor.sortingOrder = MatchFxDebugMath.ResolveCursorSortingOrder(cursor.sortingOrder, order);
            }
        }

        /// <summary>True si el menú abierto tapa ese punto de la pantalla.</summary>
        public bool CoversScreenPoint(Vector2 screen)
        {
            if (Panel == null || !Panel.activeInHierarchy) return false;
            RectTransform rect = Panel.transform as RectTransform;
            return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null);
        }

        private void WireButtons()
        {
            if (wired) return;
            wired = true;
            Wire(SuperCaidaPlayerButton, MatchFxDebugSeatRole.Player);
            Wire(SuperCaidaPartnerButton, MatchFxDebugSeatRole.Partner);
            Wire(SuperCaidaRival1Button, MatchFxDebugSeatRole.Rival1);
            Wire(SuperCaidaRival2Button, MatchFxDebugSeatRole.Rival2);
            WireAiAlwaysHoldControls();
            WireRandomizeItemsButton();
            WireMatchResultButtons();
            WireLowHealthButton();

            // Compat: botón viejo → compañero (Us SeatB), o preview legacy si no hay botones nuevos.
            if (SuperCaidaPartnerButton == null && SuperCaidaButton != null)
            {
                SuperCaidaButton.onClick.RemoveAllListeners();
                SuperCaidaButton.onClick.AddListener(() => PlaySuperCaidaForRole(MatchFxDebugSeatRole.Partner));
            }
            else if (SuperCaidaButton != null
                && SuperCaidaPlayerButton == null
                && SuperCaidaPartnerButton == null
                && SuperCaidaRival1Button == null
                && SuperCaidaRival2Button == null)
            {
                SuperCaidaButton.onClick.RemoveAllListeners();
                SuperCaidaButton.onClick.AddListener(PlaySuperCaidaBannerLegacy);
            }
        }

        private void Wire(Button button, MatchFxDebugSeatRole role)
        {
            if (button == null) return;
            MatchFxDebugSeatRole captured = role;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => PlaySuperCaidaForRole(captured));
        }

        private void WireRandomizeItemsButton()
        {
            if (RandomizeItemsButton == null && Panel != null)
            {
                Transform found = Panel.transform.Find("Randomizar Items Button");
                if (found != null)
                    RandomizeItemsButton = found.GetComponent<Button>();
            }

            if (RandomizeItemsButton == null) return;
            RandomizeItemsButton.onClick.RemoveAllListeners();
            RandomizeItemsButton.onClick.AddListener(RandomizeLocalMatchItems);
        }

        private void WireMatchResultButtons()
        {
            if (WinMatchButton == null && Panel != null)
            {
                Transform found = Panel.transform.Find("Ganar Partida Button");
                if (found != null)
                    WinMatchButton = found.GetComponent<Button>();
            }

            if (LoseMatchButton == null && Panel != null)
            {
                Transform found = Panel.transform.Find("Perder Partida Button");
                if (found != null)
                    LoseMatchButton = found.GetComponent<Button>();
            }

            if (WinMatchButton != null)
            {
                WinMatchButton.onClick.RemoveAllListeners();
                WinMatchButton.onClick.AddListener(WinMatch);
            }

            if (LoseMatchButton != null)
            {
                LoseMatchButton.onClick.RemoveAllListeners();
                LoseMatchButton.onClick.AddListener(LoseMatch);
            }
        }

        private void WireLowHealthButton()
        {
            if (LowHealthButton == null && Panel != null)
            {
                Transform found = Panel.transform.Find("Vida 10 Button");
                if (found != null)
                    LowHealthButton = found.GetComponent<Button>();
            }

            if (LowHealthButton == null) return;
            LowHealthButton.onClick.RemoveAllListeners();
            LowHealthButton.onClick.AddListener(SetLowHealth);
        }

        public void SetLowHealth()
        {
            if (!Application.isPlaying)
            {
                SetStatus("Vida 10: solo en Play.");
                return;
            }

            MalandroMatchView view = FindMatchView();
            if (view == null || !view.DebugSetLowHealth())
            {
                SetStatus("Vida 10: no hay partida en curso.");
                return;
            }

            SetStatus("Vida del jugador: " + CombatMusicMath.DebugHealth);
        }

        public void WinMatch()
        {
            FinishMatch(MatchResult.Victory);
        }

        public void LoseMatch()
        {
            FinishMatch(MatchResult.Defeat);
        }

        private void FinishMatch(MatchResult result)
        {
            if (!Application.isPlaying)
            {
                SetStatus("Resultado: solo en Play.");
                return;
            }

            MalandroMatchView view = FindMatchView();
            if (view == null)
            {
                SetStatus("Resultado: no hay partida.");
                return;
            }

            view.DebugFinishMatch(result);
        }

        /// <summary>DEBUG Play: dos ítems al azar. No escribe el equipo.</summary>
        public void RandomizeLocalMatchItems()
        {
            if (!Application.isPlaying)
            {
                SetStatus("Randomizar ítems: solo en Play.");
                return;
            }

            System.Collections.Generic.List<ItemDefinition> pool = LoadDebugItemPool();
            if (pool.Count < 1)
            {
                SetStatus("Randomizar ítems: no hay fichas en Assets/Items.");
                return;
            }

            ItemDefinition first = pool[itemRandom.Next(pool.Count)];
            ItemDefinition second = pool[itemRandom.Next(pool.Count)];
            if (pool.Count > 1)
            {
                int guard = 0;
                while (second == first && guard < 8)
                {
                    second = pool[itemRandom.Next(pool.Count)];
                    guard++;
                }
            }

            MalandroMatchView view = FindMatchView();
            if (view == null)
            {
                SetStatus("Randomizar ítems: no hay partida.");
                return;
            }

            string message;
            if (!view.DebugRandomizeLocalMatchItems(first, second, out message))
            {
                SetStatus(message);
                return;
            }

            SetStatus(message);
        }

        private static System.Collections.Generic.List<ItemDefinition> LoadDebugItemPool()
        {
            var pool = new System.Collections.Generic.List<ItemDefinition>();
#if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets(
                "t:ItemDefinition",
                new[] { "Assets/Items" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemDefinition item = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item != null && !pool.Contains(item))
                    pool.Add(item);
            }
#endif
            if (pool.Count == 0)
            {
                ItemDefinition[] loaded = Resources.FindObjectsOfTypeAll<ItemDefinition>();
                for (int i = 0; i < loaded.Length; i++)
                {
                    if (loaded[i] != null && !pool.Contains(loaded[i]))
                        pool.Add(loaded[i]);
                }
            }

            return pool;
        }

        private void WireAiAlwaysHoldControls()
        {
            bool on = ReadAiAlwaysHold();
            if (AiAlwaysHoldToggle != null)
            {
                AiAlwaysHoldToggle.SetIsOnWithoutNotify(on);
                AiAlwaysHoldToggle.onValueChanged.RemoveAllListeners();
                AiAlwaysHoldToggle.onValueChanged.AddListener(SetAiAlwaysHold);
            }

            if (AiAlwaysHoldButton != null)
            {
                AiAlwaysHoldButton.onClick.RemoveAllListeners();
                AiAlwaysHoldButton.onClick.AddListener(() => SetAiAlwaysHold(!ReadAiAlwaysHold()));
            }
        }

        private void RefreshAiAlwaysHoldUi()
        {
            bool on = ReadAiAlwaysHold();
            if (AiAlwaysHoldToggle != null)
                AiAlwaysHoldToggle.SetIsOnWithoutNotify(on);
            SetStatus(on
                ? "AI Always Hold ON (Partner/Rivales, 1×/ronda). Apagar: Toggle o MatchLayoutSettings."
                : "AI Always Hold OFF");
        }

        private bool ReadAiAlwaysHold()
        {
            MalandroMatchView view = FindMatchView();
            if (view != null)
                return view.AiAlwaysHoldEnabled;
            MatchLayoutSettings layout = ResolveLayout();
            return layout != null && layout.AiAlwaysHold;
        }

        private void SetAiAlwaysHold(bool enabled)
        {
            MatchLayoutSettings layout = ResolveLayout();
            if (layout != null)
                layout.AiAlwaysHold = enabled;
            MalandroMatchView view = FindMatchView();
            if (view != null)
                view.SetAiAlwaysHold(enabled);
            if (AiAlwaysHoldToggle != null)
                AiAlwaysHoldToggle.SetIsOnWithoutNotify(enabled);
            SetStatus(enabled
                ? "AI Always Hold ON (Partner/Rivales, 1×/ronda)."
                : "AI Always Hold OFF");
        }

        private static MalandroMatchView FindMatchView()
        {
            return Object.FindAnyObjectByType<MalandroMatchView>();
        }

        /// <summary>
        /// Legacy F5: PlayerTeam SeatA cast, then Prefab PreviewCharacter.
        /// Never TestSeatCharacter (steals banner when TestSeat=Player).
        /// </summary>
        public void PlaySuperCaidaBannerLegacy()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            CharacterDefinition character = ResolveCastCharacter(SeatId.Player);
            if (character == null)
                character = PreviewCharacter;

            if (character == null)
            {
                SetStatus("Super caída: sin cast PlayerTeam ni PreviewCharacter.");
                return;
            }

            if (!TryPlayBanner(character, null))
                return;
            ClearStatus();
        }

        public void PlaySuperCaidaForRole(MatchFxDebugSeatRole role)
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            CharacterDefinition character;
            Sprite legacyPortrait;
            MatchFxDebugBannerSource source = ResolveVisibleBanner(role, out character, out legacyPortrait);
            if (source == MatchFxDebugBannerSource.None)
            {
                SetStatus(MatchFxDebugMath.StatusMessage(role, false, false));
                return;
            }

            bool characterHasArt = character != null && MatchFxDebugMath.HasBannerArt(
                true,
                character.SuperCaidaOverride != null,
                character.MasterArt != null,
                character.KnockdownBanner != null,
                character.Portrait != null);
            bool hasLibraryVisual = legacyPortrait != null;
            if (!MatchFxDebugMath.HasPlayableBanner(source, characterHasArt, hasLibraryVisual))
            {
                SetStatus(MatchFxDebugMath.StatusMessage(role, true, false));
                return;
            }

            if (!TryPlayBanner(character, legacyPortrait))
                return;
            ClearStatus();
        }

        private bool TryPlayBanner(CharacterDefinition character, Sprite legacyPortrait)
        {
            MatchFxOverlay fx = Overlay != null ? Overlay : FindAnyObjectByType<MatchFxOverlay>();
            MatchPresentationLibrary lib = ResolveLibrary();
            if (fx == null || lib == null)
            {
                SetStatus("Super caída: falta MatchFxOverlay o MatchPresentationLibrary.");
                Debug.LogWarning("MatchFxDebugMenu: falta MatchFxOverlay o MatchPresentationLibrary.");
                return false;
            }

            // fromHold=true → MatchFxKind.SuperCaida; ShowBanner aplica hold=false + framing SuperCaida.
            fx.PlayKnockdown(
                lib,
                fromHold: true,
                character: character,
                legacyPortrait: legacyPortrait,
                impactCanvasPos: Vector2.zero,
                vfxOffset: Vector2.zero,
                impactSfxNorm: MatchFxMath.DefaultCaidaImpactSfxNorm,
                onImpact: null,
                onDone: null);
            return true;
        }

        /// <summary>
        /// Misma política que RefreshSeats / SeatPortraitResolveMath: cast → PreviewCharacter → library.
        /// </summary>
        private MatchFxDebugBannerSource ResolveVisibleBanner(
            MatchFxDebugSeatRole role,
            out CharacterDefinition character,
            out Sprite legacyPortrait)
        {
            character = null;
            legacyPortrait = null;

            SeatId seat = MatchFxDebugMath.SeatForRole(role);
            CharacterDefinition cast = ResolveCastCharacter(seat);
            CharacterDefinition seatPreview = ResolveSeatPreviewCharacter(seat);
            MatchPresentationLibrary lib = ResolveLibrary();
            CharacterArtSet artSet = lib != null ? lib.GetCharacter(seat) : null;
            Sprite librarySprite = null;
            if (lib != null)
            {
                // Panel/PanelHold legacy retirados: solo KnockdownBanner de library.
                librarySprite = lib.ResolveKnockdownBanner(
                    cast != null ? cast.ResolvedId : null, seat);
            }

            bool hasLibraryVisual = MatchFxDebugMath.LibraryHasVisual(
                false,
                false,
                artSet != null && artSet.KnockdownBanner != null,
                librarySprite != null);

            bool castUsesMaster = CharacterArtResolve.UsesMasterArtPipeline(cast);
            bool castHasArt = cast != null && SeatPortraitResolveMath.HasAnyCharacterArt(
                cast.MasterArt != null,
                cast.HoldArt != null,
                cast.Portrait != null,
                cast.PortraitHold != null);

            MatchFxDebugBannerSource source = MatchFxDebugMath.ChooseBannerSource(
                cast != null,
                castUsesMaster,
                castHasArt,
                seatPreview != null,
                hasLibraryVisual);

            switch (source)
            {
                case MatchFxDebugBannerSource.CastCharacter:
                    character = cast;
                    break;
                case MatchFxDebugBannerSource.SeatPreviewCharacter:
                    character = seatPreview;
                    break;
                case MatchFxDebugBannerSource.LibraryLegacySprite:
                    legacyPortrait = librarySprite;
                    break;
            }

            return source;
        }

        private CharacterDefinition ResolveCastCharacter(SeatId seat)
        {
            MatchLayoutSettings layout = ResolveLayout();
            if (layout == null) return null;
            // Same as Play knockdown banner: team cast only. TestSeatCharacter must not
            // steal Super Caída art (e.g. TestSeat=Player + Dante while PlayerTeam=PCerdos/Selena).
            return MatchCastResolver.CharacterFromTeamCast(
                layout.PlayerTeam,
                layout.RivalTeam,
                seat);
        }

        private CharacterDefinition ResolveSeatPreviewCharacter(SeatId seat)
        {
            MatchUiRefs refs = UiRefs != null ? UiRefs : FindAnyObjectByType<MatchUiRefs>();
            if (refs == null) return null;
            CharacterPortraitMaskView mask = null;
            switch (seat)
            {
                case SeatId.Partner: mask = refs.PartnerPortraitMask; break;
                case SeatId.RivalA: mask = refs.RivalAPortraitMask; break;
                case SeatId.RivalB: mask = refs.RivalBPortraitMask; break;
            }

            return mask != null ? mask.PreviewCharacter : null;
        }

        private MatchPresentationLibrary ResolveLibrary()
        {
            if (Library != null) return Library;
            return Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
        }

        private MatchLayoutSettings ResolveLayout()
        {
            if (Layout != null) return Layout;
            return Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
        }

        private void SetStatus(string message)
        {
            if (StatusLabel == null)
            {
                if (!string.IsNullOrEmpty(message))
                    Debug.LogWarning("MatchFxDebugMenu: " + message);
                return;
            }

            StatusLabel.text = message ?? string.Empty;
            StatusLabel.enabled = !string.IsNullOrEmpty(message);
        }

        private void ClearStatus()
        {
            SetStatus(string.Empty);
        }
    }
}
