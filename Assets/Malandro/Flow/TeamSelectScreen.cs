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
        public CharacterPortraitMaskView[] ThumbnailPortraits;
        public Image[] ThumbnailFrames;
        public Image ItemIcon;
        public Text TeamNameText;
        public Text MemberAText;
        public Text MemberBText;
        public Text HistoryText;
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

        [Tooltip("Escena de Continuar. El flujo actual sigue a SeleccionDeck.")]
        public string ContinueScene = "SeleccionDeck";

        [Tooltip("Escena de Regresar.")]
        public string BackScene = "MenuPrincipal";

        private void OnEnable()
        {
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

            SetText(TeamNameText, team != null ? team.ResolvedDisplayName() : string.Empty);
            SetText(MemberAText, FormatMember(MemberAPrefix, team != null ? team.SeatA : null));
            SetText(MemberBText, FormatMember(MemberBPrefix, team != null ? team.SeatB : null));

            string history = team != null && team.History != null
                ? team.History.ResolveSpanishOrAny()
                : string.Empty;
            if (string.IsNullOrWhiteSpace(history) && EmptyHistory != null)
                history = EmptyHistory.ResolveSpanishOrAny();
            SetText(HistoryText, history);

            ItemDefinition item = ResolveItem(team);
            if (ItemIcon != null)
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

            RefreshThumbnails(team);
        }

        private void RefreshThumbnails(TeamDefinition selected)
        {
            if (Teams == null) return;
            for (int i = 0; i < Teams.Length; i++)
            {
                TeamDefinition team = Teams[i];
                if (ThumbnailPortraits != null && i < ThumbnailPortraits.Length && ThumbnailPortraits[i] != null)
                {
                    CharacterDefinition preview = team != null ? team.SeatA : null;
                    ThumbnailPortraits[i].PreviewCharacter = preview;
                    ThumbnailPortraits[i].Apply(preview, false);
                }

                if (ThumbnailFrames != null && i < ThumbnailFrames.Length && ThumbnailFrames[i] != null)
                    ThumbnailFrames[i].color = team == selected ? ThumbnailSelected : ThumbnailIdle;
            }
        }

        private TeamDefinition CurrentTeam()
        {
            if (Teams == null || Teams.Length == 0) return null;
            if (SelectedIndex < 0 || SelectedIndex >= Teams.Length)
                SelectedIndex = 0;
            return Teams[SelectedIndex];
        }

        private void RememberSelection()
        {
            TeamSelectionState.SelectedIndex = SelectedIndex;
            TeamSelectionState.SelectedTeam = CurrentTeam();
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

        private static string FormatMember(LocalizedText4 prefix, CharacterDefinition character)
        {
            string head = prefix != null ? prefix.ResolveSpanishOrAny() : string.Empty;
            string name = character != null ? character.ResolvedDisplayName : string.Empty;
            if (string.IsNullOrEmpty(head)) return name;
            if (string.IsNullOrEmpty(name)) return head;
            return head + " " + name;
        }

        private static void SetText(Text label, string value)
        {
            if (label == null) return;
            if (label.text != value)
                label.text = value ?? string.Empty;
        }
    }
}
