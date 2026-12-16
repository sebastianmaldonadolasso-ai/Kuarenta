using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class MaskDefinitionPersistRulesTests
    {
        [Test]
        public void MayPersist_FalseDuringImportOrUpdatingOrCompiling()
        {
            Assert.That(
                MaskDefinitionPersistRules.MayPersistSubAsset(true, false, false),
                Is.False);
            Assert.That(
                MaskDefinitionPersistRules.MayPersistSubAsset(false, true, false),
                Is.False);
            Assert.That(
                MaskDefinitionPersistRules.MayPersistSubAsset(false, false, true),
                Is.False);
        }

        [Test]
        public void MayPersist_TrueWhenEditorIdle()
        {
            Assert.That(
                MaskDefinitionPersistRules.MayPersistSubAsset(false, false, false),
                Is.True);
        }
    }
}
