using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    public enum Suit { S, H, D, C }
    public enum TeamId { Us, Them }
    public enum SeatId { Player = 0, RivalA = 1, Partner = 2, RivalB = 3 }
    public enum CaptureKind { Equal, Sum }
    public enum MatchPhase { Dealing, AwaitingPlay, AwaitingCaptureChoice, RoundEndCount, RoundEndDamage, BetweenRounds, MatchOver }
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

        public Card(Suit suit, int rank) { Id = Guid.NewGuid(); Suit = suit; Rank = rank; }
        public string ShortName { get { return RankLabel(Rank) + SuitLabel(Suit); } }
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
                case Suit.S: return "♠";
                case Suit.H: return "♥";
                case Suit.D: return "♦";
                default: return "♣";
            }
        }
    }

    public sealed class HoldState { public Card Card; public bool Used; }

    public sealed class SeatState
    {
        public SeatId Id;
        public TeamId Team;
        public string DisplayName;
        public ControllerKind Controller;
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
        public int GetHp(TeamId team) { return Hp[(int)team]; }
        public List<Card> GetCarton(TeamId team) { return Carton[(int)team]; }
        public SeatState GetSeat(SeatId seat) { return Seats[(int)seat]; }
    }

    public sealed class MatchEvent
    {
        public string Kind;
        public string Message;
        public MatchEvent(string kind, string message) { Kind = kind; Message = message; }
    }

    public abstract class MatchCommand { }
    public sealed class PlaceHoldCommand : MatchCommand
    {
        public SeatId Seat; public Guid CardId;
        public PlaceHoldCommand(SeatId seat, Guid cardId) { Seat = seat; CardId = cardId; }
    }
    public sealed class PlayCardCommand : MatchCommand
    {
        public SeatId Seat; public Guid CardId;
        public PlayCardCommand(SeatId seat, Guid cardId) { Seat = seat; CardId = cardId; }
    }
    public sealed class ChooseCaptureCommand : MatchCommand
    {
        public int OptionIndex;
        public ChooseCaptureCommand(int optionIndex) { OptionIndex = optionIndex; }
    }

    public sealed class MatchSimulation
    {
        private static readonly int[] Ranks = { 1, 2, 3, 4, 5, 6, 7, 11, 12, 13 };
        private static readonly int[] Sequence = { 1, 2, 3, 4, 5, 6, 7, 11, 12, 13 };
        private readonly Random random;
        private readonly List<MatchEvent> events = new List<MatchEvent>();
        public MatchState State { get; private set; }

        public MatchSimulation(int? seed = null)
        {
            random = seed.HasValue ? new Random(seed.Value) : new Random();
            StartNewMatch();
        }

        public void StartNewMatch()
        {
            State = new MatchState();
            State.Seats[0] = NewSeat(SeatId.Player, TeamId.Us, "Jugador", ControllerKind.Human);
            State.Seats[1] = NewSeat(SeatId.RivalA, TeamId.Them, "Rival A", ControllerKind.Ai);
            State.Seats[2] = NewSeat(SeatId.Partner, TeamId.Us, "Compañero", ControllerKind.Ai);
            State.Seats[3] = NewSeat(SeatId.RivalB, TeamId.Them, "Rival B", ControllerKind.Ai);
            State.RoundFirstSeat = State.CurrentSeat = SeatId.Player;
            State.RoundNumber = 1;
            events.Clear();
            StartRound();
            State.Version++;
        }

        private static SeatState NewSeat(SeatId id, TeamId team, string name, ControllerKind controller)
        {
            return new SeatState { Id = id, Team = team, DisplayName = name, Controller = controller };
        }

        public List<MatchEvent> Apply(MatchCommand command)
        {
            events.Clear();
            if (State == null || State.MatchOver || command == null) return CopyEvents();
            PlaceHoldCommand hold = command as PlaceHoldCommand;
            PlayCardCommand play = command as PlayCardCommand;
            ChooseCaptureCommand choose = command as ChooseCaptureCommand;
            if (hold != null)
            {
                if (!PlaceHold(hold.Seat, hold.CardId)) Add("IllegalCommand", "No se puede poner esa carta en hold ahora.");
            }
            else if (play != null)
            {
                if (!PlayCard(play.Seat, play.CardId)) Add("IllegalCommand", "Esa carta no se puede jugar ahora.");
            }
            else if (choose != null)
            {
                if (!ChooseCapture(choose.OptionIndex)) Add("IllegalCommand", "Esa opción de captura ya no está disponible.");
            }
            State.Version++;
            return CopyEvents();
        }

        public bool CanPlaceHold(SeatId seat, Guid cardId)
        {
            if (State.MatchOver || State.Phase != MatchPhase.AwaitingPlay || State.CurrentSeat != seat) return false;
            SeatState player = State.GetSeat(seat);
            if (player.Hold.Used || player.Hold.Card != null || player.Hand.Count <= 1) return false;
            Card card = FindCard(player, cardId);
            return card != null && !card.InHold;
        }

        public bool CanPlay(SeatId seat, Guid cardId)
        {
            if (State.MatchOver || State.Phase != MatchPhase.AwaitingPlay || State.CurrentSeat != seat) return false;
            Card card = FindCard(State.GetSeat(seat), cardId);
            return card != null && (!card.InHold || card.HoldReady);
        }

        public List<CaptureOption> GetCaptureOptions(Card card, TeamId team)
        {
            List<CaptureOption> options = new List<CaptureOption>();
            if (card == null) return options;
            for (int i = 0; i < State.Table.Count; i++)
            {
                Card target = State.Table[i];
                if (target.Rank != card.Rank) continue;
                bool knockdown = State.LastUncapturedCard != null
                    && State.LastUncapturedCard.Rank == target.Rank
                    && State.LastUncapturedCard.Suit == target.Suit
                    && State.LastUncapturedTeam.HasValue
                    && State.LastUncapturedTeam.Value != team;
                options.Add(new CaptureOption { Kind = CaptureKind.Equal, TableCards = new List<Card> { target }, IsKnockdown = knockdown });
            }
            if (card.Rank <= 7)
            {
                for (int aIndex = 0; aIndex < State.Table.Count; aIndex++)
                {
                    Card a = State.Table[aIndex];
                    if (a.Rank > 7) continue;
                    for (int bIndex = aIndex + 1; bIndex < State.Table.Count; bIndex++)
                    {
                        Card b = State.Table[bIndex];
                        if (b.Rank <= 7 && a.Rank + b.Rank == card.Rank)
                            options.Add(new CaptureOption { Kind = CaptureKind.Sum, TableCards = new List<Card> { a, b } });
                    }
                }
            }
            return options;
        }

        private bool PlaceHold(SeatId seat, Guid cardId)
        {
            if (!CanPlaceHold(seat, cardId)) return false;
            SeatState player = State.GetSeat(seat);
            Card card = FindCard(player, cardId);
            card.InHold = true;
            card.HoldReady = false;
            card.PlayedFromHold = false;
            player.Hold.Card = card;
            player.Hold.Used = true;
            Add("HoldPlaced", player.DisplayName + " apartó " + card.ShortName + " en hold.");
            return true;
        }

        private bool PlayCard(SeatId seat, Guid cardId)
        {
            if (!CanPlay(seat, cardId)) return false;
            SeatState player = State.GetSeat(seat);
            Card played = FindCard(player, cardId);
            bool fromHold = played.InHold;
            player.Hand.Remove(played);
            played.PlayedFromHold = fromHold;
            if (fromHold)
            {
                played.InHold = false;
                played.HoldReady = false;
                player.Hold.Card = null;
            }
            else if (player.Hold.Card != null) player.Hold.Card.HoldReady = true;

            Add("CardPlayed", player.DisplayName + " juega " + played.ShortName + (fromHold ? " desde hold." : "."));
            List<CaptureOption> options = GetCaptureOptions(played, player.Team);
            if (options.Count == 0)
            {
                State.Table.Add(played);
                State.LastUncapturedCard = played;
                State.LastUncapturedTeam = player.Team;
                Add("CardWentToTable", played.ShortName + " queda en la mesa.");
                FinishResolvedPlay();
                return true;
            }
            if (player.Controller == ControllerKind.Human && options.Count > 1)
            {
                State.PendingPlayedCard = played;
                State.PendingOptions = options;
                State.Phase = MatchPhase.AwaitingCaptureChoice;
                Add("CaptureChoice", "Elige qué cartas recoger con " + played.ShortName + ".");
                return true;
            }
            ExecuteCapture(played, options[PreferredCaptureIndex(options)], player.Team);
            FinishResolvedPlay();
            return true;
        }

        private bool ChooseCapture(int optionIndex)
        {
            if (State.Phase != MatchPhase.AwaitingCaptureChoice || State.CurrentSeat != SeatId.Player
                || State.PendingPlayedCard == null || optionIndex < 0 || optionIndex >= State.PendingOptions.Count) return false;
            Card played = State.PendingPlayedCard;
            CaptureOption option = State.PendingOptions[optionIndex];
            State.PendingPlayedCard = null;
            State.PendingOptions.Clear();
            State.Phase = MatchPhase.AwaitingPlay;
            ExecuteCapture(played, option, TeamId.Us);
            FinishResolvedPlay();
            return true;
        }

        private static int PreferredCaptureIndex(List<CaptureOption> options)
        {
            for (int i = 0; i < options.Count; i++) if (options[i].IsKnockdown) return i;
            return 0;
        }

        private void ExecuteCapture(Card played, CaptureOption option, TeamId team)
        {
            TeamId other = Opposite(team);
            List<Card> taken = new List<Card>();
            for (int i = 0; i < option.TableCards.Count; i++)
                if (State.Table.Remove(option.TableCards[i])) taken.Add(option.TableCards[i]);

            int rank = played.Rank;
            while (true)
            {
                int index = Array.IndexOf(Sequence, rank);
                if (index < 0 || index >= Sequence.Length - 1) break;
                int nextRank = Sequence[index + 1];
                Card chain = null;
                for (int i = State.Table.Count - 1; i >= 0; i--)
                {
                    if (State.Table[i].Rank == nextRank) { chain = State.Table[i]; State.Table.RemoveAt(i); break; }
                }
                if (chain == null) break;
                taken.Add(chain);
                rank = nextRank;
                Add("ChainTook", "Arrastre: recoge " + chain.ShortName + ".");
            }

            State.LastUncapturedCard = null;
            State.LastUncapturedTeam = null;
            bool sweep = State.Table.Count == 0;
            if (option.IsKnockdown) ApplyDamage(other, played.PlayedFromHold ? 4 : 2, played.PlayedFromHold ? "supercaída" : "caída");
            if (sweep) ApplyDamage(other, 2, "limpia");
            for (int i = 0; i < taken.Count; i++) State.GetCarton(team).Add(taken[i]);
            State.GetCarton(team).Add(played);

            string kind = option.IsKnockdown ? "Caída" : option.Kind == CaptureKind.Equal ? "Igual" : "Suma";
            string details = option.IsKnockdown ? " ¡Caída!" : "";
            if (sweep) details += " ¡Limpia!";
            Add("CaptureStarted", kind + ": " + TeamName(team) + " recoge " + (taken.Count + 1) + " cartas." + details);
            if (State.GetHp(other) <= 0) EndMatch(team == TeamId.Us ? MatchResult.Victory : MatchResult.Defeat);
        }

        private void ApplyDamage(TeamId target, int amount, string reason)
        {
            int applied = Math.Min(amount, State.Hp[(int)target]);
            if (applied <= 0) return;
            State.Hp[(int)target] -= applied;
            Add("DamageDealt", TeamName(target) + " pierde " + applied + " de vida por " + reason + ".");
            Add("HpChanged", TeamName(target) + ": " + State.GetHp(target) + " HP.");
        }

        private void FinishResolvedPlay()
        {
            if (State.MatchOver) return;
            State.Phase = MatchPhase.AwaitingPlay;
            if (AllHandsEmpty())
            {
                if (State.Deck.Count > 0) StartDeal(); else EndRound();
                return;
            }
            int next = ((int)State.CurrentSeat + 1) % 4;
            for (int step = 0; step < 4; step++)
            {
                if (State.Seats[next].Hand.Count > 0) { State.CurrentSeat = (SeatId)next; return; }
                next = (next + 1) % 4;
            }
            if (State.Deck.Count > 0) StartDeal(); else EndRound();
        }

        private bool AllHandsEmpty()
        {
            for (int i = 0; i < State.Seats.Length; i++) if (State.Seats[i].Hand.Count > 0) return false;
            return true;
        }

        private void StartDeal()
        {
            State.HandIndex++;
            for (int i = 0; i < State.Seats.Length; i++)
            {
                State.Seats[i].Hold = new HoldState();
                for (int j = 0; j < State.Seats[i].Hand.Count; j++)
                {
                    State.Seats[i].Hand[j].InHold = false;
                    State.Seats[i].Hand[j].HoldReady = false;
                    State.Seats[i].Hand[j].PlayedFromHold = false;
                }
            }
            DealFiveEach();
            State.LastUncapturedCard = null;
            State.LastUncapturedTeam = null;
            State.CurrentSeat = State.RoundFirstSeat;
            State.Phase = MatchPhase.AwaitingPlay;
            Add("DealOccurred", "Reparto " + (State.HandIndex + 1) + ": 5 cartas para cada asiento.");
        }

        private void EndRound()
        {
            State.Phase = MatchPhase.RoundEndCount;
            int cartonUs = State.GetCarton(TeamId.Us).Count;
            int cartonThem = State.GetCarton(TeamId.Them).Count;
            int damageToThem = DamageFromCarton(cartonUs);
            int damageToUs = DamageFromCarton(cartonThem);
            Add("RoundEnded", "Fin de ronda. Cartón: nosotros " + cartonUs + ", rivales " + cartonThem + ".");
            State.Phase = MatchPhase.RoundEndDamage;
            ApplyDamage(TeamId.Them, damageToThem, "cartón");
            ApplyDamage(TeamId.Us, damageToUs, "cartón");

            if (State.GetHp(TeamId.Us) <= 0 && State.GetHp(TeamId.Them) <= 0) { EndMatch(MatchResult.Defeat); return; }
            if (State.GetHp(TeamId.Them) <= 0) { EndMatch(MatchResult.Victory); return; }
            if (State.GetHp(TeamId.Us) <= 0) { EndMatch(MatchResult.Defeat); return; }

            State.GetCarton(TeamId.Us).Clear();
            State.GetCarton(TeamId.Them).Clear();
            State.Table.Clear();
            State.LastUncapturedCard = null;
            State.LastUncapturedTeam = null;
            State.RoundFirstSeat = (SeatId)(((int)State.RoundFirstSeat + 1) % 4);
            State.RoundNumber++;
            State.Phase = MatchPhase.BetweenRounds;
            StartRound();
        }

        public static int DamageFromCarton(int count)
        {
            if (count < 20) return 0;
            return 6 + ((count - 20) / 2) * 2;
        }

        private void StartRound()
        {
            State.Phase = MatchPhase.Dealing;
            State.Deck.Clear();
            State.Table.Clear();
            State.LastUncapturedCard = null;
            State.LastUncapturedTeam = null;
            for (int suit = 0; suit < 4; suit++)
                for (int i = 0; i < Ranks.Length; i++) State.Deck.Add(new Card((Suit)suit, Ranks[i]));
            for (int i = State.Deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Card temp = State.Deck[i]; State.Deck[i] = State.Deck[j]; State.Deck[j] = temp;
            }
            for (int i = 0; i < State.Seats.Length; i++)
            {
                State.Seats[i].Hand.Clear();
                State.Seats[i].Hold = new HoldState();
            }
            State.HandIndex = 0;
            DealFiveEach();
            State.CurrentSeat = State.RoundFirstSeat;
            State.Phase = MatchPhase.AwaitingPlay;
            Add("DealOccurred", "Nueva ronda. Reparto 1: 5 cartas para cada asiento.");
        }

        private void DealFiveEach()
        {
            for (int card = 0; card < 5; card++)
                for (int seat = 0; seat < State.Seats.Length; seat++)
                {
                    if (State.Deck.Count == 0) return;
                    State.Seats[seat].Hand.Add(State.Deck[0]);
                    State.Deck.RemoveAt(0);
                }
        }

        private void EndMatch(MatchResult result)
        {
            State.Result = result;
            State.MatchOver = true;
            State.Phase = MatchPhase.MatchOver;
            Add("MatchEnded", result == MatchResult.Victory ? "¡Victoria! Los rivales se quedaron sin vida." : "Derrota. Tu equipo se quedó sin vida.");
        }

        private static TeamId Opposite(TeamId team) { return team == TeamId.Us ? TeamId.Them : TeamId.Us; }
        private static string TeamName(TeamId team) { return team == TeamId.Us ? "Nosotros" : "Rivales"; }

        private static Card FindCard(SeatState seat, Guid id)
        {
            for (int i = 0; i < seat.Hand.Count; i++) if (seat.Hand[i].Id == id) return seat.Hand[i];
            return null;
        }

        private void Add(string kind, string message) { events.Add(new MatchEvent(kind, message)); }
        private List<MatchEvent> CopyEvents() { return new List<MatchEvent>(events); }
    }
}
