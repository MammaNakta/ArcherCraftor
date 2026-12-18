using NUnit.Framework;
using UnityEngine;
using ArcherCraftor.UI;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class EnemyHealthBarMathTests
    {
        [Test]
        public void CalculateHealthRatio_HandlesNormalZeroNegativeAndOverflow()
        {
            Assert.AreEqual(0.5f, EnemyHealthBarMath.CalculateHealthRatio(40f, 80f), 0.0001f);
            Assert.AreEqual(0f, EnemyHealthBarMath.CalculateHealthRatio(-10f, 80f), 0.0001f);
            Assert.AreEqual(1f, EnemyHealthBarMath.CalculateHealthRatio(120f, 80f), 0.0001f);
            Assert.AreEqual(0f, EnemyHealthBarMath.CalculateHealthRatio(50f, 0f), 0.0001f);
            Assert.AreEqual(0f, EnemyHealthBarMath.CalculateHealthRatio(50f, -20f), 0.0001f);
        }

        [Test]
        public void CalculateLeftAlignedBarTransform_AnchorsLeftEdgeAcrossRatios()
        {
            const float fullWidth = 1.4f;
            const float barHeight = 0.16f;
            const float localZ = 0.001f;
            float leftEdge = -fullWidth * 0.5f;

            float[] ratios = { 1.0f, 0.75f, 0.5f, 0.25f, 0.0f };
            foreach (float ratio in ratios)
            {
                EnemyHealthBarMath.CalculateLeftAlignedBarTransform(
                    ratio,
                    fullWidth,
                    barHeight,
                    localZ,
                    out Vector3 pos,
                    out Vector3 scale);

                Assert.AreEqual(fullWidth * ratio, scale.x, 0.0001f);
                Assert.AreEqual(barHeight, scale.y, 0.0001f);
                Assert.AreEqual(localZ, pos.z, 0.0001f);
                Assert.AreEqual(leftEdge, pos.x - scale.x * 0.5f, 0.0001f, "체력바의 좌측 끝점이 고정되어야 합니다.");
            }
        }

        [Test]
        public void StepDamageTrail_WaitsDelayThenCatchesUpAndSnapsOnHeal()
        {
            float trailRatio = 1.0f;
            float delayTimer = 0.22f;

            // 대기 시간 동안에는 잔상 바가 줄어들지 않음
            EnemyHealthBarMath.StepDamageTrail(0.5f, ref trailRatio, ref delayTimer, 2.0f, 0.10f);
            Assert.AreEqual(1.0f, trailRatio, 0.0001f);
            Assert.AreEqual(0.12f, delayTimer, 0.0001f);

            // 대기 시간 만료 시 0으로 클램핑
            EnemyHealthBarMath.StepDamageTrail(0.5f, ref trailRatio, ref delayTimer, 2.0f, 0.15f);
            Assert.AreEqual(1.0f, trailRatio, 0.0001f);
            Assert.AreEqual(0f, delayTimer, 0.0001f);

            // 이후 프레임부터 목표 비율로 보간
            EnemyHealthBarMath.StepDamageTrail(0.5f, ref trailRatio, ref delayTimer, 2.0f, 0.15f);
            Assert.AreEqual(0.70f, trailRatio, 0.0001f);

            // 회복 등으로 목표 비율이 잔상보다 높아지면 즉시 스냅
            EnemyHealthBarMath.StepDamageTrail(0.90f, ref trailRatio, ref delayTimer, 2.0f, 0.10f);
            Assert.AreEqual(0.90f, trailRatio, 0.0001f);
            Assert.AreEqual(0f, delayTimer, 0.0001f);
        }
    }
}
