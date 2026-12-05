using Malandro.App;
using Malandro.Core;

namespace Malandro.Presentation
{
    /// <summary>
    /// Decides which match input mode is active (MVP subset of 01-input-and-controls.md).
    /// </summary>
    public static class InputGate
    {
        public static MatchInputMode Evaluate(MatchState state, bool paused, bool resolving)
        {
            if (paused) return MatchInputMode.Paused;
            if (state == null) return MatchInputMode.Watching;
            if (state.MatchOver || state.Phase == MatchPhase.MatchOver) return MatchInputMode.Results;
            if (state.Phase == MatchPhase.RoundEndCount || state.Phase == MatchPhase.RoundEndDamage
                || state.Phase == MatchPhase.BetweenRounds || state.Phase == MatchPhase.Dealing)
                return MatchInputMode.RoundEnd;
            if (resolving || state.Phase == MatchPhase.Resolving) return MatchInputMode.Resolving;
            if (state.Phase == MatchPhase.AwaitingCaptureChoice) return MatchInputMode.ChooseCapture;
            if (state.Phase == MatchPhase.AwaitingPlay && state.CurrentSeat == SeatId.Player
                && state.GetSeat(SeatId.Player).Controller == ControllerKind.Human)
                return MatchInputMode.HumanTurn;
            return MatchInputMode.Watching;
        }

        public static bool AllowsCardPlay(MatchInputMode mode)
        {
            return mode == MatchInputMode.HumanTurn;
        }

        public static bool AllowsHold(MatchInputMode mode)
        {
            return mode == MatchInputMode.HumanTurn;
        }

        public static bool BlocksAi(MatchInputMode mode)
        {
            return mode == MatchInputMode.Paused || mode == MatchInputMode.Results;
        }
    }
}
