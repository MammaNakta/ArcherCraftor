using NUnit.Framework;
using UnityEngine;
using ArcherCraftor.Combat;
using ArcherCraftor.Crafting;
using ArcherCraftor.Tests.Harness;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class ConsumableQuickBarTests
    {
        [TearDown]
        public void TearDown()
        {
            TestHarnessHelper.Cleanup();
        }

        [Test]
        public void Core_InitializesFiveEmptySlots()
        {
            var core = new ConsumableQuickBarCore();

            for (int i = 0; i < ConsumableQuickBarCore.SlotCount; i++)
            {
                ConsumableSlotData slot = core.GetSlot(i);
                Assert.AreEqual(ConsumableType.None, slot.itemType);
                Assert.AreEqual(0, slot.count);
            }
        }

        [Test]
        public void TryUseSlot_DecrementsCountAndReturnsUsedType()
        {
            var core = new ConsumableQuickBarCore();
            core.SetSlot(0, ConsumableType.HealingPotion, 3);

            bool used = core.TryUseSlot(0, out ConsumableType usedType);

            Assert.IsTrue(used);
            Assert.AreEqual(ConsumableType.HealingPotion, usedType);
            Assert.AreEqual(2, core.GetSlot(0).count);
        }

        [Test]
        public void TryUseSlot_FailsForEmptyDepletedOrOutOfRange()
        {
            var core = new ConsumableQuickBarCore();
            core.SetSlot(1, ConsumableType.PurificationAntidote, 1);

            Assert.IsTrue(core.TryUseSlot(1, out _));
            Assert.IsFalse(core.TryUseSlot(1, out _), "수량 0인 슬롯은 사용 실패해야 함");
            Assert.IsFalse(core.TryUseSlot(4, out _), "빈 슬롯은 사용 실패해야 함");
            Assert.IsFalse(core.TryUseSlot(-1, out _));
            Assert.IsFalse(core.TryUseSlot(5, out _));
        }

        [Test]
        public void AddItem_StacksMatchingConsumable()
        {
            var core = new ConsumableQuickBarCore();
            core.SetSlot(2, ConsumableType.SwiftnessElixir, 1);

            core.AddItem(2, ConsumableType.SwiftnessElixir, 2);

            Assert.AreEqual(ConsumableType.SwiftnessElixir, core.GetSlot(2).itemType);
            Assert.AreEqual(3, core.GetSlot(2).count);
        }

        [Test]
        public void Health_ClearVulnerability_RestoresNormalDamage()
        {
            Health health = TestHarnessHelper.CreateDummyTarget(100f);
            health.ApplyVulnerability(1.5f, 10f);
            Assert.AreEqual(1.5f, health.VulnerabilityMultiplier, 0.001f);

            health.ClearVulnerability();
            Assert.AreEqual(1.0f, health.VulnerabilityMultiplier, 0.001f);

            health.TakeDamage(20f, Vector3.zero, Vector3.up);
            Assert.AreEqual(80f, health.CurrentHealth, 0.001f);
        }
    }
}
