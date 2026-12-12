using NUnit.Framework;
using UnityEngine;
using ArcherCraftor.Core;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class IsometricCameraMathTests
    {
        [Test]
        public void FixedIsometricRotation_MatchesPitchYawAndZeroRoll()
        {
            Quaternion rot = IsometricCameraMath.GetFixedIsometricRotation();
            Vector3 euler = rot.eulerAngles;

            Assert.AreEqual(IsometricCameraMath.DefaultPitchDegrees, euler.x, 0.02f);
            Assert.AreEqual(IsometricCameraMath.DefaultYawDegrees, euler.y, 0.02f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, euler.z), 0.02f);
        }

        [Test]
        public void TryIntersectHorizontalPlane_IntersectsChestHeightPlaneAccurately()
        {
            Ray downwardRay = new Ray(new Vector3(-5f, 10.8f, -5f), new Vector3(0.5f, -1f, 0.5f).normalized);
            bool hit = IsometricCameraMath.TryIntersectHorizontalPlane(downwardRay, 0.8f, out Vector3 worldPoint);

            Assert.IsTrue(hit);
            Assert.AreEqual(0.8f, worldPoint.y, 0.0001f);
            Assert.AreEqual(0f, worldPoint.x, 0.001f);
            Assert.AreEqual(0f, worldPoint.z, 0.001f);

            Ray parallelRay = new Ray(new Vector3(0f, 5f, 0f), Vector3.right);
            Assert.IsFalse(IsometricCameraMath.TryIntersectHorizontalPlane(parallelRay, 0.8f, out _));

            Ray backwardRay = new Ray(new Vector3(0f, 5f, 0f), Vector3.up);
            Assert.IsFalse(IsometricCameraMath.TryIntersectHorizontalPlane(backwardRay, 0.8f, out _));
        }

        [Test]
        public void CalculateAimPeekOffset_StaysOnXZPlaneAndClampsToMaxDistance()
        {
            Vector3 target = new Vector3(1f, 0f, 2f);
            Vector3 farAim = new Vector3(101f, 0.8f, 2f);

            Vector3 offset = IsometricCameraMath.CalculateAimPeekOffset(target, farAim, 0.22f, 3.5f);

            Assert.AreEqual(0f, offset.y, 0.0001f);
            Assert.AreEqual(3.5f, offset.magnitude, 0.001f);
            Assert.AreEqual(3.5f, offset.x, 0.001f);
        }

        [Test]
        public void ConvertScreenInputToIsometricXZ_MapsCameraAxesAndNormalizes()
        {
            Vector3 upMove = IsometricCameraMath.ConvertScreenInputToIsometricXZ(new Vector2(0f, 1f), 45f);
            Vector3 rightMove = IsometricCameraMath.ConvertScreenInputToIsometricXZ(new Vector2(1f, 0f), 45f);
            Vector3 diagMove = IsometricCameraMath.ConvertScreenInputToIsometricXZ(new Vector2(1f, 1f), 45f);

            Assert.AreEqual(0f, upMove.y, 0.0001f);
            Assert.Greater(upMove.x, 0.5f);
            Assert.Greater(upMove.z, 0.5f);
            Assert.AreEqual(1f, upMove.magnitude, 0.001f);

            Assert.AreEqual(0f, Vector3.Dot(upMove, rightMove), 0.001f);
            Assert.AreEqual(1f, diagMove.magnitude, 0.001f);
            Assert.AreEqual(Vector3.zero, IsometricCameraMath.ConvertScreenInputToIsometricXZ(Vector2.zero, 45f));
        }

        [Test]
        public void StepOcclusionFade_ClampsMinAlphaAndInterpolatesSmoothly()
        {
            // minAlpha 0.05는 하네스 하한 0.20으로 클램핑되어야 함
            float faded = IsometricCameraMath.StepOcclusionFade(1.0f, true, 0.05f, 10f, 5f, 0.5f);
            Assert.AreEqual(IsometricCameraMath.MinOcclusionAlpha, faded, 0.001f);

            // minAlpha 0.80은 하네스 상한 0.35로 클램핑되어야 함
            float capped = IsometricCameraMath.StepOcclusionFade(1.0f, true, 0.80f, 10f, 5f, 0.5f);
            Assert.AreEqual(IsometricCameraMath.MaxOcclusionAlpha, capped, 0.001f);

            // 가림 해제 시 1.0으로 점진 복원
            float restored = IsometricCameraMath.StepOcclusionFade(0.28f, false, 0.28f, 7f, 2.0f, 0.25f);
            Assert.AreEqual(0.78f, restored, 0.001f);
        }
    }
}
