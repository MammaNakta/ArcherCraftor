using UnityEngine;

namespace ArcherCraftor.Core
{
    /// <summary>
    /// 고정 아이소메트릭 시점 회전/오프셋, 가슴 높이 Aim Plane 교차, Aim Peek, WASD 투영, Occlusion Fade 보간 순수 C# 수식 유틸리티
    /// </summary>
    public static class IsometricCameraMath
    {
        public const float DefaultPitchDegrees = 35.264f;
        public const float DefaultYawDegrees = 45f;
        public const float DefaultAimPlaneHeight = 0.8f;
        public const float MinOcclusionAlpha = 0.20f;
        public const float MaxOcclusionAlpha = 0.35f;

        public static Quaternion GetFixedIsometricRotation(
            float pitchDegrees = DefaultPitchDegrees,
            float yawDegrees = DefaultYawDegrees)
        {
            return Quaternion.Euler(pitchDegrees, yawDegrees, 0f);
        }

        public static Vector3 GetCameraOffset(
            float pitchDegrees = DefaultPitchDegrees,
            float yawDegrees = DefaultYawDegrees,
            float distance = 28f)
        {
            float clampedDistance = Mathf.Max(0.1f, distance);
            return GetFixedIsometricRotation(pitchDegrees, yawDegrees) * new Vector3(0f, 0f, -clampedDistance);
        }

        /// <summary>
        /// 레이와 수평 평면(Y = planeHeight)의 교점을 계산합니다. 평행하거나 카메라 뒤쪽 교차면 false를 반환합니다.
        /// </summary>
        public static bool TryIntersectHorizontalPlane(Ray ray, float planeHeight, out Vector3 worldPoint)
        {
            float denom = ray.direction.y;
            if (Mathf.Abs(denom) < 1e-5f)
            {
                worldPoint = Vector3.zero;
                return false;
            }

            float t = (planeHeight - ray.origin.y) / denom;
            if (t < 0f)
            {
                worldPoint = Vector3.zero;
                return false;
            }

            worldPoint = ray.origin + ray.direction * t;
            worldPoint.y = planeHeight;
            return true;
        }

        /// <summary>
        /// 타깃 대비 조준점의 XZ 평면 오프셋(y = 0)을 계산해 maxPeekDistance 이내로 클램핑합니다.
        /// </summary>
        public static Vector3 CalculateAimPeekOffset(
            Vector3 targetPosition,
            Vector3 aimWorldPoint,
            float aimPeekMultiplier,
            float maxPeekDistance)
        {
            Vector3 deltaXZ = new Vector3(
                aimWorldPoint.x - targetPosition.x,
                0f,
                aimWorldPoint.z - targetPosition.z);

            Vector3 scaled = deltaXZ * Mathf.Max(0f, aimPeekMultiplier);
            float maxDist = Mathf.Max(0f, maxPeekDistance);
            if (scaled.sqrMagnitude > maxDist * maxDist)
            {
                scaled = scaled.normalized * maxDist;
            }
            scaled.y = 0f;
            return scaled;
        }

        /// <summary>
        /// 화면 기준 2D 입력(X: 좌우, Y: 상하)을 고정 아이소메트릭 카메라 Yaw 기준 XZ 이동 벡터로 변환합니다.
        /// </summary>
        public static Vector3 ConvertScreenInputToIsometricXZ(
            Vector2 input,
            float cameraYawDegrees = DefaultYawDegrees)
        {
            if (input.sqrMagnitude < 1e-6f)
            {
                return Vector3.zero;
            }

            Quaternion yawRotation = Quaternion.Euler(0f, cameraYawDegrees, 0f);
            Vector3 forwardXZ = yawRotation * Vector3.forward;
            Vector3 rightXZ = yawRotation * Vector3.right;

            Vector3 move = (rightXZ * input.x) + (forwardXZ * input.y);
            move.y = 0f;
            return move.sqrMagnitude > 1e-6f ? move.normalized : Vector3.zero;
        }

        /// <summary>
        /// 가림 상태에 따라 현재 알파를 [0.20, 0.35] 허용 최소치 ~ 1.0 사이로 부드럽게 보간합니다.
        /// </summary>
        public static float StepOcclusionFade(
            float currentAlpha,
            bool isOccluding,
            float minAlpha,
            float fadeOutSpeed,
            float fadeInSpeed,
            float deltaTime)
        {
            float clampedMin = Mathf.Clamp(minAlpha, MinOcclusionAlpha, MaxOcclusionAlpha);
            float target = isOccluding ? clampedMin : 1f;
            float speed = isOccluding ? Mathf.Max(0.01f, fadeOutSpeed) : Mathf.Max(0.01f, fadeInSpeed);
            return Mathf.MoveTowards(Mathf.Clamp01(currentAlpha), target, speed * Mathf.Max(0f, deltaTime));
        }
    }
}
