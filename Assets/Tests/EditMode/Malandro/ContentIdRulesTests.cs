using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class ContentIdRulesTests
    {
        [Test]
        public void NormalizeId_UsesFallbackWhenEmpty()
        {
            Assert.That(ContentIdRules.NormalizeId(null, "Dante"), Is.EqualTo("Dante"));
            Assert.That(ContentIdRules.NormalizeId("  ", "Perro"), Is.EqualTo("Perro"));
            Assert.That(ContentIdRules.NormalizeId(" Lombriz ", "x"), Is.EqualTo("Lombriz"));
        }

        [Test]
        public void FindDuplicateIds_ReportsOnceIgnoreCase()
        {
            var ids = new List<string> { "Dante", "Perro", "dante", "Lombriz", "PERRO" };
            List<string> dupes = ContentIdRules.FindDuplicateIds(ids);
            Assert.That(dupes.Count, Is.EqualTo(2));
            Assert.That(
                dupes.Exists(d => string.Equals(d, "dante", System.StringComparison.OrdinalIgnoreCase)),
                Is.True);
            Assert.That(
                dupes.Exists(d => string.Equals(d, "perro", System.StringComparison.OrdinalIgnoreCase)),
                Is.True);
        }

        [Test]
        public void FindDuplicateIds_EmptyWhenUnique()
        {
            var ids = new List<string> { "Dante", "Perro", "Lombriz", "Tio_borracho" };
            Assert.That(ContentIdRules.FindDuplicateIds(ids), Is.Empty);
        }
    }
}
