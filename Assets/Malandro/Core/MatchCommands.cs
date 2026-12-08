using System;

namespace Malandro.Core
{
    public abstract class MatchCommand { }

    public sealed class PlaceHoldCommand : MatchCommand
    {
        public SeatId Seat;
        public Guid CardId;

        public PlaceHoldCommand(SeatId seat, Guid cardId)
        {
            Seat = seat;
            CardId = cardId;
        }
    }

    public sealed class PlayCardCommand : MatchCommand
    {
        public SeatId Seat;
        public Guid CardId;
        /// <summary>
        /// When the card has 2+ capture options, the human hold-to-choose path
        /// may commit an index immediately (MVP input). Null keeps AwaitingCaptureChoice.
        /// </summary>
        public int? CaptureOptionIndex;

        public PlayCardCommand(SeatId seat, Guid cardId, int? captureOptionIndex = null)
        {
            Seat = seat;
            CardId = cardId;
            CaptureOptionIndex = captureOptionIndex;
        }
    }

    public sealed class ChooseCaptureCommand : MatchCommand
    {
        public int OptionIndex;

        public ChooseCaptureCommand(int optionIndex)
        {
            OptionIndex = optionIndex;
        }
    }

    /// <summary>
    /// Poder de cartón: consume todo el montón del equipo y aplica daño. No termina el turno.
    /// </summary>
    public sealed class UseCartonPowerCommand : MatchCommand
    {
        public SeatId Seat;

        public UseCartonPowerCommand(SeatId seat)
        {
            Seat = seat;
        }
    }
}
