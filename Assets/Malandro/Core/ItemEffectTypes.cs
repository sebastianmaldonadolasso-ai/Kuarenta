namespace Malandro.Core
{
    /// <summary>
    /// Tipo de efecto de combate del ítem. CaidaBonus = +Y daño de caída
    /// del equipo activador (jugador+compañero o rivales) durante X turnos.
    /// </summary>
    // Un efecto nuevo sobre un personaje individual se registra en
    // MatchSimulation.RegisterBuiltInSeatEffects para que Chanchito lo cubra.
    public enum ItemEffectKind
    {
        None = 0,
        CaidaBonus = 1,
        /// <summary>Revela mano y hold de otro asiento. El jugador elige el objetivo.</summary>
        CardReveal = 2,
        /// <summary>Intercambia una carta de la mesa con una carta de la mano de quien activa.</summary>
        CardSwap = 3,
        /// <summary>Descarta la mano de quien activa, incluido el hold, y roba la misma cantidad.</summary>
        HandRefresh = 4,
        /// <summary>Recupera HP del equipo que activa. Los personajes no tienen vidas aparte.</summary>
        HpRecover = 5,
        /// <summary>Gasta cartas del cartón del equipo activador y daña al rival.</summary>
        CartonStrike = 6,
        /// <summary>
        /// Amuleto: caída del jugador arma un doble en la siguiente caída del compañero.
        /// </summary>
        PartnerCaidaDouble = 7,
        /// <summary>
        /// Amuleto: caída o supercaída con 2, 4 o 6 usa ese rango como daño base.
        /// </summary>
        EvenCaidaRankBase = 8,
        /// <summary>
        /// Amuleto: recoger 3 cartas o más en una jugada recupera 3 de vida, sin pasar de 40.
        /// </summary>
        CaptureThreeHeal = 9,
        /// <summary>
        /// Amuleto: en la primera mano de cada ronda, el primer asiento del equipo
        /// recibe un sesgo hacia rangos que esa mano todavía no tiene.
        /// </summary>
        FirstHandRankBias = 10,
        /// <summary>
        /// Amuleto: caída o supercaída sobre un 7 suma 7 de daño, antes del arrastre.
        /// </summary>
        RankSevenKnockdownBonus = 11,
        /// <summary>
        /// Amuleto: la primera caída o supercaída de cada ronda contra el portador no hace daño de caída.
        /// </summary>
        FirstIncomingKnockdownBlock = 12,
        /// <summary>
        /// Amuleto: en cada mano, el compañero puede recibir un valor que ya tiene el primer asiento.
        /// </summary>
        PartnerRankEcho = 13,
        /// <summary>Las cartas que hay en la mesa quedan boca abajo para el equipo contrario hasta que se capturan.</summary>
        TableFaceDown = 14,
        /// <summary>El equipo contrario no puede usar sus ítems equipados durante su siguiente turno.</summary>
        ItemBlock = 15,
        /// <summary>Bloquea cartas al azar de una mano contraria durante su siguiente turno.</summary>
        CardBlock = 16,
        /// <summary>Amuleto: un ítem usado sobre un rival afecta también al compañero de ese rival.</summary>
        ItemSpreadToPartner = 17,
        /// <summary>Al activarse, una caída o supercaída del equipo aplica el Estado elegido al rival.</summary>
        StatusOnCaida = 18,
        /// <summary>Quita del propio equipo el Estado elegido.</summary>
        StatusCleanse = 19
    }

    /// <summary>Unidad de la duración del efecto.</summary>
    public enum ItemEffectDurationUnit
    {
        Turns = 0,
        Hands = 1
    }

    /// <summary>Clamps y textos del bloque de efecto (Inspector / runtime).</summary>
    public static class ItemEffectMath
    {
        public const int MinDurationTurns = 1;
        public const int MaxDurationTurns = 99;
        public const int DefaultDurationTurns = 1;
        public const int MinExtraCaidaDamage = 0;
        public const int MaxExtraCaidaDamage = 99;
        public const int DefaultExtraCaidaDamage = 3;
        public const int MinCaidaMultiplier = 0;
        public const int MaxCaidaMultiplier = 99;
        public const int DefaultCaidaMultiplier = 0;
        /// <summary>0, 1 o vacío no multiplican. 2 o más sí.</summary>
        public const int InactiveCaidaMultiplierMax = 1;
        public const int MinHealHp = 1;
        public const int MaxHealHp = 40;
        public const int DefaultHealHp = 4;
        public const int DefaultCleanseFallbackHealHp = 2;
        public const int MinCartonCardsRequired = 1;
        public const int MaxCartonCardsRequired = 40;
        public const int DefaultCartonCardsRequired = 5;
        public const int MinCartonStrikeDamage = 0;
        public const int MaxCartonStrikeDamage = 99;
        public const int DefaultCartonStrikeDamage = 3;

        public static ItemEffectKind ClampKind(ItemEffectKind kind)
        {
            int i = (int)kind;
            if (i < (int)ItemEffectKind.None) return ItemEffectKind.None;
            if (i > (int)ItemEffectKind.StatusCleanse) return ItemEffectKind.StatusCleanse;
            return kind;
        }

        public static ItemEffectDurationUnit ClampDurationUnit(ItemEffectDurationUnit unit)
        {
            int i = (int)unit;
            if (i < (int)ItemEffectDurationUnit.Turns) return ItemEffectDurationUnit.Turns;
            if (i > (int)ItemEffectDurationUnit.Hands) return ItemEffectDurationUnit.Hands;
            return unit;
        }

        public static int ClampDurationTurns(int turns)
        {
            if (turns < MinDurationTurns) return MinDurationTurns;
            if (turns > MaxDurationTurns) return MaxDurationTurns;
            return turns;
        }

        public static int ClampExtraCaidaDamage(int damage)
        {
            if (damage < MinExtraCaidaDamage) return MinExtraCaidaDamage;
            if (damage > MaxExtraCaidaDamage) return MaxExtraCaidaDamage;
            return damage;
        }

        public static int ClampCaidaMultiplier(int multiplier)
        {
            if (multiplier < MinCaidaMultiplier) return MinCaidaMultiplier;
            if (multiplier > MaxCaidaMultiplier) return MaxCaidaMultiplier;
            return multiplier;
        }

        public static bool IsCaidaMultiplierActive(int multiplier)
        {
            return ClampCaidaMultiplier(multiplier) > InactiveCaidaMultiplierMax;
        }

        /// <summary>0 = sin curación: el ítem solo limpia.</summary>
        public static int ClampCleanseFallbackHealHp(int heal)
        {
            if (heal < 0) return 0;
            return heal > MaxHealHp ? MaxHealHp : heal;
        }

        public static int ClampHealHp(int heal)
        {
            if (heal < MinHealHp) return MinHealHp;
            if (heal > MaxHealHp) return MaxHealHp;
            return heal;
        }

        public static int ClampCartonCardsRequired(int cards)
        {
            if (cards < MinCartonCardsRequired) return MinCartonCardsRequired;
            if (cards > MaxCartonCardsRequired) return MaxCartonCardsRequired;
            return cards;
        }

        public static int ClampCartonStrikeDamage(int damage)
        {
            if (damage < MinCartonStrikeDamage) return MinCartonStrikeDamage;
            if (damage > MaxCartonStrikeDamage) return MaxCartonStrikeDamage;
            return damage;
        }

        public static string KindDisplaySpanish(ItemEffectKind kind)
        {
            switch (ClampKind(kind))
            {
                case ItemEffectKind.CaidaBonus:
                    return "Bono de daño en caída";
                case ItemEffectKind.CardReveal:
                    return "Interacción con cartas";
                case ItemEffectKind.CardSwap:
                    return "Intercambio con la mesa";
                case ItemEffectKind.HandRefresh:
                    return "Renovar la mano";
                case ItemEffectKind.HpRecover:
                    return "Recuperación HP";
                case ItemEffectKind.CartonStrike:
                    return "Cartón y daño";
                case ItemEffectKind.PartnerCaidaDouble:
                    return "Doble caída del compañero";
                case ItemEffectKind.EvenCaidaRankBase:
                    return "Daño base 2, 4 o 6";
                case ItemEffectKind.CaptureThreeHeal:
                    return "Cura al recoger 3";
                case ItemEffectKind.FirstHandRankBias:
                    return "Sesgo de rangos en la primera mano";
                case ItemEffectKind.RankSevenKnockdownBonus:
                    return "Más 7 en caída sobre 7";
                case ItemEffectKind.FirstIncomingKnockdownBlock:
                    return "Anula la primera caída de la ronda";
                case ItemEffectKind.PartnerRankEcho:
                    return "Eco de valores al compañero";
                case ItemEffectKind.TableFaceDown:
                    return "Mesa boca abajo para el rival";
                case ItemEffectKind.ItemBlock:
                    return "Bloquear ítems del rival";
                case ItemEffectKind.CardBlock:
                    return "Bloquear cartas de la mano rival";
                case ItemEffectKind.ItemSpreadToPartner:
                    return "Ítem también afecta al compañero del rival";
                case ItemEffectKind.StatusOnCaida:
                    return "Estado en caída";
                case ItemEffectKind.StatusCleanse:
                    return "Limpiar estado";
                default:
                    return "Ninguno";
            }
        }

        public static string CaidaBonusResumenSpanish(int durationTurns, int extraDamage)
        {
            return CaidaBonusResumenSpanish(durationTurns, extraDamage, DefaultCaidaMultiplier);
        }

        public static string CaidaBonusResumenSpanish(int durationTurns, int extraDamage, int multiplier)
        {
            int x = ClampDurationTurns(durationTurns);
            int y = ClampExtraCaidaDamage(extraDamage);
            int m = ClampCaidaMultiplier(multiplier);
            string text = "Resumen: durante " + x + " turno(s), caída tuya o de tu compañero +"
                + y + " daño";
            if (IsCaidaMultiplierActive(m))
                text += ", luego ×" + m;
            text += ". Bonos planos primero; multiplicadores activos después, en secuencia. "
                + "Cooldown corre desde que se usa.";
            return text;
        }

        public static string CardRevealResumenSpanish(int duration, ItemEffectDurationUnit unit)
        {
            int n = ClampDurationTurns(duration);
            string unitLabel = ClampDurationUnit(unit) == ItemEffectDurationUnit.Hands
                ? "mano(s)"
                : "turno(s)";
            return "Resumen: al activar, elegí otro asiento. Se revela su mano y su hold durante "
                + n + " " + unitLabel + ".";
        }

        public static string CardSwapResumenSpanish()
        {
            return "Resumen: al activar, elegí una carta de la mesa y una carta de la mano de quien activa. Se intercambian. Si la carta de la mano estaba en hold, pierde el hold.";
        }

        public static string HandRefreshResumenSpanish()
        {
            return "Resumen: al activar, se descarta la mano de quien activa, incluido el hold, y se roba la misma cantidad de cartas al azar. El hold se pierde.";
        }

        public static string HpRecoverResumenSpanish(int heal)
        {
            int n = ClampHealHp(heal);
            return "Resumen: al activar, el equipo que lo usa recupera +" + n
                + " HP. El HP no pasa del máximo. Si el equipo ya está al máximo, el ítem no se gasta.";
        }

        public static string CartonStrikeResumenSpanish(int cardsRequired, int damage)
        {
            int cards = ClampCartonCardsRequired(cardsRequired);
            int dmg = ClampCartonStrikeDamage(damage);
            return "Resumen: al activar, se quitan " + cards
                + " cartas del cartón del equipo que lo usa y el rival pierde "
                + dmg + " HP. Si el cartón tiene menos de " + cards
                + " cartas, el ítem no se gasta.";
        }

        public static string TableFaceDownResumenSpanish()
        {
            return "Resumen: el jugador lo usa antes de lanzar. Voltea la mesa y su carta sale boca abajo. "
                + "Si esa carta captura, la captura es normal y el resto de la mesa sigue volteado. "
                + "El rival lo usa justo después de jugar. Las cartas quedan boca abajo hasta que alguien las captura "
                + "y las que se juegan después caen boca arriba. Si el jugador ya lo usó, el rival no usa el suyo "
                + "en esa ronda (Rival Skips Flip After Player en MalandroMatchView). "
                + "La IA afectada ignora las cartas volteadas. "
                + "Solo el uso tiene cooldown.";
        }

        public static string ItemBlockResumenSpanish()
        {
            return "Resumen: bloquea todos los ítems equipados del equipo contrario durante un turno. "
                + "El bloqueo se quita cuando termina el siguiente turno del jugador o, si lo usa el jugador, el siguiente turno de cada rival. "
                + "Los amuletos y los efectos que ya estaban en curso siguen funcionando. "
                + "Se usa en el propio turno, antes de lanzar la carta. El cooldown empieza al activarlo.";
        }

        public static string StatusOnCaidaResumenSpanish(int durationTurns, TeamStatusKind status, int amount, int damagePerTurn,
            int poisonRounds = TeamStatusMath.DefaultPoisonDurationRounds)
        {
            int x = ClampDurationTurns(durationTurns);
            string name = TeamStatusMath.DisplaySpanish(status);
            if (TeamStatusMath.Clamp(status) == TeamStatusKind.None)
                return "Resumen: elegí un Estado. Sin Estado el ítem no se gasta.";
            string window = x == 1
                ? "hasta que vuelve el turno de quien lo usó"
                : "durante " + x + " turnos de quien lo usó";
            string text = "Resumen: desde que se activa y " + window
                + ", una caída o supercaída tuya o de tu compañero aplica "
                + name + " al equipo rival.";
            if (TeamStatusMath.Clamp(status) == TeamStatusKind.Poison)
            {
                int qty = TeamStatusMath.ClampPoisonAmount(amount);
                int dmg = TeamStatusMath.ClampPoisonDamagePerTurn(damagePerTurn);
                text += " Cada aplicación suma " + qty + " y cada unidad quita " + dmg
                    + " de vida cada vez que uno de los dos jugadores del equipo envenenado lanza una carta. "
                    + "Si el rival ya tiene Poison, esta caída suma otra aplicación. "
                    + "Sin tope.";
                int rounds = TeamStatusMath.ClampPoisonDurationRounds(poisonRounds);
                text += rounds == 1
                    ? " Poison dura hasta el final de la ronda en que se aplicó."
                    : " Poison dura " + rounds + " rondas contando aquella en que se aplicó.";
                text += " Una limpia del equipo envenenado se lo quita.";
            }

            text += " La ventana termina al empezar ese turno, antes de jugar, o al acabar la ronda. Mientras dura, el ítem no se puede volver a usar. El cooldown empieza cuando la ventana termina.";
            return text;
        }

        public static string StatusCleanseResumenSpanish(TeamStatusKind status, int fallbackHeal = 0)
        {
            string name = TeamStatusMath.DisplaySpanish(status);
            if (TeamStatusMath.Clamp(status) == TeamStatusKind.None)
                return "Resumen: elegí un Estado. Sin Estado el ítem no se gasta.";
            string text = "Resumen: al activar, quita " + name + " del equipo que lo usa.";
            int heal = ClampCleanseFallbackHealHp(fallbackHeal);
            if (heal == 0) return text + " Si el equipo no tiene ese estado, el ítem no se gasta.";
            return text + " Si el equipo no tiene ese estado, recupera +" + heal
                + " HP sin pasar del máximo. Si tampoco le falta vida, el ítem no se gasta.";
        }

        public static string TeamKey(TeamId team)
        {
            return team == TeamId.Them ? "Them" : "Us";
        }
    }
}
