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
            get { return HpVisualCommitMath.ResolveDisplay(hpDisplayLocked, lockedHpUs, simulation.State.GetHp(TeamId.Us)) + HeldPoisonHp(TeamId.Us); }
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

        private void StopCombatMusic()
        {
            if (combatMusic != null) combatMusic.Stop();
        }

        /// <summary>F5: deja al jugador con 10 de vida para probar la música de vida baja.</summary>
        public bool DebugSetLowHealth()
        {
            return Application.isPlaying && ApplyDebugHealth(CombatMusicMath.DebugHealth);
        }

        private bool ApplyDebugHealth(int hp)
        {
            if (simulation == null || !CombatMusicMath.TrySetDebugHealth(simulation.State, hp)) return false;
            // También con un golpe pendiente, para que el HUD y la música respondan ya.
            lockedHpUs = simulation.State.GetHp(TeamId.Us);
            if (hpUsLabel != null) hpUsLabel.text = CombatMusicHp.ToString();
            RefreshItemSlotUseVisuals();
            TickCombatMusic(0f);
            return true;
        }

        private void EndCombatMusic()
        {
            StopCombatMusic();
            if (GameMusicPlayer.Instance != null) GameMusicPlayer.Instance.ResumeMusic();
        }
    }
}
