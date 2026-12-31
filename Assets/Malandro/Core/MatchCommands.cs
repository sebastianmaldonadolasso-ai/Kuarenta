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

    /// <summary>
    /// Activa un ítem equipado. Valores X/Y vienen de la ficha (no del id del asset).
    /// No termina el turno. El cooldown corre desde el uso, en paralelo con el efecto.
    /// </summary>
    public sealed class UseItemCommand : MatchCommand
    {
        public TeamId Team;
        public int SlotIndex;
        public ItemEffectKind EffectKind;
        public int DurationTurns;
        public int ExtraCaidaDamage;
        public int CaidaMultiplier;
        public bool HasCooldown;
        public ItemCooldownKind CooldownKind;
        public int CooldownCount;
        public ItemEffectDurationUnit DurationUnit;
        public int HealHp;
        public int CartonCardsRequired;
        public int CartonStrikeDamage;
        public SeatId ActivatingSeat;
        public bool HasActivatingSeat;
        /// <summary>Mesa boca abajo del jugador: cartas mínimas en la mesa.</summary>
        public int MinTableCards = 1;
        /// <summary>Bloqueo de cartas: cuántas cartas de la mano se bloquean.</summary>
        public int CardBlockCount = CardBlockMath.DefaultCount;
        /// <summary>Estado que aplica o limpia el ítem.</summary>
        public TeamStatusKind Status = TeamStatusKind.None;
        /// <summary>Poison: vida que quita cada unidad aplicada por carta lanzada.</summary>
        public int PoisonDamagePerTurn = TeamStatusMath.DefaultPoisonDamagePerTurn;
        /// <summary>Poison: unidades que suma esta fuente.</summary>
        public int PoisonAmount = TeamStatusMath.DefaultPoisonAmount;
        /// <summary>Poison: rondas que dura una vez aplicado. 1 = hasta el final de la ronda actual.</summary>
        public int PoisonDurationRounds = TeamStatusMath.DefaultPoisonDurationRounds;
        /// <summary>Limpiar estado: vida que recupera el equipo si no tiene ese estado. 0 = nada.</summary>
        public int CleanseFallbackHealHp;

        public UseItemCommand(
            TeamId team,
            int slotIndex,
            ItemEffectKind effectKind,
            int durationTurns,
            int extraCaidaDamage,
            bool hasCooldown,
            ItemCooldownKind cooldownKind,
            int cooldownCount,
            int caidaMultiplier = 0,
            ItemEffectDurationUnit durationUnit = ItemEffectDurationUnit.Turns,
            int healHp = ItemEffectMath.DefaultHealHp,
            int cartonCardsRequired = ItemEffectMath.DefaultCartonCardsRequired,
            int cartonStrikeDamage = ItemEffectMath.DefaultCartonStrikeDamage)
        {
            Team = team;
            SlotIndex = slotIndex;
            EffectKind = effectKind;
            DurationTurns = durationTurns;
            ExtraCaidaDamage = extraCaidaDamage;
            CaidaMultiplier = caidaMultiplier;
            HasCooldown = hasCooldown;
            CooldownKind = cooldownKind;
            CooldownCount = cooldownCount;
            DurationUnit = durationUnit;
            HealHp = healHp;
            CartonCardsRequired = cartonCardsRequired;
            CartonStrikeDamage = cartonStrikeDamage;
        }

        public UseItemCommand WithActivatingSeat(SeatId seat)
        {
            ActivatingSeat = seat;
            HasActivatingSeat = true;
            return this;
        }

        public UseItemCommand WithCardBlockCount(int count)
        {
            CardBlockCount = count;
            return this;
        }

        public UseItemCommand WithMinTableCards(int count)
        {
            MinTableCards = count;
            return this;
        }

        public UseItemCommand WithCleanseFallbackHeal(int heal)
        {
            CleanseFallbackHealHp = ItemEffectMath.ClampCleanseFallbackHealHp(heal);
            return this;
        }

        public UseItemCommand WithPoisonDuration(int rounds)
        {
            PoisonDurationRounds = TeamStatusMath.ClampPoisonDurationRounds(rounds);
            return this;
        }

        public UseItemCommand WithStatus(TeamStatusKind status, int poisonDamagePerTurn, int poisonAmount)
        {
            Status = TeamStatusMath.Clamp(status);
            PoisonDamagePerTurn = TeamStatusMath.ClampPoisonDamagePerTurn(poisonDamagePerTurn);
            PoisonAmount = TeamStatusMath.ClampPoisonAmount(poisonAmount);
            return this;
        }
    }

    /// <summary>Elige la carta de la mesa para Licor de Guaranda. No gasta el uso.</summary>
    public sealed class ChooseItemTableCardCommand : MatchCommand
    {
        public Guid CardId;

        public ChooseItemTableCardCommand(Guid cardId)
        {
            CardId = cardId;
        }
    }

    /// <summary>Elige la carta de la mano del activador y confirma el intercambio.</summary>
    public sealed class ChooseItemHandCardCommand : MatchCommand
    {
        public Guid CardId;

        public ChooseItemHandCardCommand(Guid cardId)
        {
            CardId = cardId;
        }
    }

    /// <summary>Elige el asiento revelado por un ítem de interacción con cartas. No puede ser el jugador local.</summary>
    public sealed class ChooseItemTargetCommand : MatchCommand
    {
        public SeatId Seat;

        public ChooseItemTargetCommand(SeatId seat)
        {
            Seat = seat;
        }
    }

    /// <summary>Cancela la elección de asiento de un ítem de cartas. No gasta el uso.</summary>
    public sealed class CancelItemTargetCommand : MatchCommand
    {
    }
}
