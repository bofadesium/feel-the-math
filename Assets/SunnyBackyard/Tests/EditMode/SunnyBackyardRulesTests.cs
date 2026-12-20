using NUnit.Framework;

namespace SunnyBackyard.Tests
{
    public class SunnyBackyardRulesTests
    {
        [Test]
        public void StarterSetIsBalancedAndComplete()
        {
            Assert.IsTrue(SortingRules.Validate(out var error), error);
            Assert.AreEqual(15, SortingRules.Items.Length);
            Assert.AreEqual(5, SortingRules.Count(TrashCategory.Recycle));
            Assert.AreEqual(5, SortingRules.Count(TrashCategory.Compost));
            Assert.AreEqual(5, SortingRules.Count(TrashCategory.Landfill));
        }

        [Test]
        public void ItemIdsAreUniqueAndEveryItemHasARule()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var item in SortingRules.Items)
            {
                Assert.IsTrue(ids.Add(item.Id), $"Duplicate id: {item.Id}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.DisplayName));
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.Rule));
                Assert.IsTrue(System.Enum.IsDefined(typeof(TrashCategory), item.Category));
            }
        }

        [Test]
        public void KeyEdgeCasesHaveTheSpecifiedBins()
        {
            Assert.AreEqual(TrashCategory.Compost, SortingRules.Find("pizza_box").Value.Category);
            Assert.AreEqual(TrashCategory.Recycle, SortingRules.Find("can").Value.Category);
            Assert.AreEqual(TrashCategory.Landfill, SortingRules.Find("styrofoam_cup").Value.Category);
            Assert.AreEqual(TrashCategory.Recycle, SortingRules.Find("glass_bottle").Value.Category);
            Assert.AreEqual(TrashCategory.Landfill, SortingRules.Find("chip_bag").Value.Category);
            Assert.AreEqual(TrashCategory.Landfill, SortingRules.Find("battery").Value.Category);
            Assert.AreEqual(TrashCategory.Landfill, SortingRules.Find("napkin").Value.Category);
            Assert.AreEqual(TrashCategory.Recycle, SortingRules.Find("cereal_box").Value.Category);
        }

        [Test]
        public void ProgressMathUsesExactOneFifteenthSteps()
        {
            Assert.AreEqual("0%", ProgressCalculator.Percent(0));
            Assert.AreEqual("6.7%", ProgressCalculator.Percent(1));
            Assert.AreEqual("93.3%", ProgressCalculator.Percent(14));
            Assert.AreEqual("100%", ProgressCalculator.Percent(15));
            Assert.AreEqual("0/15 sorted", ProgressCalculator.CountText(0));
            Assert.AreEqual("15/15 sorted", ProgressCalculator.CountText(15));
        }
    }
}