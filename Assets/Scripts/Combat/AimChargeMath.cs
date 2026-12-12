using UnityEngine;

namespace ArcherCraftor.Combat
{
    /// <summary>
    /// 활 조준 각도, 사거리, 탄속, 대미지, 관통력 공식 (순수 C# 도메인 유틸리티)
    /// </summary>
    public static class AimChargeMath
    {
        public const float MaxSpreadAngleDegrees = 120f;
        public const float MinSpreadAngleDegrees = 0f;
        public const float PierceBonusThreshold = 0.85f;

        public static float CalculateSpreadAngle(float chargeRatio)
        {
            return Mathf.Lerp(MaxSpreadAngleDegrees, MinSpreadAngleDegrees, Mathf.Clamp01(chargeRatio));
        }

        /// <summary>
        /// 정규화 샘플(0~1)을 기반으로 차징 비율에 해당하는 부채꼴 범위 내 각도 오프셋(도)을 계산합니다.
        /// </summary>
        public static float SampleSpreadOffsetDegrees(float chargeRatio, float normalizedSample)
        {
            float spreadAngle = CalculateSpreadAngle(chargeRatio);
            if (spreadAngle <= 0f) return 0f;

            float halfSpread = spreadAngle * 0.5f;
            return Mathf.Lerp(-halfSpread, halfSpread, Mathf.Clamp01(normalizedSample));
        }

        /// <summary>
        /// 2D XY 평면에서 기준 방향 벡터를 지정 각도(도)만큼 회전시킨 정규화 벡터를 반환합니다.
        /// </summary>
        public static Vector2 RotateDirection2D(Vector2 direction, float angleDegrees)
        {
            Vector2 normalized = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            if (Mathf.Approximately(angleDegrees, 0f)) return normalized;

            float rad = angleDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(
                normalized.x * cos - normalized.y * sin,
                normalized.x * sin + normalized.y * cos);
        }

        /// <summary>
        /// 기준 조준 방향과 차징 비율에 따른 부채꼴 범위 내에서 랜덤 발사 방향을 반환합니다.
        /// </summary>
        public static Vector2 ApplyRandomSpread(Vector2 aimDirection, float chargeRatio)
        {
            float offsetDegrees = SampleSpreadOffsetDegrees(chargeRatio, Random.value);
            return RotateDirection2D(aimDirection, offsetDegrees);
        }

        /// <summary>
        /// 3D XZ 평면에서 기준 방향 벡터를 Y축 중심으로 지정 각도(도)만큼 회전시킨 정규화 벡터를 반환합니다.
        /// </summary>
        public static Vector3 RotateDirectionXZ(Vector3 direction, float angleDegrees)
        {
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            Vector3 normalized = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward;
            if (Mathf.Approximately(angleDegrees, 0f)) return normalized;

            float rad = angleDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector3(
                normalized.x * cos - normalized.z * sin,
                0f,
                normalized.x * sin + normalized.z * cos);
        }

        /// <summary>
        /// 3D XZ 평면에서 기준 조준 방향과 차징 비율에 따른 부채꼴 범위 내 랜덤 발사 방향을 반환합니다.
        /// </summary>
        public static Vector3 ApplyRandomSpreadXZ(Vector3 aimDirection, float chargeRatio)
        {
            float offsetDegrees = SampleSpreadOffsetDegrees(chargeRatio, Random.value);
            return RotateDirectionXZ(aimDirection, offsetDegrees);
        }

        public static float CalculateAimRange(float chargeRatio, float minRange = 6f, float maxRange = 22f)
        {
            return Mathf.Lerp(minRange, maxRange, Mathf.Clamp01(chargeRatio));
        }

        public static (float speed, float damage, int pierce) CalculateArrowSpecs(
            float chargeRatio,
            float baseSpeed = 25f,
            float baseDamage = 30f,
            int basePierce = 1)
        {
            float c = Mathf.Clamp01(chargeRatio);
            float speed = Mathf.Lerp(baseSpeed * 0.7f, baseSpeed * 1.5f, c);
            float damage = Mathf.Lerp(baseDamage * 0.5f, baseDamage * 2.2f, c);
            int pierce = basePierce + (c >= PierceBonusThreshold ? 2 : 0);
            return (speed, damage, pierce);
        }
    }

    /// <summary>
    /// 특수 화살(충격/서리 등)의 군중 제어 효과를 받는 대상 인터페이스
    /// </summary>
    public interface ICrowdControlTarget
    {
        void ApplyKnockback(Vector3 impulse);
        void ApplyStun(float duration);
        void ApplySlow(float speedMultiplier, float duration);
        void ApplyFreeze(float duration);
    }
}
