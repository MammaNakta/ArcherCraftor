using NUnit.Framework;
using ArcherCraftor.Player;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class DashChargeCoreTests
    {
        [Test]
        public void Constructor_DefaultsToTwoFullCharges()
        {
            var core = new DashChargeCore();

            Assert.AreEqual(2, core.BaseMaxCharges);
            Assert.AreEqual(2, core.MaxCharges);
            Assert.AreEqual(2, core.CurrentCharges);
            Assert.IsTrue(core.HasAvailableCharge);
            Assert.IsFalse(core.IsRecharging);
            Assert.AreEqual(1f, core.NextChargeProgress, 0.001f);
        }

        [Test]
        public void TryConsumeCharge_ConsumesTwiceThenFailsAtZero()
        {
            var core = new DashChargeCore(2, 1.0f);

            Assert.IsTrue(core.TryConsumeCharge());
            Assert.AreEqual(1, core.CurrentCharges);
            Assert.IsTrue(core.IsRecharging);

            Assert.IsTrue(core.TryConsumeCharge());
            Assert.AreEqual(0, core.CurrentCharges);
            Assert.IsFalse(core.HasAvailableCharge);

            Assert.IsFalse(core.TryConsumeCharge());
            Assert.AreEqual(0, core.CurrentCharges);
        }

        [Test]
        public void Tick_RechargesSequentiallyAndPreservesProgressOnSecondDash()
        {
            var core = new DashChargeCore(2, 1.0f);

            Assert.IsTrue(core.TryConsumeCharge());
            Assert.IsFalse(core.Tick(0.6f));
            Assert.AreEqual(1, core.CurrentCharges);
            Assert.AreEqual(0.6f, core.NextChargeProgress, 0.001f);

            // 재충전 도중 남은 1회 대시를 사용해도 진행도가 초기화되지 않아야 함
            Assert.IsTrue(core.TryConsumeCharge());
            Assert.AreEqual(0, core.CurrentCharges);
            Assert.AreEqual(0.6f, core.NextChargeProgress, 0.001f);

            // 0.5초 경과 -> 총 1.1초이므로 1회 충전 완료 + 0.1초 이월
            Assert.IsTrue(core.Tick(0.5f));
            Assert.AreEqual(1, core.CurrentCharges);
            Assert.AreEqual(0.1f, core.NextChargeProgress, 0.001f);

            // 0.9초 더 경과 -> 2회 모두 완충
            Assert.IsTrue(core.Tick(0.9f));
            Assert.AreEqual(2, core.CurrentCharges);
            Assert.IsFalse(core.IsRecharging);
            Assert.AreEqual(1f, core.NextChargeProgress, 0.001f);
        }

        [Test]
        public void Modifiers_StackUpsertRemoveAndClearByCategory()
        {
            var core = new DashChargeCore(2, 1.0f);

            Assert.IsFalse(core.SetModifier("", DashChargeModifierCategory.Item, 1));
            Assert.IsTrue(core.SetModifier("boots_gale", DashChargeModifierCategory.Item, 1, 0.8f));
            Assert.IsTrue(core.SetModifier("skill_windstep", DashChargeModifierCategory.Skill, 2, 0.75f));
            Assert.IsTrue(core.SetModifier("buff_haste", DashChargeModifierCategory.Buff, 1, 0.9f));

            Assert.AreEqual(6, core.MaxCharges);
            Assert.AreEqual(4, core.GetTotalBonusCharges());
            Assert.AreEqual(1, core.GetBonusChargesByCategory(DashChargeModifierCategory.Item));
            Assert.AreEqual(2, core.GetBonusChargesByCategory(DashChargeModifierCategory.Skill));
            Assert.AreEqual(1f * 0.8f * 0.75f * 0.9f, core.EffectiveRechargeDuration, 0.001f);

            // 동일 sourceId 재등록 시 덮어쓰기(중복 누적 방지)
            Assert.IsTrue(core.SetModifier("boots_gale", DashChargeModifierCategory.Item, 2, 0.5f));
            Assert.AreEqual(7, core.MaxCharges);
            Assert.AreEqual(2, core.GetBonusChargesByCategory(DashChargeModifierCategory.Item));

            // 카테고리별 일괄 해제
            int cleared = core.ClearModifiersByCategory(DashChargeModifierCategory.Skill);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual(5, core.MaxCharges);

            // 개별 해제 및 하한/상한 클램핑
            Assert.IsTrue(core.RemoveModifier("boots_gale"));
            Assert.IsTrue(core.RemoveModifier("buff_haste"));
            Assert.IsFalse(core.RemoveModifier("non_existent"));
            Assert.AreEqual(2, core.MaxCharges);

            // 최대 상한(8) 및 최소 재충전 시간(0.15초) 클램핑 확인
            Assert.IsTrue(core.SetModifier("cap_test", DashChargeModifierCategory.Skill, 20, 0.01f));
            Assert.AreEqual(DashChargeCore.MaxAllowedCharges, core.MaxCharges);
            Assert.AreEqual(DashChargeCore.MinRechargeDuration, core.EffectiveRechargeDuration, 0.001f);
        }

        [Test]
        public void Modifiers_RespectGrantAddedChargesImmediatelyAndRefill()
        {
            var core = new DashChargeCore(2, 1.0f);

            // 기본값(false): 최대치만 3으로 늘어나고 추가 슬롯은 재충전 상태로 시작
            core.SetModifier("item_extra", DashChargeModifierCategory.Item, 1, 1f, grantAddedChargesImmediately: false);
            Assert.AreEqual(3, core.MaxCharges);
            Assert.AreEqual(2, core.CurrentCharges);
            Assert.IsTrue(core.IsRecharging);

            // grantAddedChargesImmediately = true: 증가분만큼 즉시 충전 부여
            core.SetModifier("skill_instant", DashChargeModifierCategory.Skill, 2, 1f, grantAddedChargesImmediately: true);
            Assert.AreEqual(5, core.MaxCharges);
            Assert.AreEqual(4, core.CurrentCharges);

            core.RefillCharges(1);
            Assert.AreEqual(5, core.CurrentCharges);
            Assert.IsFalse(core.IsRecharging);

            // 모디파이어 제거로 MaxCharges가 줄면 CurrentCharges도 함께 클램핑
            core.ClearModifiersByCategory(DashChargeModifierCategory.Item);
            core.ClearModifiersByCategory(DashChargeModifierCategory.Skill);
            Assert.AreEqual(2, core.MaxCharges);
            Assert.AreEqual(2, core.CurrentCharges);
        }
    }
}
