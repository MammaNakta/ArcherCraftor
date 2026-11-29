using NUnit.Framework;
using ArcherCraftor.Combat;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class AimChargeMathTests
    {
        [Test]
        public void TapShot_ReturnsMaxAngleAndMinRange()
        {
            float angle = AimChargeMath.CalculateSpreadAngle(0f);
            float range = AimChargeMath.CalculateAimRange(0f, 6f, 22f);

            Assert.AreEqual(120f, angle, 0.001f, "속사(탭) 시 각도는 최대 120도여야 함");
            Assert.AreEqual(6f, range, 0.001f, "속사(탭) 시 사거리는 최소치여야 함");
        }

        [Test]
        public void FullCharge_ReturnsZeroAngleAndMaxRange()
        {
            float angle = AimChargeMath.CalculateSpreadAngle(1.0f);
            float range = AimChargeMath.CalculateAimRange(1.0f, 6f, 22f);

            Assert.AreEqual(0f, angle, 0.001f, "풀차징 시 각도는 0도(완전 직선)여야 함");
            Assert.AreEqual(22f, range, 0.001f, "풀차징 시 사거리는 최대치여야 함");
        }

        [Test]
        public void HalfCharge_ReturnsMidpointAngleAndRange()
        {
            float angle = AimChargeMath.CalculateSpreadAngle(0.5f);
            float range = AimChargeMath.CalculateAimRange(0.5f, 6f, 22f);

            Assert.AreEqual(60f, angle, 0.001f, "50% 차징 시 각도는 60도여야 함");
            Assert.AreEqual(14f, range, 0.001f, "50% 차징 시 사거리는 14m여야 함");
        }

        [Test]
        public void ArrowSpecs_ScaleCorrectly_AtThresholds()
        {
            var tapSpecs = AimChargeMath.CalculateArrowSpecs(0f, 20f, 40f, 1);
            Assert.AreEqual(14f, tapSpecs.speed, 0.001f);
            Assert.AreEqual(20f, tapSpecs.damage, 0.001f);
            Assert.AreEqual(1, tapSpecs.pierce);

            var nearFullSpecs = AimChargeMath.CalculateArrowSpecs(0.84f, 20f, 40f, 1);
            Assert.AreEqual(1, nearFullSpecs.pierce, "0.85 미만에서는 관통력 보너스가 없어야 함");

            var thresholdSpecs = AimChargeMath.CalculateArrowSpecs(0.85f, 20f, 40f, 1);
            Assert.AreEqual(3, thresholdSpecs.pierce, "0.85 이상에서는 관통력 +2 보너스가 부여되어야 함");

            var fullSpecs = AimChargeMath.CalculateArrowSpecs(1.0f, 20f, 40f, 1);
            Assert.AreEqual(30f, fullSpecs.speed, 0.001f);
            Assert.AreEqual(88f, fullSpecs.damage, 0.001f);
            Assert.AreEqual(3, fullSpecs.pierce);
        }

        [Test]
        public void SpreadOffsetAndRotation_StayWithinConeBounds()
        {
            Assert.AreEqual(-60f, AimChargeMath.SampleSpreadOffsetDegrees(0f, 0f), 0.001f);
            Assert.AreEqual(0f, AimChargeMath.SampleSpreadOffsetDegrees(0f, 0.5f), 0.001f);
            Assert.AreEqual(60f, AimChargeMath.SampleSpreadOffsetDegrees(0f, 1f), 0.001f);

            Assert.AreEqual(-30f, AimChargeMath.SampleSpreadOffsetDegrees(0.5f, 0f), 0.001f);
            Assert.AreEqual(30f, AimChargeMath.SampleSpreadOffsetDegrees(0.5f, 1f), 0.001f);

            Assert.AreEqual(0f, AimChargeMath.SampleSpreadOffsetDegrees(1f, 0f), 0.001f);
            Assert.AreEqual(0f, AimChargeMath.SampleSpreadOffsetDegrees(1f, 1f), 0.001f);

            UnityEngine.Vector2 baseDir = UnityEngine.Vector2.right;
            for (int i = 0; i < 64; i++)
            {
                UnityEngine.Vector2 tapDir = AimChargeMath.ApplyRandomSpread(baseDir, 0f);
                float tapAngle = UnityEngine.Mathf.Abs(UnityEngine.Vector2.SignedAngle(baseDir, tapDir));
                Assert.LessOrEqual(tapAngle, 60.001f, "속사 발사 방향은 +-60도(총 120도) 부채꼴 범위 안이어야 함");

                UnityEngine.Vector2 fullDir = AimChargeMath.ApplyRandomSpread(baseDir, 1f);
                float fullAngle = UnityEngine.Mathf.Abs(UnityEngine.Vector2.SignedAngle(baseDir, fullDir));
                Assert.AreEqual(0f, fullAngle, 0.001f, "풀차징 발사 방향은 정중앙이어야 함");
            }
        }
    }
}
