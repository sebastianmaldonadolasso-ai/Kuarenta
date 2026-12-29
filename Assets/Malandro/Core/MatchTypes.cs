using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    public enum Suit { S, H, D, C }
    public enum TeamId { Us, Them }
    public enum SeatId { Player = 0, RivalA = 1, Partner = 2, RivalB = 3 }
    public enum CaptureKind { Equal, Sum }
    public enum MatchPhase
    {
        Dealing,
        AwaitingPlay,
        AwaitingCaptureChoice,
        Resolving,
        RoundEndCount,
        RoundEndDamage,
        BetweenRounds,
        MatchOver
    }
    public enum MatchResult { None, Victory, Defeat }
    public enum ControllerKind { Human, Ai }

    [Serializable]
    public sealed class Card
    {
        public Guid Id { get; private set; }
        public Suit Suit { get; private set; }
        public int Rank { get; private set; }
        public bool InHold { get; set; }
        public bool HoldReady { get; set; }
        public bool PlayedFromHold { get; set; }
        public int? GridIndex { get; set; }

        public Card(Suit suit, int rank)
        {
            Id = Guid.NewGuid();
            Suit = suit;
            Rank = rank;
        }

        public string ShortName
        {
            get { return RankLabel(Rank) + SuitLabel(Suit); }
        }

        public static string RankLabel(int rank)
        {
            if (rank == 1) return "A";
            if (rank == 11) return "J";
            if (rank == 12) return "Q";
            if (rank == 13) return "K";
            return rank.ToString();
        }

        public static string SuitLabel(Suit suit)
        {
            switch (suit)
            {
                case Suit.S: return "S";
                case Suit.H: return "H";
                case Suit.D: return "D";
                default: return "C";
            }
        }
    }

    public sealed class HoldState
    {
        public Card Card;
        public bool Used;
    }

    public sealed class SeatState
    {
        public SeatId Id;
        public TeamId Team;
        public string DisplayName;
        public ControllerKind Controller;
        /// <summary>Si true, este asiento puede activar el poder de cartón (SuperCaída de ficha).</summary>
        public bool SuperCaida;
        public List<Card> Hand = new List<Card>();
        public HoldState Hold = new HoldState();
    }

    public sealed class CaptureOption
    {
        public CaptureKind Kind;
        public List<Card> TableCards = new List<Card>();
        public bool IsKnockdown;
    }

    public sealed class MatchState
    {
        public int Version;
        public MatchPhase Phase;
        public MatchResult Result;
        public int MaxHp = 40;
        public int[] Hp = { 40, 40 };
        public int[] Limpias = { 0, 0 };
        public int[] Caidas = { 0, 0 };
        public int[] SuperCaidas = { 0, 0 };
        public int[] CartonCollected = { 0, 0 };
        public int[] SuperPoderes = { 0, 0 };
        public List<Card> Deck = new List<Card>();
        public List<Card> Table = new List<Card>();
        public List<Card>[] Carton = { new List<Card>(), new List<Card>() };
        public SeatState[] Seats = new SeatState[4];
        public SeatId CurrentSeat;
        public SeatId RoundFirstSeat;
        public Card LastUncapturedCard;
        public TeamId? LastUncapturedTeam;
        public int HandIndex;
        public int RoundNumber = 1;
        public bool MatchOver;
        public Card PendingPlayedCard;
        public List<CaptureOption> PendingOptions = new List<CaptureOption>();

        /// <summary>
        /// Mazo activo del jugador (GM run deck). Default Aurora/<c>starter</c>.
        /// Acepta alias de arte <c>aurora</c>.
        /// </summary>
        public string ActiveDeckId = DeckRules.StarterDeckId;

        public int GetHp(TeamId team) { return Hp[(int)team]; }
        public List<Card> GetCarton(TeamId team) { return Carton[(int)team]; }
        public SeatState GetSeat(SeatId seat) { return Seats[(int)seat]; }
    }

    public sealed class MatchEvent
    {
        public string Kind;
        public string Message;

        public MatchEvent(string kind, string message)
        {
            Kind = kind;
            Message = message;
        }
    }
}
