using UnityEngine;

namespace ArcherCraftor.Core
{
    /// <summary>
    /// 2.5D 계단식 고지대(타원형 평원) 및 오르막길(경사로) 높이 샘플링과 수직 추종 속도를 계산하는 순수 C# 유틸리티
    /// </summary>
    public static class TerrainElevationMath
    {
        public static bool EvaluateEllipticalPlateau(
            Vector3 worldPos,
            Vector3 center,
            Vector3 axisRight,
            Vector3 axisForward,
            float radiusRight,
            float radiusForward,
            float height,
            out float resultHeight)
        {
            Vector3 rightXZ = new Vector3(axisRight.x, 0f, axisRight.z);
            rightXZ = rightXZ.sqrMagnitude > 1e-6f ? rightXZ.normalized : Vector3.right;

            Vector3 forwardXZ = new Vector3(axisForward.x, 0f, axisForward.z);
            forwardXZ = forwardXZ.sqrMagnitude > 1e-6f ? forwardXZ.normalized : Vector3.forward;

            Vector3 delta = new Vector3(worldPos.x - center.x, 0f, worldPos.z - center.z);
            float localRight = Vector3.Dot(delta, rightXZ);
            float localForward = Vector3.Dot(delta, forwardXZ);

            float nx = localRight / Mathf.Max(0.01f, radiusRight);
            float nz = localForward / Mathf.Max(0.01f, radiusForward);

            if ((nx * nx) + (nz * nz) <= 1f)
            {
                resultHeight = height;
                return true;
            }

            resultHeight = 0f;
            return false;
        }

        public static bool EvaluateRamp(
            Vector3 worldPos,
            Vector3 startPos,
            Vector3 endPos,
            float width,
            float startHeight,
            float endHeight,
            out float resultHeight)
        {
            Vector3 ab = new Vector3(endPos.x - startPos.x, 0f, endPos.z - startPos.z);
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-5f)
            {
                resultHeight = 0f;
                return false;
            }

            Vector3 ap = new Vector3(worldPos.x - startPos.x, 0f, worldPos.z - startPos.z);
            float t = Vector3.Dot(ap, ab) / lenSq;
            if (t < 0f || t > 1f)
            {
                resultHeight = 0f;
                return false;
            }

            Vector3 dir = ab / Mathf.Sqrt(lenSq);
            Vector3 side = new Vector3(-dir.z, 0f, dir.x);
            float lateral = Mathf.Abs(Vector3.Dot(ap, side));
            float halfWidth = Mathf.Max(0.05f, width * 0.5f);

            if (lateral <= halfWidth)
            {
                resultHeight = Mathf.Lerp(startHeight, endHeight, t);
                return true;
            }

            resultHeight = 0f;
            return false;
        }

        public static float ComputeVerticalTrackingVelocity(
            float currentY,
            float targetY,
            float fixedDeltaTime,
            float maxVerticalSpeed = 24f)
        {
            if (fixedDeltaTime <= 1e-5f)
            {
                return 0f;
            }

            float delta = targetY - currentY;
            if (Mathf.Abs(delta) < 0.0005f)
            {
                return 0f;
            }

            float maxSpeed = Mathf.Abs(maxVerticalSpeed);
            return Mathf.Clamp(delta / fixedDeltaTime, -maxSpeed, maxSpeed);
        }
    }
}
