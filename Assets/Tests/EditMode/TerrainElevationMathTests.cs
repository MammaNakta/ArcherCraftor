using NUnit.Framework;
using UnityEngine;
using ArcherCraftor.Core;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class TerrainElevationMathTests
    {
        [Test]
        public void EvaluateEllipticalPlateau_ReturnsHeightInsideAndZeroOutside()
        {
            Quaternion yaw = Quaternion.Euler(0f, IsometricCameraMath.DefaultYawDegrees, 0f);
            Vector3 axisR = yaw * Vector3.right;
            Vector3 axisF = yaw * Vector3.forward;
            Vector3 center = new Vector3(10f, 0f, -5f);

            Assert.IsTrue(TerrainElevationMath.EvaluateEllipticalPlateau(center, center, axisR, axisF, 12f, 8f, 2.4f, out float centerH));
            Assert.AreEqual(2.4f, centerH, 0.001f);

            Vector3 edgeInside = center + axisR * 11.5f;
            Assert.IsTrue(TerrainElevationMath.EvaluateEllipticalPlateau(edgeInside, center, axisR, axisF, 12f, 8f, 2.4f, out float edgeH));
            Assert.AreEqual(2.4f, edgeH, 0.001f);

            Vector3 outsideForward = center + axisF * 8.5f;
            Assert.IsFalse(TerrainElevationMath.EvaluateEllipticalPlateau(outsideForward, center, axisR, axisF, 12f, 8f, 2.4f, out float outH));
            Assert.AreEqual(0f, outH, 0.001f);
        }

        [Test]
        public void EvaluateRamp_InterpolatesLinearlyAlongLengthAndChecksWidth()
        {
            Vector3 start = new Vector3(0f, 0f, 0f);
            Vector3 end = new Vector3(10f, 0f, 0f);

            Assert.IsTrue(TerrainElevationMath.EvaluateRamp(new Vector3(0f, 0f, 0f), start, end, 6f, 0f, 2.4f, out float hStart));
            Assert.AreEqual(0f, hStart, 0.001f);

            Assert.IsTrue(TerrainElevationMath.EvaluateRamp(new Vector3(5f, 0f, 2.5f), start, end, 6f, 0f, 2.4f, out float hMid));
            Assert.AreEqual(1.2f, hMid, 0.001f);

            Assert.IsTrue(TerrainElevationMath.EvaluateRamp(new Vector3(10f, 0f, -2.5f), start, end, 6f, 0f, 2.4f, out float hEnd));
            Assert.AreEqual(2.4f, hEnd, 0.001f);

            Assert.IsFalse(TerrainElevationMath.EvaluateRamp(new Vector3(5f, 0f, 3.5f), start, end, 6f, 0f, 2.4f, out _));
            Assert.IsFalse(TerrainElevationMath.EvaluateRamp(new Vector3(-0.5f, 0f, 0f), start, end, 6f, 0f, 2.4f, out _));
            Assert.IsFalse(TerrainElevationMath.EvaluateRamp(new Vector3(10.5f, 0f, 0f), start, end, 6f, 0f, 2.4f, out _));
        }

        [Test]
        public void ComputeVerticalTrackingVelocity_ReturnsZeroWhenLevelAndClampsStep()
        {
            Assert.AreEqual(0f, TerrainElevationMath.ComputeVerticalTrackingVelocity(2.4f, 2.4f, 0.02f), 0.0001f);

            float velUp = TerrainElevationMath.ComputeVerticalTrackingVelocity(0f, 0.2f, 0.02f, 24f);
            Assert.AreEqual(10f, velUp, 0.01f);

            float velClamped = TerrainElevationMath.ComputeVerticalTrackingVelocity(0f, 5f, 0.02f, 24f);
            Assert.AreEqual(24f, velClamped, 0.001f);

            float velDownClamped = TerrainElevationMath.ComputeVerticalTrackingVelocity(5f, 0f, 0.02f, 24f);
            Assert.AreEqual(-24f, velDownClamped, 0.001f);
        }
    }
}
