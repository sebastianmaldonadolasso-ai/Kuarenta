using Malandro.Core;
using Malandro.Flow;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>Música de combate. Al salir vuelve la música que sonaba antes.</summary>
    public sealed partial class MalandroMatchView
    {
        private CombatMusicPlayer combatMusic;

        /// <summary>La misma vida que muestra el HUD, para que el cambio llegue con el golpe.</summary>
        private int CombatMusicHp
        {
            get { return HpVisualCommitMath.ResolveDisplay(hpDisplayLocked, lockedHpUs, simulation.State.GetHp(TeamId.Us)); }
        }

        private void StartCombatMusic()
        {
            if (GameMusicPlayer.Instance != null) GameMusicPlayer.Instance.SuspendMusic();
            combatMusic = CombatMusicPlayer.Create(transform,
                Resources.Load<CombatMusicSettings>(CombatMusicSettings.ResourcePath), CombatMusicHp);
        }

        private void TickCombatMusic(float deltaTime)
        {
            if (combatMusic == null || simulation == null || simulation.State == null) return;
            combatMusic.SetHealth(CombatMusicHp);
            combatMusic.Tick(deltaTime);
        }

        private void FadeOutCombatMusic()
        {
            if (combatMusic != null) combatMusic.FadeOut();
        }

        private void EndCombatMusic()
        {
            if (GameMusicPlayer.Instance != null) GameMusicPlayer.Instance.ResumeMusic();
        }
    }
}
