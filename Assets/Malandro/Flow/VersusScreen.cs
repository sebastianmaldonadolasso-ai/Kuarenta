using Malandro.Content;
using Malandro.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Pantalla VS entre el mapa y la pelea. Fotos, nombres, ítems, deck y JUGAR viven en la escena.
    /// El código pinta el equipo, el rival del mapa y el mazo elegido. No mueve el layout.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class VersusScreen : MonoBehaviour
    {
        public Image Background;
        public TeamPhotoMaskView PlayerPhoto;
        public TeamPhotoMaskView RivalPhoto;
        public Image PlayerBackground;
        public Image RivalBackground;
        public Text PlayerName;
        public LocalizedUiText PlayerNameCopy;
        public Text RivalName;
        public LocalizedUiText RivalNameCopy;
        public VersusItemView[] PlayerItems;
        public VersusItemView[] PlayerAmulets;
        public VersusItemView[] RivalItems;
        public VersusItemView[] RivalAmulets;
        public Image DeckCard;
        public Image DeckFrame;
        public Button PlayButton;
        public VersusItemPopup ItemPopup;
        public VersusItemPopup AmuletPopup;
        public VersusDeckPopup DeckPopup;

        [Tooltip("Fondo del equipo jugador. background1 Los Borbotones, background2 PCerdos.")]
        public Sprite BorbotonesBackground;
        public Sprite PcerdosBackground;

        [Tooltip("Equipos de vista en Edit Mode, para ver la pantalla sin Play.")]
        public TeamDefinition PreviewPlayer;
        public TeamDefinition PreviewRival;

        [Tooltip("Escena del combate.")]
        public string MatchScene = "MalandroMatch";

        private bool wired;

        private void OnEnable()
        {
            Wire();
            WirePlayerItemSlots();
            WirePlayerAmuletSlots();
            WireDeckClick();
            if (Application.isPlaying)
                RunMapState.EnsureBattleLoadout(ResolvePlayer());
            Refresh();
            if (Application.isPlaying && ItemPopup != null)
                ItemPopup.Hide();
            if (Application.isPlaying && AmuletPopup != null)
                AmuletPopup.Hide();
            if (Application.isPlaying && DeckPopup != null)
                DeckPopup.Hide();
        }

        private void WirePlayerItemSlots()
        {
            if (PlayerItems == null) return;
            for (int i = 0; i < PlayerItems.Length; i++)
            {
                if (PlayerItems[i] == null) continue;
                VersusItemSlotClick click = PlayerItems[i].GetComponent<VersusItemSlotClick>();
                if (click == null)
                    click = PlayerItems[i].gameObject.AddComponent<VersusItemSlotClick>();
                click.Screen = this;
                click.EnsureHit();
            }
        }

        public TeamDefinition CurrentPlayerTeam()
        {
            return ResolvePlayer();
        }

        public void OpenItemPopup()
        {
            if (AmuletPopup != null)
                AmuletPopup.Hide();
            if (DeckPopup != null)
                DeckPopup.Hide();
            if (ItemPopup != null)
                ItemPopup.Open();
        }

        public void OpenAmuletPopup()
        {
            if (ItemPopup != null)
                ItemPopup.Hide();
            if (DeckPopup != null)
                DeckPopup.Hide();
            if (AmuletPopup != null)
                AmuletPopup.Open();
        }

        public void OpenDeckPopup()
        {
            if (ItemPopup != null)
                ItemPopup.Hide();
            if (AmuletPopup != null)
                AmuletPopup.Hide();
            if (DeckPopup != null)
                DeckPopup.Open();
        }

        private void WireDeckClick()
        {
            if (DeckFrame == null) return;
            VersusDeckClick click = DeckFrame.GetComponent<VersusDeckClick>();
            if (click == null)
                click = DeckFrame.gameObject.AddComponent<VersusDeckClick>();
            click.Screen = this;
            click.Hit = DeckFrame;
            click.EnsureHit();
            UiHoverScale hover = DeckFrame.GetComponent<UiHoverScale>();
            if (hover == null)
            {
                hover = DeckFrame.gameObject.AddComponent<UiHoverScale>();
                hover.HoverScale = 1.1f;
            }
            if (hover.AlsoScale == null && DeckCard != null)
                hover.AlsoScale = DeckCard.transform;
        }

        private void WirePlayerAmuletSlots()
        {
            if (PlayerAmulets == null) return;
            for (int i = 0; i < PlayerAmulets.Length; i++)
            {
                if (PlayerAmulets[i] == null) continue;
                VersusItemSlotClick click = PlayerAmulets[i].GetComponent<VersusItemSlotClick>();
                if (click == null)
                    click = PlayerAmulets[i].gameObject.AddComponent<VersusItemSlotClick>();
                click.Screen = this;
                click.OpensAmulets = true;
                click.EnsureHit();
            }
        }

        public void Refresh()
        {
            TeamDefinition player = ResolvePlayer();
            TeamDefinition rival = ResolveRival();
            ShowSide(player, PlayerPhoto, PlayerBackground, PlayerName, PlayerNameCopy, PlayerItems, PlayerAmulets, true);
            ShowSide(rival, RivalPhoto, RivalBackground, RivalName, RivalNameCopy, RivalItems, RivalAmulets, false);
            ShowDeck();
        }

        /// <summary>Reaplica solo qué integrante va delante en cada foto.</summary>
        public void RefreshMemberOrder()
        {
            if (PlayerPhoto != null) PlayerPhoto.ApplyVersusOrder(ResolvePlayer());
            if (RivalPhoto != null) RivalPhoto.ApplyVersusOrder(ResolveRival());
        }

        public void PlayMatch()
        {
            if (!Application.isPlaying) return;
            if (string.IsNullOrEmpty(MatchScene)) return;
            EditorInspectorGuard.ReleaseSceneSelection();
            SceneManager.LoadScene(MatchScene);
        }

        private void Wire()
        {
            if (PlayButton == null) return;
            EnsurePlayReceivesClicks();
            if (wired) return;
            wired = true;
            PlayButton.onClick.RemoveListener(PlayMatch);
            PlayButton.onClick.AddListener(PlayMatch);
        }

        /// <summary>
        /// El Image de JUGAR puede estar apagado para ocultar deck_button.
        /// Un Graphic desactivado no recibe el click, y el Label venía sin raycast.
        /// </summary>
        private void EnsurePlayReceivesClicks()
        {
            if (!Application.isPlaying || PlayButton == null) return;
            Graphic target = PlayButton.targetGraphic;
            if (target != null && target.isActiveAndEnabled && target.raycastTarget)
                return;

            Graphic[] graphics = PlayButton.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic == null || graphic == target) continue;
                if (!graphic.gameObject.activeInHierarchy) continue;
                graphic.raycastTarget = true;
            }
        }

        private TeamDefinition ResolvePlayer()
        {
            if (!Application.isPlaying)
                return PreviewPlayer;
            TeamDefinition confirmed = TeamSelectionState.ConfirmedTeam();
            return confirmed != null ? confirmed : PreviewPlayer;
        }

        private TeamDefinition ResolveRival()
        {
            if (!Application.isPlaying)
                return PreviewRival;
            RunMapState.EnsureRestored();
            TeamDefinition rival = RunMapState.CombatRival();
            return rival != null ? rival : PreviewRival;
        }

        private void ShowSide(
            TeamDefinition team,
            TeamPhotoMaskView photo,
            Image background,
            Text nameText,
            LocalizedUiText nameCopy,
            VersusItemView[] items,
            VersusItemView[] amulets,
            bool playerSide)
        {
            if (photo != null)
                photo.ShowVersusTeam(team);

            if (background != null)
            {
                Sprite sprite = playerSide ? PlayerBackgroundFor(team) : background.sprite;
                if (playerSide)
                {
                    background.sprite = sprite;
                    background.enabled = sprite != null;
                }
                background.color = Color.white;
                background.raycastTarget = false;
                background.preserveAspect = true;
            }

            ApplyName(team, nameText, nameCopy);
            ShowItems(team, items, false, playerSide);
            ShowItems(team, amulets, true, playerSide);
        }

        private Sprite PlayerBackgroundFor(TeamDefinition team)
        {
            if (team == null) return null;
            if (IsTeam(team, "Los Borbotones") || IsTeam(team, "Los_Borbotones"))
                return BorbotonesBackground;
            if (IsTeam(team, "PCerdos"))
                return PcerdosBackground;
            return null;
        }

        private static bool IsTeam(TeamDefinition team, string id)
        {
            if (team == null || string.IsNullOrEmpty(id)) return false;
            if (string.Equals(team.name, id, System.StringComparison.OrdinalIgnoreCase))
                return true;
            return team.Name != null
                && string.Equals(team.Name.ResolveSpanishOrAny(), id, System.StringComparison.OrdinalIgnoreCase);
        }

        private static void ApplyName(TeamDefinition team, Text nameText, LocalizedUiText nameCopy)
        {
            if (team == null || team.Name == null) return;
            if (nameCopy == null && nameText != null)
                nameCopy = nameText.GetComponent<LocalizedUiText>();
            if (nameCopy != null)
            {
                if (nameCopy.Copy == null)
                    nameCopy.Copy = new LocalizedText4();
                nameCopy.Copy.English = team.Name.English;
                nameCopy.Copy.French = team.Name.French;
                nameCopy.Copy.Spanish = team.Name.Spanish;
                nameCopy.Copy.Portuguese = team.Name.Portuguese;
                nameCopy.Apply();
                return;
            }

            if (nameText != null)
                nameText.text = team.ResolvedDisplayName();
        }

        private void ShowItems(TeamDefinition team, VersusItemView[] views, bool amulets, bool playerSide)
        {
            if (views == null) return;
            ItemDefinition[] rivalLoadout = team != null && !amulets && !playerSide ? team.RivalLoadout() : null;
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] == null) continue;
                ItemDefinition item = null;
                ItemDefinition preview;
                if (!amulets && playerSide && ItemPopup != null && ItemPopup.TryPreviewItem(i, out preview))
                    item = preview;
                else if (amulets && playerSide && AmuletPopup != null && AmuletPopup.TryPreviewItem(i, out preview))
                    item = preview;
                else if (rivalLoadout != null)
                    item = i < rivalLoadout.Length ? rivalLoadout[i] : null;
                else if (team != null)
                    item = amulets ? team.GetAmuletSlot(i) : team.GetItemSlot(i);
                views[i].Show(item);
            }
        }

        private void ShowDeck()
        {
            if (DeckCard == null) return;
            Sprite back = ResolveDeckBack();
            DeckCard.sprite = back;
            DeckCard.enabled = back != null;
            DeckCard.color = Color.white;
            DeckCard.preserveAspect = true;
            DeckCard.raycastTarget = false;
            if (DeckFrame != null)
            {
                DeckFrame.color = Color.white;
                DeckFrame.raycastTarget = true;
                DeckFrame.preserveAspect = true;
            }
        }

        private static Sprite ResolveDeckBack()
        {
            DeckDefinition deck = DeckSelectionState.ConfirmedDeck();
            if (deck != null && deck.CardBack != null)
                return deck.CardBack;

            DeckArtCatalog catalog = Resources.Load<DeckArtCatalog>("Malandro/DeckArtCatalog");
            if (catalog != null)
            {
                string id = deck != null ? deck.DeckId : catalog.ActiveDeckId;
                Sprite fromCatalog = catalog.ResolveBack(id, null);
                if (fromCatalog != null) return fromCatalog;
            }

            CardArtLibrary faces = Resources.Load<CardArtLibrary>("Malandro/CardArtLibrary");
            return faces != null ? faces.GetBack() : null;
        }
    }
}
