using System;

namespace Malandro.Core
{
    /// <summary>
    /// Reglas de mazo activo (paridad GM <c>runDeckSystemGetRuleAmount</c> / contentInit).
    /// Aurora = deck <c>starter</c>; el id de arte <c>aurora</c> es alias.
    /// </summary>
    public static class DeckRules
    {
        public const string StarterDeckId = "starter";
        public const string AuroraDeckId = "aurora";
        public const string GalloDeckId = "gallo";

        /// <summary>GM: effect_id bonus_knockdown_extra_cards (Aurora amount=1).</summary>
        public const string EffectKnockdownExtraCards = "bonus_knockdown_extra_cards";

        public static string NormalizeDeckId(string deckId)
        {
            if (string.IsNullOrEmpty(deckId)) return StarterDeckId;
            if (string.Equals(deckId, AuroraDeckId, StringComparison.OrdinalIgnoreCase))
                return StarterDeckId;
            return deckId.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Suma de <c>amount</c> de todas las rules del mazo con el effect_id dado.
        /// </summary>
        public static int GetRuleAmount(string deckId, string effectId)
        {
            if (string.IsNullOrEmpty(effectId)) return 0;
            string id = NormalizeDeckId(deckId);
            if (id == StarterDeckId && effectId == EffectKnockdownExtraCards)
                return 1;
            return 0;
        }

        /// <summary>
        /// Bono Aurora: +amount por cada carta de <b>arrastre/cadena</b> tras una caída
        /// (no incluye la carta igual de la caída ni la jugada). 0 si no hay cadena o el mazo no tiene la rule.
        /// </summary>
        public static int KnockdownChainBonus(string deckId, int chainCardCount)
        {
            if (chainCardCount <= 0) return 0;
            int perCard = GetRuleAmount(deckId, EffectKnockdownExtraCards);
            if (perCard <= 0) return 0;
            return chainCardCount * perCard;
        }
    }
}
