using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato de la recompensa inicial del mapa. El asmdef de tests no referencia Flow.
    /// </summary>
    public sealed class MapStartOfferTests
    {
        [Test]
        public void MapStartOffer_EquipsRunSlotAndWiresChoiceWhenShown()
        {
            string offer = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOffer.cs"));
            string team = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/TeamSelectionState.cs"));
            string run = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs"));
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemPopup.cs"));
            StringAssert.Contains("Wire();", offer);
            StringAssert.Contains("ItemPool.Members()", offer);
            StringAssert.Contains("ItemPool.Belongs", offer);
            StringAssert.Contains("RecompensaSucres", offer);
            StringAssert.Contains("ResolveStartOfferSucres", offer);
            StringAssert.Contains("PlayTeam()", offer);
            StringAssert.Contains("AuthoredItemSlot", offer);
            StringAssert.Contains("BonusItemFor", offer);
            StringAssert.Contains("AuthoredAmuletSlot", offer);
            StringAssert.Contains("BonusAmuletFor", offer);
            StringAssert.DoesNotContain("team.GetItemSlot(i)", offer);
            StringAssert.Contains("PlayTeam()", team);
            StringAssert.Contains("PlayTeam()", run);
            StringAssert.Contains("UnequipBattleSlot", versus);
            StringAssert.Contains("TryBattleItem", File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/TeamDefinition.cs")));
        }
    }
}
