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

            // minAlpha 0.85는 하네스 상한 0.70으로 클램핑되어야 함
            float capped = IsometricCameraMath.StepOcclusionFade(1.0f, true, 0.85f, 10f, 5f, 0.5f);
            Assert.AreEqual(IsometricCameraMath.MaxOcclusionAlpha, capped, 0.001f);

            // 기본 권장 불투명도 0.50은 클램핑 없이 그대로 도달해야 함
            float defaultFaded = IsometricCameraMath.StepOcclusionFade(1.0f, true, IsometricCameraMath.DefaultOcclusionAlpha, 10f, 5f, 0.5f);
            Assert.AreEqual(0.50f, defaultFaded, 0.001f);

            // 가림 해제 시 1.0으로 점진 복원
            float restored = IsometricCameraMath.StepOcclusionFade(0.50f, false, IsometricCameraMath.DefaultOcclusionAlpha, 7f, 2.0f, 0.25f);
            Assert.AreEqual(1.0f, restored, 0.001f);
        }

        [Test]
        public void IsOccluderInFrontOfTarget_DistinguishesFrontAndBehindAlongCameraForward()
        {
            Vector3 cameraForward = IsometricCameraMath.GetFixedIsometricRotation() * Vector3.forward;
            Vector3 targetPos = Vector3.zero;

            // 카메라 쪽(앞쪽, -cameraForward 방향)에 있는 프랍 -> true
            Vector3 frontPropPos = targetPos - cameraForward * 2.0f;
            Assert.IsTrue(IsometricCameraMath.IsOccluderInFrontOfTarget(frontPropPos, targetPos, cameraForward));

            // 타깃보다 뒤쪽(+cameraForward 방향)에 있는 프랍 -> false
            Vector3 behindPropPos = targetPos + cameraForward * 2.0f;
            Assert.IsFalse(IsometricCameraMath.IsOccluderInFrontOfTarget(behindPropPos, targetPos, cameraForward));
        }

        [Test]
        public void ExtractCameraPitchYaw_RecoversDefaultIsometricAngles()
        {
            Vector3 forward = IsometricCameraMath.GetFixedIsometricRotation() * Vector3.forward;
            IsometricCameraMath.ExtractCameraPitchYaw(forward, out float pitch, out float yaw);

            Assert.AreEqual(IsometricCameraMath.DefaultPitchDegrees, pitch, 0.02f);
            Assert.AreEqual(IsometricCameraMath.DefaultYawDegrees, yaw, 0.02f);
        }

        [Test]
        public void GetGroundShadowRotation_AlignsLocalAxesWithCameraXZ()
        {
            float yaw = IsometricCameraMath.DefaultYawDegrees;
            Quaternion shadowRot = IsometricCameraMath.GetGroundShadowRotation(yaw);
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);

            Vector3 expectedRight = yawRot * Vector3.right;
            Vector3 expectedForward = yawRot * Vector3.forward;

            Assert.AreEqual(1f, Vector3.Dot(shadowRot * Vector3.right, expectedRight), 0.001f);
            Assert.AreEqual(1f, Vector3.Dot(shadowRot * Vector3.up, expectedForward), 0.001f);
            Assert.AreEqual(1f, Vector3.Dot(shadowRot * Vector3.back, Vector3.up), 0.001f);
        }

        [Test]
        public void CalculateGroundShadowScale_MaintainsScreenAspectAcrossCameraPitches()
        {
            const float width = 2.4f;
            const float targetRatio = 0.44f;
            float[] pitches = { 25f, IsometricCameraMath.DefaultPitchDegrees, 55f };

            foreach (float pitch in pitches)
            {
                Vector3 scale = IsometricCameraMath.CalculateGroundShadowScale(width, targetRatio, pitch);
                float screenAspect = (scale.y * Mathf.Sin(pitch * Mathf.Deg2Rad)) / scale.x;

                Assert.AreEqual(width, scale.x, 0.0001f);
                Assert.AreEqual(targetRatio, screenAspect, 0.001f);
            }
        }

        [Test]
        public void CalculateBillboardRollDegrees_MatchesScreenProjectionAndSpriteOffset()
        {
            Quaternion camRot = IsometricCameraMath.GetFixedIsometricRotation();
            Vector3 camRight = camRot * Vector3.right;
            Vector3 camUp = camRot * Vector3.up;
            Vector3 forwardXZ = IsometricCameraMath.ConvertScreenInputToIsometricXZ(new Vector2(0f, 1f), IsometricCameraMath.DefaultYawDegrees);

            Assert.AreEqual(0f, IsometricCameraMath.CalculateBillboardRollDegrees(camRight, camRight, camUp, 0f), 0.01f);
            Assert.AreEqual(180f, Mathf.Abs(IsometricCameraMath.CalculateBillboardRollDegrees(camRight, camRight, camUp, 180f)), 0.01f);

            Assert.AreEqual(0f, IsometricCameraMath.CalculateBillboardRollDegrees(-camRight, camRight, camUp, 180f), 0.01f);

            Assert.AreEqual(90f, IsometricCameraMath.CalculateBillboardRollDegrees(forwardXZ, camRight, camUp, 0f), 0.01f);
            Assert.AreEqual(-90f, IsometricCameraMath.CalculateBillboardRollDegrees(forwardXZ, camRight, camUp, 180f), 0.01f);

            Assert.AreEqual(-90f, IsometricCameraMath.CalculateBillboardRollDegrees(-forwardXZ, camRight, camUp, 0f), 0.01f);
            Assert.AreEqual(90f, IsometricCameraMath.CalculateBillboardRollDegrees(-forwardXZ, camRight, camUp, 180f), 0.01f);
        }
    }
}
