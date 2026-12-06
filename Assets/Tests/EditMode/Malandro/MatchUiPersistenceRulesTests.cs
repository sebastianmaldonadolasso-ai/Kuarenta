using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class MatchUiPersistenceRulesTests
    {
        [Test]
        public void ExistingPowerupsAndPiles_MustBePreserved()
        {
            Assert.That(MatchUiPersistenceRules.MustPreserveExistingNode("Powerup 0", true), Is.True);
            Assert.That(MatchUiPersistenceRules.MustPreserveExistingNode("Powerup 1", true), Is.True);
            Assert.That(MatchUiPersistenceRules.MustPreserveExistingNode("Pile Us", true), Is.True);
            Assert.That(MatchUiPersistenceRules.MustPreserveExistingNode("Pile Them", true), Is.True);
            Assert.That(MatchUiPersistenceRules.MustPreserveExistingNode("Seat Partner", true), Is.True);
        }

        [Test]
        public void MissingNodes_AreNotPreservedFlags()
        {
            Assert.That(MatchUiPersistenceRules.MustPreserveExistingNode("Powerup 0", false), Is.False);
            Assert.That(MatchUiPersistenceRules.BuildAllMayRewriteExistingPowerupsOrPiles(false), Is.True);
            Assert.That(MatchUiPersistenceRules.BuildAllMayRewriteExistingPowerupsOrPiles(true), Is.False);
        }

        [Test]
        public void EnsureSeatChrome_MustNotCallResetLayout()
        {
            Assert.That(MatchUiPersistenceRules.EnsureSeatChromeMayCallResetLayout(), Is.False);
        }

        [Test]
        public void ResetLayout_MustNotReinstantiateScene()
        {
            Assert.That(MatchUiPersistenceRules.ResetLayoutMayReinstantiateScene(), Is.False);
        }

        [Test]
        public void WireSceneDestroy_OnlyWithExplicitConfirmation()
        {
            Assert.That(MatchUiPersistenceRules.WireSceneMayDestroyCanvas(false), Is.False);
            Assert.That(MatchUiPersistenceRules.WireSceneMayDestroyCanvas(true), Is.True);
        }
    }
}
