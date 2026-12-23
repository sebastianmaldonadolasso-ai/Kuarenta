using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Selección de mazo. Los objetos de UI viven en la escena y se editan en el Inspector.
    /// Los textos fijos no se reescriben. Nombre y descripción siguen el mazo elegido
    /// y conservan lo que se escriba a mano.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class DeckSelectScreen : MonoBehaviour
    {
        [Tooltip("Mazos del proyecto, en el orden de las miniaturas.")]
        public DeckDefinition[] Decks;

        public DeckPreviewCard CardA;
        public DeckPreviewCard CardB;
        public Text DeckNameText;
        public Text DeckDescriptionText;
        [Tooltip("Estrellas de dificultad. Cada una es un Image de escena con el PNG star.")]
        public Image[] DifficultyStars;
        public Image[] Thumbnails;

        [Tooltip("Miniatura bloqueada si el mazo no trae la suya.")]
        public Sprite LockedThumbnail;

        [Tooltip("Índice visible en Scene y al abrir la pantalla.")]
        public int SelectedIndex;

        [InspectorName("Escala del thumbnail inactivo")]
        [Range(0.1f, 1f)]
        [Tooltip("El thumbnail del mazo que no se está viendo se multiplica por este valor. 0.7 = 30% más pequeño.")]
        public float InactiveThumbnailScale = 0.7f;

        [InspectorName("Opacidad del thumbnail inactivo")]
        [Range(0f, 1f)]
        [Tooltip("Opacidad del thumbnail del mazo que no se está viendo. 0.6 = opacidad al 60%.")]
        public float InactiveThumbnailOpacity = 0.6f;

        [Tooltip("Escena de Continuar. El flujo actual sigue a Mapa.")]
        public string ContinueScene = "Mapa";

        [Tooltip("Escena de Atrás. El flujo vuelve a SeleccionEquipo.")]
        public string BackScene = "SeleccionEquipo";

        // El sorteo vive solo en esta visita a la escena. No se guarda en el archivo.
        [System.NonSerialized] public int PreviewSuitA;
        [System.NonSerialized] public int PreviewRankA;
        [System.NonSerialized] public int PreviewSuitB;
        [System.NonSerialized] public int PreviewRankB;
        [System.NonSerialized] public bool PreviewChosen;
        [System.NonSerialized] public int PreviewDeckIndex = -1;
        private bool previewRolledThisVisit;

        private Vector3[] thumbnailBaseScale;
        private float[] thumbnailBaseAlpha;
        private Vector3[] thumbnailAppliedScale;
        private float[] thumbnailAppliedAlpha;
        private DeckDefinition shownDeck;
        private string shownName;
        private string shownDescription;
        private string shownDeckSnapshot;

        private void OnEnable()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved -= OnSceneSaved;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += OnSceneSaved;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= RestoreThumbnailLayout;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += RestoreThumbnailLayout;
            UnityEditor.EditorApplication.update -= WatchDeckAssets;
            UnityEditor.EditorApplication.update += WatchDeckAssets;
#endif
            thumbnailBaseScale = null;
            thumbnailBaseAlpha = null;
            thumbnailAppliedScale = null;
            thumbnailAppliedAlpha = null;
            if (Application.isPlaying)
                DeckSelectionState.ClearConfirmation();
            previewRolledThisVisit = false;
            PreviewChosen = false;
            PreviewDeckIndex = -1;
            ShowSelected();
        }

        private void OnValidate()
        {
            if (Decks != null && Decks.Length > 0)
                SelectedIndex = Mathf.Clamp(SelectedIndex, 0, Decks.Length - 1);
#if UNITY_EDITOR
            EditorApplication.delayCall += ShowSelectedIfAlive;
#else
            ShowSelected();
#endif
        }

        private void OnDisable()
        {
            RestoreThumbnailLayout();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved -= OnSceneSaved;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= RestoreThumbnailLayout;
            UnityEditor.EditorApplication.update -= WatchDeckAssets;
#endif
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= ShowSelectedIfAlive;
            EditorApplication.update -= WatchDeckAssets;
#endif
        }

        private void Update()
        {
            if (!Application.isPlaying)
                WatchDeckAssets();
        }

        /// <summary>
        /// En Scene, un cambio del asset del mazo no llama OnValidate de esta pantalla.
        /// Si el Inspector del deck cambia, se vuelve a pintar sin entrar en Play.
        /// </summary>
        private void WatchDeckAssets()
        {
            if (Application.isPlaying) return;
            if (this == null) return;

            PullManualDeckEdits();
            string snapshot = BuildDeckSnapshot();
            if (snapshot == shownDeckSnapshot) return;
            ShowSelected();
        }

        private string BuildDeckSnapshot()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(SelectedIndex).Append('|').Append(LockedThumbnail != null ? LockedThumbnail.GetEntityId().ToString() : "0");
            if (Decks == null) return sb.ToString();

            for (int i = 0; i < Decks.Length; i++)
            {
                DeckDefinition deck = Decks[i];
                sb.Append('#').Append(i).Append(':');
                if (deck == null)
                {
                    sb.Append("null");
                    continue;
                }

                sb.Append(deck.GetEntityId().ToString()).Append('|');
                sb.Append(deck.DeckId).Append('|');
                AppendCopy(sb, deck.Name);
                AppendCopy(sb, deck.Description);
                AppendCopy(sb, deck.History);
                sb.Append(deck.Difficulty).Append('|');
                sb.Append(deck.Unlocked ? 1 : 0).Append('|');
                sb.Append(deck.Thumbnail != null ? deck.Thumbnail.GetEntityId().ToString() : "0").Append('|');
                sb.Append(deck.LockedThumbnail != null ? deck.LockedThumbnail.GetEntityId().ToString() : "0").Append('|');
                sb.Append(deck.CardBack != null ? deck.CardBack.GetEntityId().ToString() : "0").Append('|');
                sb.Append(deck.Faces != null ? deck.Faces.GetEntityId().ToString() : "0");
            }

            return sb.ToString();
        }

        private static void AppendCopy(System.Text.StringBuilder sb, LocalizedText4 copy)
        {
            if (copy == null)
            {
                sb.Append("|||");
                return;
            }

            sb.Append(copy.English).Append('|');
            sb.Append(copy.French).Append('|');
            sb.Append(copy.Spanish).Append('|');
            sb.Append(copy.Portuguese).Append('|');
        }

        private void ShowSelectedIfAlive()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= ShowSelectedIfAlive;
#endif
            if (this == null) return;
            ShowSelected();
        }

        public void ShowPrevious()
        {
            if (Decks == null || Decks.Length == 0) return;
            int next = (SelectedIndex - 1 + Decks.Length) % Decks.Length;
            if (!IsUnlocked(next)) return;
            SelectedIndex = next;
            ShowSelected();
        }

        public void ShowNext()
        {
            if (Decks == null || Decks.Length == 0) return;
            int next = (SelectedIndex + 1) % Decks.Length;
            if (!IsUnlocked(next)) return;
            SelectedIndex = next;
            ShowSelected();
        }

        public void SelectIndex(int index)
        {
            if (Decks == null || index < 0 || index >= Decks.Length) return;
            if (!IsUnlocked(index)) return;
            SelectedIndex = index;
            ShowSelected();
        }

        private bool IsUnlocked(int index)
        {
            if (Decks == null || index < 0 || index >= Decks.Length) return false;
            DeckDefinition deck = Decks[index];
            return deck != null && deck.Unlocked;
        }

        public void SelectRandom()
        {
            if (Decks == null || Decks.Length == 0) return;

            int unlocked = 0;
            for (int i = 0; i < Decks.Length; i++)
            {
                if (Decks[i] != null && Decks[i].Unlocked)
                    unlocked++;
            }

            if (unlocked == 0) return;

            int pick = Random.Range(0, unlocked);
            int seen = 0;
            for (int i = 0; i < Decks.Length; i++)
            {
                if (Decks[i] == null || !Decks[i].Unlocked) continue;
                if (seen == pick)
                {
                    SelectedIndex = i;
                    break;
                }

                seen++;
            }

            ShowSelected();
        }

        public void ContinueFlow()
        {
            DeckDefinition deck = CurrentDeck();
            if (deck == null || !deck.Unlocked) return;

            RememberSelection();
            DeckSelectionState.Confirm();
            RunMapState.RequestNewRun();
            if (!string.IsNullOrEmpty(ContinueScene))
                SceneManager.LoadScene(ContinueScene);
        }

        public void BackToTeams()
        {
            if (!string.IsNullOrEmpty(BackScene))
                SceneManager.LoadScene(BackScene);
        }

        public void ShowSelected()
        {
            DeckDefinition deck = CurrentDeck();
            RememberSelection();
            SyncDeckTexts(deck);
            ShowPreviewCards(deck);
            ShowDifficulty(deck);
            RefreshThumbnails();
            shownDeckSnapshot = BuildDeckSnapshot();
        }

        private void SyncDeckTexts(DeckDefinition deck)
        {
            bool deckChanged = deck != shownDeck;
            if (!deckChanged)
                PullManualDeckEdits();

            if (deckChanged || AssetCopyChanged(deck))
            {
                SetValue(DeckNameText, deck != null ? deck.Name : null);
                SetValue(DeckDescriptionText, deck != null ? deck.Description : null);
                shownDeck = deck;
                shownName = CopySpanish(deck != null ? deck.Name : null);
                shownDescription = CopySpanish(deck != null ? deck.Description : null);
            }
        }

        private bool AssetCopyChanged(DeckDefinition deck)
        {
            string name = CopySpanish(deck != null ? deck.Name : null);
            string description = CopySpanish(deck != null ? deck.Description : null);
            return name != shownName || description != shownDescription;
        }

        private void PullManualDeckEdits()
        {
            DeckDefinition deck = shownDeck != null ? shownDeck : CurrentDeck();
            if (deck == null) return;

            DeckSelectValueText nameValue = ValueOf(DeckNameText);
            if (nameValue != null && nameValue.HasManualEdit())
            {
                WriteCopy(deck.Name, nameValue.CurrentCopy());
                shownName = CopySpanish(deck.Name);
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    EditorUtility.SetDirty(deck);
#endif
            }

            DeckSelectValueText descriptionValue = ValueOf(DeckDescriptionText);
            if (descriptionValue != null && descriptionValue.HasManualEdit())
            {
                WriteCopy(deck.Description, descriptionValue.CurrentCopy());
                shownDescription = CopySpanish(deck.Description);
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    EditorUtility.SetDirty(deck);
#endif
            }
        }

        private void ShowPreviewCards(DeckDefinition deck)
        {
            bool resetFlip = !previewRolledThisVisit || !PreviewChosen || PreviewDeckIndex != SelectedIndex || !IsCourtRank(PreviewRankA) || !IsCourtRank(PreviewRankB);
            if (resetFlip)
                ChoosePreviewCards(deck);

            Sprite back = ResolveBack(deck);
            ShowCard(CardA, ResolveFace(deck, PreviewSuitA, PreviewRankA), back, resetFlip);
            ShowCard(CardB, ResolveFace(deck, PreviewSuitB, PreviewRankB), back, resetFlip);
        }

        private void ChoosePreviewCards(DeckDefinition deck)
        {
            List<CardArtEntry> faces = CourtFaces(deck);
            if (faces.Count == 0)
            {
                PreviewChosen = false;
                return;
            }

            int first = Random.Range(0, faces.Count);
            int second = first;
            if (faces.Count > 1)
            {
                int guard = 0;
                while (second == first && guard < 12)
                {
                    second = Random.Range(0, faces.Count);
                    guard++;
                }
            }

            PreviewSuitA = (int)faces[first].Suit;
            PreviewRankA = faces[first].Rank;
            PreviewSuitB = (int)faces[second].Suit;
            PreviewRankB = faces[second].Rank;
            PreviewChosen = true;
            PreviewDeckIndex = SelectedIndex;
            previewRolledThisVisit = true;
        }

        private static void ShowCard(DeckPreviewCard card, Sprite front, Sprite back, bool resetFlip)
        {
            if (card == null) return;
            if (resetFlip)
                card.ShowingBack = false;
            card.ShowSprites(front, back);
        }

        private void ShowDifficulty(DeckDefinition deck)
        {
            if (DifficultyStars == null) return;
            int difficulty = deck != null ? Mathf.Clamp(deck.Difficulty, 1, 5) : 0;
            for (int i = 0; i < DifficultyStars.Length; i++)
            {
                Image star = DifficultyStars[i];
                if (star == null) continue;
                if (!star.gameObject.activeSelf)
                    star.gameObject.SetActive(true);
                CanvasGroup group = star.GetComponent<CanvasGroup>();
                if (group == null)
                    group = star.gameObject.AddComponent<CanvasGroup>();
                float alpha = i < difficulty ? 1f : 0.22f;
                if (!Mathf.Approximately(group.alpha, alpha))
                    group.alpha = alpha;
            }
        }

        private void RefreshThumbnails()
        {
            if (Decks == null || Thumbnails == null) return;
            int count = Mathf.Min(Decks.Length, Thumbnails.Length);
            for (int i = 0; i < count; i++)
            {
                Image thumb = Thumbnails[i];
                if (thumb == null) continue;
                DeckDefinition deck = Decks[i];
                Sprite sprite = ResolveThumbnail(deck);
                if (thumb.sprite != sprite)
                    thumb.sprite = sprite;
                thumb.enabled = true;
                thumb.preserveAspect = true;
            }

            ApplyThumbnailEmphasis();
        }

        private Sprite ResolveThumbnail(DeckDefinition deck)
        {
            if (deck != null && deck.Unlocked && deck.Thumbnail != null)
                return deck.Thumbnail;
            if (deck != null && deck.LockedThumbnail != null)
                return deck.LockedThumbnail;
            return LockedThumbnail;
        }

        private Sprite ResolveFace(DeckDefinition deck, int suit, int rank)
        {
            CardArtLibrary faces = ResolveFaces(deck);
            if (faces == null) return null;
            Card card = new Card((Suit)suit, rank);
            return faces.GetFace(card);
        }

        private Sprite ResolveBack(DeckDefinition deck)
        {
            if (deck != null && deck.CardBack != null)
                return deck.CardBack;

            CardArtLibrary faces = ResolveFaces(deck);
            if (faces != null && faces.GetBack() != null)
                return faces.GetBack();

            DeckArtCatalog catalog = Resources.Load<DeckArtCatalog>("Malandro/DeckArtCatalog");
            if (catalog != null)
            {
                string id = deck != null ? deck.DeckId : catalog.ActiveDeckId;
                Sprite fromCatalog = catalog.ResolveBack(id, null);
                if (fromCatalog != null) return fromCatalog;
            }

            return null;
        }

        private CardArtLibrary ResolveFaces(DeckDefinition deck)
        {
            if (deck != null && deck.Faces != null)
                return deck.Faces;

            DeckArtCatalog catalog = Resources.Load<DeckArtCatalog>("Malandro/DeckArtCatalog");
            CardArtLibrary fallback = Resources.Load<CardArtLibrary>("Malandro/CardArtLibrary");
            if (catalog != null)
            {
                string id = deck != null ? deck.DeckId : catalog.ActiveDeckId;
                return catalog.ResolveFaces(id, fallback);
            }

            return fallback;
        }

        private List<CardArtEntry> CourtFaces(DeckDefinition deck)
        {
            var faces = new List<CardArtEntry>();
            CardArtLibrary library = ResolveFaces(deck);
            if (library == null || library.Cards == null) return faces;

            for (int i = 0; i < library.Cards.Count; i++)
            {
                CardArtEntry entry = library.Cards[i];
                if (entry == null || entry.Face == null) continue;
                if (!IsCourtRank(entry.Rank)) continue;
                faces.Add(entry);
            }

            return faces;
        }

        private static bool IsCourtRank(int rank)
        {
            return rank == 11 || rank == 12 || rank == 13;
        }

        private void ApplyThumbnailEmphasis()
        {
            if (Thumbnails == null) return;
            EnsureThumbnailBases();
            RepairEmphasizedBases();

            float inactiveScale = Mathf.Clamp(InactiveThumbnailScale, 0.1f, 1f);
            float inactiveOpacity = Mathf.Clamp01(InactiveThumbnailOpacity);

            for (int i = 0; i < Thumbnails.Length; i++)
            {
                Image thumb = Thumbnails[i];
                if (thumb == null) continue;

                RectTransform rect = thumb.transform as RectTransform;
                if (rect == null) continue;

                bool active = i == SelectedIndex;
                Vector3 baseScale = thumbnailBaseScale[i];
                float baseAlpha = thumbnailBaseAlpha[i];

                if (active && thumbnailAppliedScale != null && rect.localScale != thumbnailAppliedScale[i])
                {
                    Vector3 inactiveScaleNow = thumbnailBaseScale[i] * inactiveScale;
                    if (rect.localScale != inactiveScaleNow)
                    {
                        baseScale = rect.localScale;
                        thumbnailBaseScale[i] = baseScale;
                    }
                }

                Vector3 scale = active ? baseScale : baseScale * inactiveScale;
                float alpha = active ? baseAlpha : baseAlpha * inactiveOpacity;

                rect.localScale = scale;
                CanvasGroup group = thumb.GetComponent<CanvasGroup>();
                if (group == null)
                    group = thumb.gameObject.AddComponent<CanvasGroup>();
                group.alpha = alpha;
                group.blocksRaycasts = true;
                group.interactable = true;

                thumbnailAppliedScale[i] = scale;
                thumbnailAppliedAlpha[i] = alpha;
            }
        }

        private void EnsureThumbnailBases()
        {
            int count = Thumbnails.Length;
            if (thumbnailBaseScale != null && thumbnailBaseScale.Length == count) return;

            thumbnailBaseScale = new Vector3[count];
            thumbnailBaseAlpha = new float[count];
            thumbnailAppliedScale = new Vector3[count];
            thumbnailAppliedAlpha = new float[count];

            for (int i = 0; i < count; i++)
            {
                Image thumb = Thumbnails[i];
                if (thumb == null)
                {
                    thumbnailBaseScale[i] = Vector3.one;
                    thumbnailBaseAlpha[i] = 1f;
                    continue;
                }

                Vector3 scale = thumb.transform.localScale;
                CanvasGroup group = thumb.GetComponent<CanvasGroup>();
                float alpha = group != null ? group.alpha : 1f;
                RecoverLayoutIfEmphasized(ref scale, ref alpha);
                thumbnailBaseScale[i] = scale;
                thumbnailBaseAlpha[i] = alpha;
                thumbnailAppliedScale[i] = thumb.transform.localScale;
                thumbnailAppliedAlpha[i] = group != null ? group.alpha : 1f;
            }
        }

        private void RecoverLayoutIfEmphasized(ref Vector3 scale, ref float alpha)
        {
            float inactiveScale = Mathf.Clamp(InactiveThumbnailScale, 0.1f, 1f);
            float inactiveOpacity = Mathf.Clamp01(InactiveThumbnailOpacity);
            if (inactiveOpacity <= 0.001f || inactiveScale <= 0.001f) return;
            int guard = 0;
            while (guard < 4 && alpha < 0.999f && LooksLikeInactiveOpacity(alpha, inactiveOpacity))
            {
                scale /= inactiveScale;
                alpha = Mathf.Clamp01(alpha / inactiveOpacity);
                guard++;
            }
        }

        private void RepairEmphasizedBases()
        {
            if (thumbnailBaseScale == null || thumbnailBaseAlpha == null) return;
            for (int i = 0; i < thumbnailBaseScale.Length; i++)
            {
                Vector3 scale = thumbnailBaseScale[i];
                float alpha = thumbnailBaseAlpha[i];
                RecoverLayoutIfEmphasized(ref scale, ref alpha);
                thumbnailBaseScale[i] = scale;
                thumbnailBaseAlpha[i] = alpha;
            }
        }

        private static bool LooksLikeInactiveOpacity(float alpha, float inactiveOpacity)
        {
            if (Mathf.Abs(alpha - inactiveOpacity) <= 0.02f) return true;
            float twice = inactiveOpacity * inactiveOpacity;
            return Mathf.Abs(alpha - twice) <= 0.02f;
        }

        private void RestoreThumbnailLayout()
        {
            if (Thumbnails == null || thumbnailBaseScale == null) return;

            for (int i = 0; i < Thumbnails.Length && i < thumbnailBaseScale.Length; i++)
            {
                Image thumb = Thumbnails[i];
                if (thumb == null) continue;
                thumb.transform.localScale = thumbnailBaseScale[i];
                CanvasGroup group = thumb.GetComponent<CanvasGroup>();
                if (group != null)
                    group.alpha = thumbnailBaseAlpha[i];
            }
        }

#if UNITY_EDITOR
        private void OnSceneSaving(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (scene != gameObject.scene) return;
            RestoreThumbnailLayout();
            ClearSavedPreviewFaces();
        }

        private void OnSceneSaved(UnityEngine.SceneManagement.Scene scene)
        {
            if (scene != gameObject.scene) return;
            ApplyThumbnailEmphasis();
            ShowPreviewCards(CurrentDeck());
        }

        private void ClearSavedPreviewFaces()
        {
            ClearCardFace(CardA);
            ClearCardFace(CardB);
        }

        private static void ClearCardFace(DeckPreviewCard card)
        {
            if (card == null) return;
            if (card.Front != null)
                card.Front.sprite = null;
            if (card.Back != null)
                card.Back.sprite = null;
        }
#endif

        private DeckDefinition CurrentDeck()
        {
            if (Decks == null || Decks.Length == 0) return null;
            if (SelectedIndex < 0 || SelectedIndex >= Decks.Length)
                SelectedIndex = 0;
            return Decks[SelectedIndex];
        }

        private void RememberSelection()
        {
            DeckSelectionState.Remember(CurrentDeck(), SelectedIndex);
        }

        private static void SetValue(Text label, LocalizedText4 copy)
        {
            DeckSelectValueText value = ValueOf(label);
            if (value != null)
            {
                value.SetCopy(copy);
                return;
            }

            if (label == null) return;
            string next = copy != null ? copy.ResolveSpanishOrAny() : string.Empty;
            if (label.text != next)
                label.text = next;
        }

        private static DeckSelectValueText ValueOf(Text label)
        {
            return label != null ? label.GetComponent<DeckSelectValueText>() : null;
        }

        private static void WriteCopy(LocalizedText4 target, LocalizedText4 source)
        {
            if (target == null || source == null) return;
            target.English = source.English;
            target.French = source.French;
            target.Spanish = source.Spanish;
            target.Portuguese = source.Portuguese;
        }

        private static string CopySpanish(LocalizedText4 copy)
        {
            return copy != null ? copy.ResolveSpanishOrAny() : string.Empty;
        }
    }
}
