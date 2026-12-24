using Malandro.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Pantalla de resultados. Los textos y botones viven en la escena.
    /// El código solo muestra el mensaje y los botones que corresponden.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class ResultsScreen : MonoBehaviour
    {
        public GameObject WinMessage;
        public GameObject LoseMessage;
        public GameObject ContinueButton;
        public GameObject RestartButton;
        public Button MenuButton;
        public ResultsWinReward WinReward;

        [Tooltip("Mapa de la run.")]
        public string MapScene = "Mapa";

        [Tooltip("Menú al que vuelve Volver al menú.")]
        public string MenuScene = "MenuPrincipal";

        private bool wired;

        private void OnEnable()
        {
            Wire();
            Refresh();
        }

        public void Refresh()
        {
            if (!Application.isPlaying)
            {
                SetActive(WinMessage, true);
                SetActive(LoseMessage, true);
                SetActive(ContinueButton, true);
                SetActive(RestartButton, true);
                if (WinReward != null && WinReward.Root != null)
                    SetActive(WinReward.Root, true);
                return;
            }

            bool won = MatchResultState.Current() == MatchResult.Victory;
            SetActive(WinMessage, won);
            SetActive(LoseMessage, !won);
            SetActive(RestartButton, !won);

            if (WinReward != null)
            {
                WinReward.Screen = this;
                if (won)
                    WinReward.ShowForWin();
                else
                {
                    if (RunMapState.IsMatchRewardPending())
                        RunMapState.ResolveMatchReward();
                    WinReward.Hide();
                }
            }

            bool rewardBlocks = won && WinReward != null && WinReward.BlocksContinue;
            SetActive(ContinueButton, won && !rewardBlocks);
        }

        public void ContinueRun()
        {
            if (!Application.isPlaying) return;
            if (WinReward != null && WinReward.BlocksContinue) return;
            Load(MapScene);
        }

        public void RestartRun()
        {
            if (!Application.isPlaying) return;
            RunMapState.RequestNewRun();
            Load(MapScene);
        }

        public void BackToMenu()
        {
            if (!Application.isPlaying) return;
            Load(MenuScene);
        }

        private void Wire()
        {
            if (wired) return;
            wired = true;
            WireButton(ContinueButton, ContinueRun);
            WireButton(RestartButton, RestartRun);
            if (MenuButton != null)
            {
                MenuButton.onClick.RemoveListener(BackToMenu);
                MenuButton.onClick.AddListener(BackToMenu);
            }
        }

        private static void WireButton(GameObject go, UnityEngine.Events.UnityAction action)
        {
            if (go == null) return;
            Button button = go.GetComponent<Button>();
            if (button == null) return;
            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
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
