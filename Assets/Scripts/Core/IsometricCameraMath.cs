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
        public const float DefaultOcclusionAlpha = 0.50f;
        public const float MaxOcclusionAlpha = 0.70f;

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
        /// 가림 상태에 따라 현재 알파를 [0.20, 0.70] 허용 최소치 ~ 1.0 사이로 부드럽게 보간합니다.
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

        /// <summary>
        /// 카메라 전방(시선) 축 기준으로 가림 오브젝트가 타깃보다 카메라 쪽(앞쪽)에 위치하는지 판정합니다.
        /// </summary>
        public static bool IsOccluderInFrontOfTarget(
            Vector3 occluderWorldPos,
            Vector3 targetWorldPos,
            Vector3 cameraForward,
            float depthTolerance = 0.05f)
        {
            float depthDelta = Vector3.Dot(occluderWorldPos - targetWorldPos, cameraForward);
            return depthDelta <= depthTolerance;
        }

        /// <summary>
        /// 카메라 정면 방향 벡터에서 Pitch(하향 기울기)와 Yaw(수평 회전) 각도(도)를 추출합니다.
        /// </summary>
        public static void ExtractCameraPitchYaw(Vector3 cameraForward, out float pitchDegrees, out float yawDegrees)
        {
            if (cameraForward.sqrMagnitude < 1e-6f)
            {
                pitchDegrees = DefaultPitchDegrees;
                yawDegrees = DefaultYawDegrees;
                return;
            }

            Vector3 dir = cameraForward.normalized;
            pitchDegrees = Mathf.Asin(Mathf.Clamp(-dir.y, -1f, 1f)) * Mathf.Rad2Deg;

            float horizSqr = dir.x * dir.x + dir.z * dir.z;
            yawDegrees = horizSqr > 1e-6f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : DefaultYawDegrees;
        }

        /// <summary>
        /// 카메라 Yaw에 맞춰 바닥 그림자의 로컬 X축을 화면 수평, 로컬 Y축을 카메라 전방(깊이)에 정렬합니다.
        /// </summary>
        public static Quaternion GetGroundShadowRotation(float cameraYawDegrees = DefaultYawDegrees)
        {
            return Quaternion.Euler(90f, cameraYawDegrees, 0f);
        }

        /// <summary>
        /// 카메라 Pitch 기울기에서 화면상 목표 타원 비율(screenHeightRatio)을 유지하는 바닥 그림자 스케일을 계산합니다.
        /// </summary>
        public static Vector3 CalculateGroundShadowScale(
            float shadowWidth,
            float screenHeightRatio,
            float cameraPitchDegrees = DefaultPitchDegrees)
        {
            float width = Mathf.Max(0.05f, shadowWidth);
            float ratio = Mathf.Clamp(screenHeightRatio, 0.1f, 2f);
            float sinPitch = Mathf.Max(0.25f, Mathf.Sin(Mathf.Clamp(cameraPitchDegrees, 5f, 89f) * Mathf.Deg2Rad));
            float groundDepth = (width * ratio) / sinPitch;
            return new Vector3(width, groundDepth, 1f);
        }

        /// <summary>
        /// 카메라 Yaw 기준 우측/뒤쪽 오프셋을 적용한 바닥 그림자의 로컬 좌표를 계산합니다.
        /// </summary>
        public static Vector3 CalculateGroundShadowLocalPosition(
            float groundY,
            float castOffsetRight,
            float castOffsetBack,
            float cameraYawDegrees = DefaultYawDegrees)
        {
            Quaternion yawRotation = Quaternion.Euler(0f, cameraYawDegrees, 0f);
            Vector3 rightXZ = yawRotation * Vector3.right;
            Vector3 forwardXZ = yawRotation * Vector3.forward;

            Vector3 pos = (rightXZ * castOffsetRight) + (forwardXZ * castOffsetBack);
            pos.y = groundY;
            return pos;
        }

        /// <summary>
        /// 월드 이동 방향을 고정 아이소메트릭 카메라 화면 평면에 투영해 빌보드 Z축 롤 각도(도, [-180, 180))를 계산합니다.
        /// </summary>
        public static float CalculateBillboardRollDegrees(
            Vector3 worldDirection,
            Vector3 cameraRight,
            Vector3 cameraUp,
            float spriteForwardOffsetDegrees = 0f)
        {
            float screenX = Vector3.Dot(worldDirection, cameraRight);
            float screenY = Vector3.Dot(worldDirection, cameraUp);

            if (screenX * screenX + screenY * screenY < 1e-6f)
            {
                return Mathf.Repeat(spriteForwardOffsetDegrees + 180f, 360f) - 180f;
            }

            float screenAngle = Mathf.Atan2(screenY, screenX) * Mathf.Rad2Deg;
            float combined = screenAngle + spriteForwardOffsetDegrees;
            return Mathf.Repeat(combined + 180f, 360f) - 180f;
        }
    }
}
