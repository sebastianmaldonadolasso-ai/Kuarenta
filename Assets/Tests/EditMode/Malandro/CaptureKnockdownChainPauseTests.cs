using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Regla de pausa entre paradas: caída GM = sin stop pause; captura normal = 8 f.
    /// </summary>
    public sealed class CaptureKnockdownChainPauseTests
    {
        public static float ResolveChainPauseSec(
            bool skipLeadTravelKnockdown,
            bool knockdownUseStopPause,
            float captureStopPauseSec)
        {
            if (skipLeadTravelKnockdown && !knockdownUseStopPause)
                return 0f;
            return captureStopPauseSec > 0f ? captureStopPauseSec : 0f;
        }

        public static float ResolvePreFlyPauseSec(
            bool skipLeadTravelKnockdown,
            bool knockdownUseStopPause,
            float captureStopPauseSec,
            float captureImpactPauseSec)
        {
            if (skipLeadTravelKnockdown)
                return knockdownUseStopPause ? captureStopPauseSec : 0f;
            return captureImpactPauseSec > 0f ? captureImpactPauseSec : 0f;
        }

        [Test]
        public void Knockdown_DefaultsToZeroChainPause()
        {
            Assert.That(
                ResolveChainPauseSec(true, false, 8f / 60f),
                Is.EqualTo(0f));
        }

        [Test]
        public void NormalCapture_KeepsStopPause()
        {
            Assert.That(
                ResolveChainPauseSec(false, false, 8f / 60f),
                Is.EqualTo(8f / 60f).Within(0.0001f));
        }

        [Test]
        public void Knockdown_PreFly_NoExtraPause()
        {
            Assert.That(
                ResolvePreFlyPauseSec(true, false, 8f / 60f, 20f / 60f),
                Is.EqualTo(0f));
        }

        [Test]
        public void Normal_PreFly_UsesImpactPause()
        {
            Assert.That(
                ResolvePreFlyPauseSec(false, false, 8f / 60f, 20f / 60f),
                Is.EqualTo(20f / 60f).Within(0.0001f));
        }
    }
}
