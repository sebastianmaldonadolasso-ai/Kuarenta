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
    /// Selección de equipo. Los objetos de UI viven en la escena y se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class TeamSelectScreen : MonoBehaviour
    {
        [Tooltip("Equipos reales del proyecto, en el orden de las miniaturas.")]
        public TeamDefinition[] Teams;

        public TeamPhotoMaskView Photo;
        public TeamThumbnailView[] Thumbnails;
        public CharacterPortraitMaskView[] ThumbnailPortraits;
        public Image[] ThumbnailFrames;
        public Image ItemIcon;
        public ItemSlotView ItemSlot;
        public Text TeamNameText;
        public Text MemberAText;
        public Text MemberBText;
        public Text HistoryText;
        public Text GameplayDescriptionText;
        public Text DeseoText;
        public Text ItemNameText;
        public Text ItemDescriptionText;

        public LocalizedText4 MemberAPrefix = new LocalizedText4();
        public LocalizedText4 MemberBPrefix = new LocalizedText4();
        public LocalizedText4 EmptyHistory = new LocalizedText4();
        public LocalizedText4 EmptyItem = new LocalizedText4();

        [Tooltip("Índice visible en Scene y al abrir la pantalla.")]
        public int SelectedIndex;

        public Color ThumbnailIdle = new Color(0.15f, 0.12f, 0.1f, 0.85f);
        public Color ThumbnailSelected = new Color(0.85f, 0.78f, 0.55f, 1f);

        [InspectorName("Escala del thumbnail inactivo")]
        [Range(0.1f, 1f)]
        [Tooltip("El thumbnail del equipo que no se está viendo se multiplica por este valor. 0.7 = 30% más pequeño.")]
        public float InactiveThumbnailScale = 0.7f;

        [InspectorName("Opacidad del thumbnail inactivo")]
        [Range(0f, 1f)]
        [Tooltip("Opacidad del thumbnail del equipo que no se está viendo. 0.6 = opacidad al 60%.")]
        public float InactiveThumbnailOpacity = 0.6f;

        private Vector3[] thumbnailBaseScale;
        private float[] thumbnailBaseAlpha;
        private Vector3[] thumbnailAppliedScale;
        private float[] thumbnailAppliedAlpha;

        [Tooltip("Escena de Continuar. El flujo actual sigue a SeleccionDeck.")]
        public string ContinueScene = "SeleccionDeck";

        [Tooltip("Escena de Regresar.")]
        public string BackScene = "MenuPrincipal";

        private void OnEnable()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved -= OnSceneSaved;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += OnSceneSaved;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= RestoreThumbnailLayout;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += RestoreThumbnailLayout;
#endif
            thumbnailBaseScale = null;
            thumbnailBaseAlpha = null;
            thumbnailAppliedScale = null;
            thumbnailAppliedAlpha = null;
            if (Application.isPlaying)
                TeamSelectionState.ClearConfirmation();
            ShowSelected();
        }

        private void OnValidate()
        {
            if (Teams != null && Teams.Length > 0)
                SelectedIndex = Mathf.Clamp(SelectedIndex, 0, Teams.Length - 1);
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
#endif
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= ShowSelectedIfAlive;
#endif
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
            if (Teams == null || Teams.Length == 0) return;
            SelectedIndex = (SelectedIndex - 1 + Teams.Length) % Teams.Length;
            ShowSelected();
        }

        public void ShowNext()
        {
            if (Teams == null || Teams.Length == 0) return;
            SelectedIndex = (SelectedIndex + 1) % Teams.Length;
            ShowSelected();
        }

        public void SelectIndex(int index)
        {
            if (Teams == null || index < 0 || index >= Teams.Length) return;
            SelectedIndex = index;
            ShowSelected();
        }

        public void SelectRandom()
        {
            if (Teams == null || Teams.Length == 0) return;
            if (Teams.Length == 1)
            {
                SelectedIndex = 0;
            }
            else
            {
                int next = SelectedIndex;
                int guard = 0;
                while (next == SelectedIndex && guard < 8)
                {
                    next = Random.Range(0, Teams.Length);
                    guard++;
                }
                SelectedIndex = next;
            }

            ShowSelected();
        }

        public void ContinueFlow()
        {
            RememberSelection();
            TeamSelectionState.Confirm();
            if (!string.IsNullOrEmpty(ContinueScene))
                SceneManager.LoadScene(ContinueScene);
        }

        public void BackToMenu()
        {
            if (!string.IsNullOrEmpty(BackScene))
                SceneManager.LoadScene(BackScene);
        }

        public void ShowSelected()
        {
            TeamDefinition team = CurrentTeam();
            RememberSelection();

            if (Photo != null)
                Photo.ShowTeam(team);

            SetValue(TeamNameText, team != null ? team.Name : null);
            SetMember(MemberAText, team != null ? team.SeatA : null);
            SetMember(MemberBText, team != null ? team.SeatB : null);

            string history = team != null && team.History != null
                ? team.History.ResolveSpanishOrAny()
                : string.Empty;
            if (string.IsNullOrWhiteSpace(history) && EmptyHistory != null)
                history = EmptyHistory.ResolveSpanishOrAny();
            SetText(HistoryText, history);
            SetValue(GameplayDescriptionText, team != null ? team.GameplayDescription : null);
            SetValue(DeseoText, team != null ? team.Deseo : null);

            ItemDefinition item = ResolveItem(team);
            ShowItemSlot(team, item);
            if (ItemIcon != null && ItemSlot == null)
            {
                Sprite art = item != null ? item.ResolveArt(ItemArtSituation.Icon) : null;
                ItemIcon.sprite = art;
                ItemIcon.enabled = art != null;
                ItemIcon.preserveAspect = true;
            }

            if (item != null)
            {
                SetText(ItemNameText, item.ResolvedDisplayName);
                string desc = item.ResolvedCodexDescription;
                SetText(ItemDescriptionText, desc);
            }
            else
            {
                SetText(ItemNameText, EmptyItem != null ? EmptyItem.ResolveSpanishOrAny() : string.Empty);
                SetText(ItemDescriptionText, string.Empty);
            }

            RefreshThumbnails();
        }

        private void RefreshThumbnails()
        {
            if (Teams == null) return;
            for (int i = 0; i < Teams.Length; i++)
            {
                TeamDefinition team = Teams[i];
                if (Thumbnails != null && i < Thumbnails.Length && Thumbnails[i] != null)
                    Thumbnails[i].Show(team);
            }

            ApplyThumbnailEmphasis();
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
                TeamThumbnailView thumb = Thumbnails[i];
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
                TeamThumbnailView thumb = Thumbnails[i];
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
            // Play o un reload pueden empezar con el thumbnail ya reducido.
            // Esa escala y esa opacidad no son el tamaño normal del layout.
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
                TeamThumbnailView thumb = Thumbnails[i];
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
        }

        private void OnSceneSaved(UnityEngine.SceneManagement.Scene scene)
        {
            if (scene != gameObject.scene) return;
            ApplyThumbnailEmphasis();
        }
#endif

        private TeamDefinition CurrentTeam()
        {
            if (Teams == null || Teams.Length == 0) return null;
            if (SelectedIndex < 0 || SelectedIndex >= Teams.Length)
                SelectedIndex = 0;
            return Teams[SelectedIndex];
        }

        private void RememberSelection()
        {
            TeamSelectionState.Remember(CurrentTeam(), SelectedIndex);
        }

        private void ShowItemSlot(TeamDefinition team, ItemDefinition item)
        {
            if (ItemSlot == null) return;

            ItemSlot.OwnerTeam = team;
            ItemSlot.PreviewItem = item;
            ItemSlot.RememberSlotItem = false;
            if (ItemSlot.gameObject.activeSelf != (item != null))
                ItemSlot.gameObject.SetActive(item != null);
            if (item != null)
                ItemSlot.Apply(item, applyMaskBoxFromFraming: true);

            if (ItemIcon != null && ItemIcon.gameObject.activeSelf)
                ItemIcon.gameObject.SetActive(false);
        }

        private static ItemDefinition ResolveItem(TeamDefinition team)
        {
            if (team == null) return null;
            if (team.ItemSlot0 != null) return team.ItemSlot0;
            if (team.ItemSlot1 != null) return team.ItemSlot1;
            int count = team.ResolvedAmuletSlotCount;
            for (int i = 0; i < count; i++)
            {
                ItemDefinition amulet = team.GetAmuletSlot(i);
                if (amulet != null) return amulet;
            }

            return null;
        }

        private static void SetValue(Text label, LocalizedText4 copy)
        {
            TeamSelectValueText value = label != null ? label.GetComponent<TeamSelectValueText>() : null;
            if (value != null)
            {
                value.SetCopy(copy);
                return;
            }

            SetText(label, copy != null ? copy.ResolveSpanishOrAny() : string.Empty);
        }

        private static void SetMember(Text label, CharacterDefinition character)
        {
            TeamSelectValueText value = label != null ? label.GetComponent<TeamSelectValueText>() : null;
            if (value != null)
            {
                if (character == null) value.SetPlain(string.Empty);
                else value.SetCopy(character.ResolvedNameSlots());
                return;
            }

            SetText(label, character != null ? character.ResolvedDisplayName : string.Empty);
        }

        private static void SetText(Text label, string value)
        {
            if (label == null) return;
            if (label.text != value)
                label.text = value ?? string.Empty;
        }
    }
}
