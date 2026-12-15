using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class MatchKnockdownSeatMathTests
    {
        [Test]
        public void InferSeat_UsesCharacterDisplayNames_NotLegacyLabels()
        {
            SeatId seat;
            Assert.That(
                MatchKnockdownSeatMath.TryInferSeatFromCardPlayed(
                    "Dante juega 7O desde hold.",
                    "Dante", "Perro", "Tio borracho", "Lombriz",
                    out seat),
                Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.Player));

            Assert.That(
                MatchKnockdownSeatMath.TryInferSeatFromCardPlayed(
                    "Perro juega AO.",
                    "Dante", "Perro", "Tio borracho", "Lombriz",
                    out seat),
                Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.Partner));

            Assert.That(
                MatchKnockdownSeatMath.TryInferSeatFromCardPlayed(
                    "Tio borracho juega 5C desde hold.",
                    "Dante", "Perro", "Tio borracho", "Lombriz",
                    out seat),
                Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.RivalA));

            Assert.That(
                MatchKnockdownSeatMath.TryInferSeatFromCardPlayed(
                    "Lombriz juega KO.",
                    "Dante", "Perro", "Tio borracho", "Lombriz",
                    out seat),
                Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.RivalB));
        }

        [Test]
        public void InferSeat_FallsBackToLegacySeatLabels()
        {
            SeatId seat;
            Assert.That(
                MatchKnockdownSeatMath.TryInferSeatFromCardPlayed(
                    "Jugador juega 3O desde hold.",
                    null, null, null, null,
                    out seat),
                Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.Player));

            Assert.That(
                MatchKnockdownSeatMath.TryInferSeatFromCardPlayed(
                    "Rival A juega 2C.",
                    "", "", "", "",
                    out seat),
                Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.RivalA));

            Assert.That(
                MatchKnockdownSeatMath.TryInferSeatFromCardPlayed(
                    "Compañero juega 4E.",
                    null, null, null, null,
                    out seat),
                Is.True);
            Assert.That(seat, Is.EqualTo(SeatId.Partner));
        }

        [Test]
        public void InferActingSeatFromEvents_ReadsCardPlayedList()
        {
            string[] msgs =
            {
                "Tio borracho juega 9O desde hold."
            };
            Assert.That(
                MatchKnockdownSeatMath.InferActingSeatFromEvents(
                    msgs, "Dante", "Perro", "Tio borracho", "Lombriz"),
                Is.EqualTo(SeatId.RivalA));
        }

        [Test]
        public void InferActingSeatFromEvents_DefaultsPlayerWhenNoCardPlayed()
        {
            Assert.That(
                MatchKnockdownSeatMath.InferActingSeatFromEvents(
                    new string[0], "Dante", "Perro", "Tio borracho", "Lombriz"),
                Is.EqualTo(SeatId.Player));
            Assert.That(
                MatchKnockdownSeatMath.InferActingSeatFromEvents(
                    null, "Dante", "Perro", "Tio borracho", "Lombriz"),
                Is.EqualTo(SeatId.Player));
        }

        [Test]
        public void DamageMessage_ClassifiesSuperVsNormalKnockdown()
        {
            Assert.That(
                MatchKnockdownSeatMath.DamageMessageIsSuperKnockdown(
                    "Nosotros pierde 4 de vida por supercaída."),
                Is.True);
            Assert.That(
                MatchKnockdownSeatMath.DamageMessageIsNormalKnockdown(
                    "Nosotros pierde 4 de vida por supercaída."),
                Is.False);
            Assert.That(
                MatchKnockdownSeatMath.DamageMessageIsNormalKnockdown(
                    "Ellos pierde 2 de vida por caída."),
                Is.True);
            Assert.That(
                MatchKnockdownSeatMath.DamageMessageIsSuperKnockdown(
                    "Ellos pierde 2 de vida por caída."),
                Is.False);
        }

        [Test]
        public void LegacyInferBug_CharacterNamesWouldMissWithoutDisplayNameMatch()
        {
            // Repro del bug: sin DisplayName, "Dante juega…" no matchea "Jugador".
            SeatId seat;
            Assert.That(
                MatchKnockdownSeatMath.TryInferSeatFromCardPlayed(
                    "Dante juega 7O desde hold.",
                    null, null, null, null,
                    out seat),
                Is.False);
        }

        [Test]
        public void InferActingTeam_UsesCharacterNames_NotRivalPrefix()
        {
            // Regresión: "Tio borracho juega…" no empieza por "Rival" → team Us → VFX en portrait.
            string[] rivalMsgs = { "Tio borracho juega 9O desde hold." };
            Assert.That(
                MatchKnockdownSeatMath.InferActingTeamFromEvents(
                    rivalMsgs, "Dante", "Perro", "Tio borracho", "Lombriz"),
                Is.EqualTo(TeamId.Them));

            string[] partnerMsgs = { "Perro juega AO." };
            Assert.That(
                MatchKnockdownSeatMath.InferActingTeamFromEvents(
                    partnerMsgs, "Dante", "Perro", "Tio borracho", "Lombriz"),
                Is.EqualTo(TeamId.Us));

            string[] lombrizMsgs = { "Lombriz juega KO." };
            Assert.That(
                MatchKnockdownSeatMath.InferActingTeamFromEvents(
                    lombrizMsgs, "Dante", "Perro", "Tio borracho", "Lombriz"),
                Is.EqualTo(TeamId.Them));
        }

        [Test]
        public void KnockdownImpactUsesTableCard_WhenStopPoseExists()
        {
            Assert.That(MatchKnockdownSeatMath.KnockdownImpactUsesTableCard(true), Is.True);
            Assert.That(MatchKnockdownSeatMath.KnockdownImpactUsesTableCard(false), Is.False);
        }

        [Test]
        public void CaptureTeamForActingSeat_UsesCommandSeat_NotMessageParse()
        {
            // Regresión: VFX sobre portrait cuando InferActingTeam fallaba y el cartón era Us.
            Assert.That(
                MatchKnockdownSeatMath.CaptureTeamForActingSeat(SeatId.RivalA),
                Is.EqualTo(TeamId.Them));
            Assert.That(
                MatchKnockdownSeatMath.CaptureTeamForActingSeat(SeatId.RivalB),
                Is.EqualTo(TeamId.Them));
            Assert.That(
                MatchKnockdownSeatMath.CaptureTeamForActingSeat(SeatId.Player),
                Is.EqualTo(TeamId.Us));
            Assert.That(
                MatchKnockdownSeatMath.CaptureTeamForActingSeat(SeatId.Partner),
                Is.EqualTo(TeamId.Us));
        }

        [Test]
        public void TryResolveKnockdownImpactPos_PrefersTableStop_NeverThrowOriginFallback()
        {
            float x, y;
            Assert.That(
                MatchKnockdownSeatMath.TryResolveKnockdownImpactPos(
                    true, 120f, -40f,
                    true, 0f, 0f,
                    leadIsThrowOriginFallback: true,
                    out x, out y),
                Is.True);
            Assert.That(x, Is.EqualTo(120f));
            Assert.That(y, Is.EqualTo(-40f));

            // Sin stop: lead real OK.
            Assert.That(
                MatchKnockdownSeatMath.TryResolveKnockdownImpactPos(
                    false, 0f, 0f,
                    true, 50f, 60f,
                    leadIsThrowOriginFallback: false,
                    out x, out y),
                Is.True);
            Assert.That(x, Is.EqualTo(50f));
            Assert.That(y, Is.EqualTo(60f));

            // Sin stop + lead sintético ThrowOrigin → rechazar (evitar VFX en portrait).
            Assert.That(
                MatchKnockdownSeatMath.TryResolveKnockdownImpactPos(
                    false, 0f, 0f,
                    true, 999f, 999f,
                    leadIsThrowOriginFallback: true,
                    out x, out y),
                Is.False);
        }
    }
}
