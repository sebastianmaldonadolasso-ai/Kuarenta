using System.Collections;
using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Pantalla de reward. Las ofertas salen al azar del pool general.
    /// Posición, tamaño, rotación y textos fijos viven en la escena.
    /// El código cambia fase, sprites, valores de la partida y el color de Continuar final.
    /// Al mostrar el personaje, aplica Reward framing de la ficha a Rival/Art y no lo pisa después.
    /// No pisa el resto del layout ni los textos con LocalizedUiText.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class RewardScreen : MonoBehaviour
    {
        public Image Portrait;
        public Text SpeechText;
        public GameObject PhaseContinueButton;
        public GameObject DarkOverlay;
        public GameObject PopupRoot;
        public Image PopupFrame;
        public RewardItemOption[] Options;
        public ItemDefinition[] Pool;
        [Tooltip("Tiers de la recompensa por combate y nota. Vacío = el RewardTierTable de este objeto.")]
        public RewardTierTable TierTable;
        public RectTransform Bar;
        public GameObject VictoryLabel;
        public GameObject DefeatLabel;
        public Text StatsText;
        public Text GradeText;
        public Image ChosenIcon;
        [Tooltip("Posición del ícono elegido antes del framing Reward.")]
        public Vector2 ChosenIconRestPosition;
        public Vector3 ChosenIconRestScale = Vector3.one;
        public bool ChosenIconRestStored;
        public Image ChosenDiamond;
        public Text ChosenNameText;
        public Text SucresValueText;
        public Image SucresIcon;
        [Tooltip("Grupo centrado que se muestra cuando el premio elegido son sucres. Su posición se edita en la escena.")]
        public GameObject SucresTotalRoot;
        [Tooltip("Número del total: sucres de la nota más los del premio elegido.")]
        public Text SucresTotalValueText;
        [Tooltip("Objetos del layout de dos íconos. Se ocultan cuando se muestra el total centrado.")]
        public GameObject[] TwoIconLayout;
        [Tooltip("Solo en edición: muestra el total centrado para poder acomodarlo.")]
        public bool PreviewSucresTotal;
        public GameObject FinalContinueButton;
        public Image FinalContinueImage;
        public Color WinContinueColor = new Color(0.35f, 0.85f, 0.95f, 1f);
        public Color LoseContinueColor = new Color(0.85f, 0.18f, 0.16f, 1f);
        public Image Fade;
        public float FadeSeconds = 0.6f;
        public float BarSlideSeconds = 0.45f;
        public CharacterDefinition PreviewCharacter;
        public TeamDefinition PreviewPlayer;
        public TeamDefinition PreviewRival;

        [Tooltip("Mapa de la run, si se ganó.")]
        public string MapScene = "Mapa";

        [Tooltip("Selección de equipo, si se perdió.")]
        public string TeamScene = "SeleccionEquipo";

        [Tooltip("Recorte de Scene del retrato Reward. En Play el Mask de Rival recorta.")]
        public Material PortraitClipMaterial;

        private Vector2 barRest;
        private bool barRestStored;
        private bool wired;
        private bool choosing;
        private bool choiceTaken;
        private ItemDefinition[] offer;
        private CharacterDefinition framedCharacter;
        private Vector2 framedOffset;
        private float framedZoom;
        private float framedRotation;
        private bool framedFlipX;
        private bool framedFlipY;
        private bool framingApplied;
        private Material rewardClipInstance;
        private bool rewardClipHooked;

        private void OnEnable()
        {
            StoreBarRest();
            Wire();
            HookRewardClip();
            if (!Application.isPlaying)
            {
                ShowEditPreview();
                return;
            }

            StartCoroutine(PlayFlow());
        }

        private void OnDisable()
        {
            UnhookRewardClip();
            ReleaseRewardClip();
        }

        public void ContinueFromSpeech()
        {
            if (!Application.isPlaying || choosing) return;
            choosing = true;
            SetActive(PhaseContinueButton, false);
            if (MatchRewardState.Result != MatchResult.Victory)
            {
                SetActive(DarkOverlay, false);
                SetActive(PopupRoot, false);
                ShowFinalPhase();
                StartCoroutine(SlideBar());
                return;
            }

            SetActive(DarkOverlay, true);
            ShowPopup();
        }

        public void Choose(RewardItemOption option)
        {
            if (!Application.isPlaying) return;
            if (TryTakeChoice(option))
                StartCoroutine(ClosePopupThenBar());
        }

        /// <summary>
        /// Entrega una sola recompensa. El popup sigue visible un momento después del clic,
        /// así que cualquier otro clic se ignora. Si no se pudo entregar, la elección sigue abierta.
        /// </summary>
        private bool TryTakeChoice(RewardItemOption option)
        {
            if (choiceTaken || option == null || option.Item == null) return false;
            bool won = MatchRewardState.Result == MatchResult.Victory;
            int amount = 0;
            if (won && option.Item.RecompensaSucres)
            {
                amount = option.SucreAmount > 0 ? option.SucreAmount : SucreOffer.Roll(option.Item);
                if (RunMapState.Active)
                    RunMapState.GrantSucres(amount);
            }
            else if (won && RunMapState.Active && !ResultsWinReward.TryEquip(option.Item))
                return false;

            choiceTaken = true;
            option.MarkChosen();
            MatchRewardState.RememberChoice(option.Item, amount);
            if (won && RunMapState.Active)
                RunMapState.ResolveMatchReward();
            return true;
        }

        public void ContinueFromBar()
        {
            if (!Application.isPlaying) return;
            bool won = MatchRewardState.Result == MatchResult.Victory;
            if (won)
            {
                RunMapState.ClearSucresIfRunWon();
                Load(MapScene);
                return;
            }

            RunMapState.RequestNewRun();
            Load(TeamScene);
        }

        private IEnumerator PlayFlow()
        {
            MatchRewardState.RestoreIfNeeded();
            MatchResultState.Current();
            if (MatchRewardState.Result == MatchResult.None)
                MatchRewardState.Result = MatchResultState.Current();

            ShowSpeechPhase();
            yield return FadeOut();
        }

        private IEnumerator ClosePopupThenBar()
        {
            yield return new WaitForSeconds(0.25f);
            SetActive(PopupRoot, false);
            SetActive(DarkOverlay, false);
            ShowFinalPhase();
            yield return SlideBar();
        }

        private IEnumerator FadeOut()
        {
            if (Fade == null) yield break;
            Fade.gameObject.SetActive(true);
            Color color = Fade.color;
            color.a = 1f;
            Fade.color = color;
            float seconds = FadeSeconds > 0f ? FadeSeconds : 0.01f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                color.a = 1f - Mathf.Clamp01(t / seconds);
                Fade.color = color;
                yield return null;
            }
            color.a = 0f;
            Fade.color = color;
            Fade.raycastTarget = false;
        }

        private IEnumerator SlideBar()
        {
            if (Bar == null) yield break;
            StoreBarRest();
            Bar.gameObject.SetActive(true);
            Vector2 hidden = barRest + new Vector2(Bar.rect.width + 80f, 0f);
            Bar.anchoredPosition = hidden;
            float seconds = BarSlideSeconds > 0f ? BarSlideSeconds : 0.01f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / seconds);
                Bar.anchoredPosition = Vector2.Lerp(hidden, barRest, u);
                yield return null;
            }
            Bar.anchoredPosition = barRest;
        }

        private void ShowSpeechPhase()
        {
            PaintPortrait(MatchRewardState.RivalCharacter);
            if (SpeechText != null && !string.IsNullOrEmpty(MatchRewardState.SpokenLine))
                SpeechText.text = MatchRewardState.SpokenLine;
            SetActive(PhaseContinueButton, true);
            SetActive(DarkOverlay, false);
            SetActive(PopupRoot, false);
            SetActive(Bar != null ? Bar.gameObject : null, false);
            SetActive(FinalContinueButton, false);
        }

        private void ShowPopup()
        {
            choiceTaken = false;
            offer = ResolveOffer();
            if (Options != null)
            {
                for (int i = 0; i < Options.Length; i++)
                {
                    if (Options[i] == null) continue;
                    Options[i].Screen = this;
                    ItemDefinition shown = offer != null && i < offer.Length ? offer[i] : null;
                    Options[i].Show(shown, SucreOffer.Roll(shown));
                }
            }
            SetActive(PopupRoot, true);
        }

        private void ShowFinalPhase()
        {
            bool won = MatchRewardState.Result == MatchResult.Victory;
            SetActive(VictoryLabel, won);
            SetActive(DefeatLabel, !won);
            if (StatsText != null)
                StatsText.text = BuildStats();
            char grade = RewardGradeMath.Grade(MatchRewardState.PlayerLife, won);
            if (GradeText != null)
                GradeText.text = grade.ToString();
            PaintChosen(won ? MatchRewardState.ChosenItem : null);
            SetConseguisteVisible(won);
            if (SucresValueText != null)
                SucresValueText.text = RewardGradeMath.Sucres(grade).ToString();
            bool combined = won && SucreOffer.IsSucre(MatchRewardState.ChosenItem);
            if (combined && SucresTotalValueText != null)
                SucresTotalValueText.text = RewardGradeMath.TotalSucres(grade, MatchRewardState.ChosenSucres).ToString();
            ShowSucresTotal(combined);
            if (FinalContinueImage != null)
                FinalContinueImage.color = won ? WinContinueColor : LoseContinueColor;
            SetActive(FinalContinueButton, true);
            SetActive(PhaseContinueButton, false);
        }

        /// <summary>Alterna entre el total centrado y los dos íconos. No mueve ningún objeto.</summary>
        public void ShowSucresTotal(bool combined)
        {
            if (SucresTotalRoot == null) return;
            SetActive(SucresTotalRoot, combined);
            if (TwoIconLayout == null) return;
            for (int i = 0; i < TwoIconLayout.Length; i++)
                SetActive(TwoIconLayout[i], !combined);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying || SucresTotalRoot == null) return;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null && !Application.isPlaying)
                    ShowSucresTotal(PreviewSucresTotal);
            };
        }
#endif

        private string BuildStats()
        {
            return Line("Limpias", MatchRewardState.Limpias)
                + Line("Caídas", MatchRewardState.Caidas)
                + Line("Super caídas", MatchRewardState.SuperCaidas)
                + Line("Cartón", MatchRewardState.Carton)
                + Line("Super poderes", MatchRewardState.SuperPoderes);
        }

        private static string Line(string label, int[] values)
        {
            int mine = values != null && values.Length > 0 ? values[0] : 0;
            return label + "  " + mine + "\n";
        }

        private void ShowEditPreview()
        {
            PaintPortrait(PreviewCharacter);
            SetActive(PhaseContinueButton, true);
            SetActive(DarkOverlay, false);
            SetActive(PopupRoot, true);
            PaintPreviewRewards();
            ShowSucresTotal(PreviewSucresTotal);
            SetActive(Bar != null ? Bar.gameObject : null, true);
            SetActive(FinalContinueButton, true);
            if (Fade != null)
            {
                Color color = Fade.color;
                color.a = 0f;
                Fade.color = color;
                Fade.raycastTarget = false;
            }
            if (Bar != null && barRestStored)
                Bar.anchoredPosition = barRest;
            ShowEditStats();
        }

        private void ShowEditStats()
        {
            if (StatsText == null) return;
            StatsText.text = BuildPreviewStats();
        }

        private string BuildPreviewStats()
        {
            int[] zero = { 0, 0 };
            return Line("Limpias", zero)
                + Line("Caídas", zero)
                + Line("Super caídas", zero)
                + Line("Cartón", zero)
                + Line("Super poderes", zero);
        }

        private void PaintPortrait(CharacterDefinition character)
        {
            if (Portrait == null) return;
            Sprite art = null;
            if (character != null)
            {
                art = character.ResolveArt(CharacterArtSituation.PortraitRival, false);
                if (art == null)
                    art = character.ResolveArt(CharacterArtSituation.Portrait, false);
            }
            Portrait.sprite = art;
            Portrait.enabled = art != null;
            Portrait.preserveAspect = true;
            ApplyRewardMaskPresentation();
            ApplyRewardFraming(character);
            ApplyRewardSceneClip();
        }

        /// <summary>
        /// La máscara de Rival llena su rect: el rect tool y el recorte visible son el mismo tamaño.
        /// preserveAspect dejaba la máscara dibujada más baja que el rect de Scene.
        /// </summary>
        private void ApplyRewardMaskPresentation()
        {
            if (Portrait == null) return;
            RectTransform mask = Portrait.rectTransform.parent as RectTransform;
            if (mask == null) return;

            Image maskImage = mask.GetComponent<Image>();
            if (maskImage != null)
            {
                maskImage.type = Image.Type.Simple;
                maskImage.preserveAspect = false;
                maskImage.enabled = true;
                maskImage.maskable = true;
                Color color = Application.isPlaying ? Color.white : new Color(1f, 1f, 1f, 0f);
                if (maskImage.color != color)
                    maskImage.color = color;
                if (maskImage.canvasRenderer != null)
                    maskImage.canvasRenderer.cullTransparentMesh = false;
            }

            Mask uiMask = mask.GetComponent<Mask>();
            if (uiMask != null)
            {
                // En Scene el gráfico de la máscara queda transparente. Si el Mask
                // sigue activo, el stencil descarta el Art y el personaje desaparece.
                // El recorte de Scene lo hace UIRewardPortraitClip. En Play el Mask recorta.
                uiMask.enabled = Application.isPlaying;
                uiMask.showMaskGraphic = false;
                MaskUtilities.NotifyStencilStateChanged(uiMask);
            }
        }

        private void HookRewardClip()
        {
            if (rewardClipHooked) return;
            Canvas.willRenderCanvases += ApplyRewardSceneClip;
            rewardClipHooked = true;
        }

        private void UnhookRewardClip()
        {
            if (!rewardClipHooked) return;
            Canvas.willRenderCanvases -= ApplyRewardSceneClip;
            rewardClipHooked = false;
        }

        private void ApplyRewardSceneClip()
        {
            if (Portrait == null) return;
            RectTransform mask = Portrait.rectTransform.parent as RectTransform;
            if (mask == null) return;

            if (Application.isPlaying || PortraitClipMaterial == null)
            {
                ReleaseRewardClip();
                return;
            }

            EnsureRewardClipInstance();
            if (rewardClipInstance == null) return;
            if (Portrait.material != rewardClipInstance)
                Portrait.material = rewardClipInstance;

            Image maskImage = mask.GetComponent<Image>();
            Texture maskTexture = maskImage != null && maskImage.sprite != null
                ? maskImage.sprite.texture
                : null;
            PushRewardClip(Portrait.material, mask, maskTexture);
            PushRewardClip(Portrait.materialForRendering, mask, maskTexture);
        }

        private void EnsureRewardClipInstance()
        {
            if (PortraitClipMaterial == null || rewardClipInstance != null) return;
            rewardClipInstance = new Material(PortraitClipMaterial);
            rewardClipInstance.name = PortraitClipMaterial.name + " Reward";
            rewardClipInstance.hideFlags = HideFlags.HideAndDontSave;
        }

        private void PushRewardClip(Material material, RectTransform mask, Texture maskTexture)
        {
            if (material == null || mask == null) return;
            Rect rect = mask.rect;
            material.SetMatrix("_ClipWorldToLocal", mask.worldToLocalMatrix);
            material.SetVector(
                "_ClipRectLocal",
                new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
            if (maskTexture != null)
                material.SetTexture("_MaskTex", maskTexture);
            material.SetFloat("_ClipEnabled", 1f);
        }

        private void ReleaseRewardClip()
        {
            if (Portrait != null && rewardClipInstance != null && Portrait.material == rewardClipInstance)
                Portrait.material = null;

            if (rewardClipInstance == null) return;
            if (Application.isPlaying)
                Destroy(rewardClipInstance);
            else
                DestroyImmediate(rewardClipInstance);
            rewardClipInstance = null;
        }

        /// <summary>
        /// Aplica Reward framing de la ficha a Rival/Art. Si ya se aplicó el mismo valor, no lo pisa.
        /// </summary>
        public void ApplyRewardFraming(CharacterDefinition character)
        {
            if (Portrait == null || character == null) return;
            CharacterRewardFraming framing = character.RewardFraming;
            if (framing == null) return;

            ArtFraming resolved = framing.ToFraming();
            if (framingApplied
                && framedCharacter == character
                && framedOffset == framing.Offset
                && Mathf.Approximately(framedZoom, resolved.Zoom)
                && Mathf.Approximately(framedRotation, resolved.RotationDegrees)
                && framedFlipX == resolved.FlipX
                && framedFlipY == resolved.FlipY)
                return;

            RectTransform art = Portrait.rectTransform;
            if (art == null) return;
            Sprite sprite = Portrait.sprite;
            if (sprite == null) return;

            RectTransform mask = art.parent as RectTransform;
            Rect maskRect = mask != null ? mask.rect : new Rect(0f, 0f, 1009.39f, 1472.70f);
            float maskW = Mathf.Max(1f, Mathf.Abs(maskRect.width));
            float maskH = Mathf.Max(1f, Mathf.Abs(maskRect.height));

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskW, maskH,
                sprite.rect.width, sprite.rect.height,
                resolved, true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            art.anchorMin = new Vector2(0.5f, 0.5f);
            art.anchorMax = new Vector2(0.5f, 0.5f);
            art.pivot = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(sizeW, sizeH);
            art.anchoredPosition = new Vector2(posX, posY);
            art.localScale = new Vector3(sx, sy, 1f);
            art.localRotation = Quaternion.Euler(0f, 0f, rot);
            Portrait.preserveAspect = false;

            framedCharacter = character;
            framedOffset = framing.Offset;
            framedZoom = resolved.Zoom;
            framedRotation = resolved.RotationDegrees;
            framedFlipX = resolved.FlipX;
            framedFlipY = resolved.FlipY;
            framingApplied = true;
        }

        /// <summary>Fuerza a reaplicar el encuadre, por ejemplo al abrir la previa.</summary>
        public void RefreshRewardFraming(CharacterDefinition character)
        {
            framingApplied = false;
            ApplyRewardFraming(character);
        }

        private void PaintPreviewRewards()
        {
            ItemDefinition item = FirstPoolReward(false);
            ItemDefinition amulet = FirstPoolReward(true);
            if (Options != null)
            {
                for (int i = 0; i < Options.Length; i++)
                {
                    if (Options[i] == null) continue;
                    ItemDefinition shown = i == 1 && amulet != null ? amulet : item;
                    if (shown == null) shown = amulet;
                    int amount = shown != null && shown.RecompensaSucres ? shown.SucreMinimo : 0;
                    Options[i].Show(shown, amount);
                }
            }
            PaintChosen(item != null ? item : amulet);
        }

        private void SetConseguisteVisible(bool visible)
        {
            Transform root = Bar != null ? Bar : transform;
            Transform label = FindNamed(root, "Conseguiste");
            if (label != null)
                label.gameObject.SetActive(visible);
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindNamed(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private void PaintChosen(ItemDefinition chosen)
        {
            if (ChosenIcon != null)
            {
                Sprite art = chosen != null ? chosen.ResolveArt(ItemArtSituation.Icon) : null;
                ChosenIcon.sprite = art;
                ChosenIcon.enabled = art != null;
                ChosenIcon.preserveAspect = true;
                ItemArtResolve.ApplyRewardIconFraming(
                    ChosenIcon.rectTransform,
                    chosen,
                    ChosenIconRestPosition,
                    ChosenIconRestScale,
                    ChosenIconRestStored);
            }
            if (ChosenDiamond != null)
            {
                Sprite diamond = DiamondFor(chosen);
                ChosenDiamond.sprite = diamond;
                ChosenDiamond.enabled = diamond != null;
                ChosenDiamond.preserveAspect = true;
                ChosenDiamond.raycastTarget = false;
            }
            if (ChosenNameText != null)
                RewardNameWrap.Apply(ChosenNameText, chosen != null ? chosen.ResolvedDisplayName : string.Empty);
        }

        private Sprite DiamondFor(ItemDefinition item)
        {
            if (item == null || Options == null) return null;
            for (int i = 0; i < Options.Length; i++)
            {
                if (Options[i] == null) continue;
                return Options[i].DiamondSprite(item.Tier);
            }
            return null;
        }

        private ItemDefinition FirstPoolReward(bool amulet)
        {
            ItemDefinition[] pool = ItemPool.Members();
            if (pool == null || pool.Length == 0)
                pool = Pool;
            if (pool == null) return null;
            for (int i = 0; i < pool.Length; i++)
            {
                ItemDefinition item = pool[i];
                if (item == null || item.PassiveAmulet != amulet) continue;
                if (!ItemPool.Belongs(item)) continue;
                return item;
            }
            return null;
        }

        private ItemDefinition[] ResolveOffer()
        {
            if (RunMapState.Active && MatchRewardState.Result == MatchResult.Victory)
                RunMapState.BeginMatchReward();

            List<ItemDefinition> eligible = EligibleItems();
            char grade = RewardGradeMath.Grade(MatchRewardState.PlayerLife, true);
            RewardTierTable table = TierTable != null ? TierTable : GetComponent<RewardTierTable>();
            List<ItemDefinition> rivalDrops = MatchRewardState.RivalTeam != null
                ? MatchRewardState.RivalTeam.RivalItems()
                : null;
            if (table != null)
                return table.Draw(eligible, grade, rivalDrops);
            return RewardTierTable.Draw(
                eligible, Mathf.Max(1, RunMapState.CombatsWonInRun()), grade,
                null, RewardTierMath.DefaultSucreChancePercent, rivalDrops);
        }

        private List<ItemDefinition> EligibleItems()
        {
            var list = new List<ItemDefinition>();
            ItemDefinition[] pool = ItemPool.Members();
            if (pool == null || pool.Length == 0)
                pool = Pool;
            if (pool == null) return list;
            for (int i = 0; i < pool.Length; i++)
            {
                ItemDefinition item = pool[i];
                if (item == null || list.Contains(item)) continue;
                if (!ItemPool.Belongs(item)) continue;
                // Ítem o amuleto: los dos entran al azar desde el pool general.
                list.Add(item);
            }
            return list;
        }

        private void Wire()
        {
            if (wired) return;
            wired = true;
            WireButton(PhaseContinueButton, ContinueFromSpeech);
            WireButton(FinalContinueButton, ContinueFromBar);
        }

        private static void WireButton(GameObject go, UnityEngine.Events.UnityAction action)
        {
            if (go == null) return;
            Button button = go.GetComponent<Button>();
            if (button == null) return;
            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private void StoreBarRest()
        {
            if (Bar == null || barRestStored) return;
            barRest = Bar.anchoredPosition;
            barRestStored = true;
        }

        private static void Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            EditorInspectorGuard.ReleaseSceneSelection();
            SceneManager.LoadScene(sceneName);
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }
    }
}
