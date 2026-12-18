using UnityEngine;

namespace ArcherCraftor.UI
{
    /// <summary>
    /// 몬스터 월드 체력바 비율, 좌측 정렬 Transform, 피격 잔상 보간을 계산하는 순수 C# 유틸리티
    /// </summary>
    public static class EnemyHealthBarMath
    {
        public static float CalculateHealthRatio(float currentHealth, float maxHealth)
        {
            if (maxHealth <= 0f)
            {
                return 0f;
            }

            return Mathf.Clamp01(currentHealth / maxHealth);
        }

        public static void CalculateLeftAlignedBarTransform(
            float ratio,
            float fullWidth,
            float barHeight,
            float localZ,
            out Vector3 localPosition,
            out Vector3 localScale)
        {
            float clamped = Mathf.Clamp01(ratio);
            float safeWidth = Mathf.Max(0f, fullWidth);
            float safeHeight = Mathf.Max(0f, barHeight);
            float width = safeWidth * clamped;

            localPosition = new Vector3(-safeWidth * 0.5f + width * 0.5f, 0f, localZ);
            localScale = new Vector3(width, safeHeight, 1f);
        }

        public static void StepDamageTrail(
            float targetRatio,
            ref float trailRatio,
            ref float delayTimer,
            float trailSpeed,
            float deltaTime)
        {
            float clampedTarget = Mathf.Clamp01(targetRatio);
            if (trailRatio <= clampedTarget)
            {
                trailRatio = clampedTarget;
                delayTimer = 0f;
                return;
            }

            float dt = Mathf.Max(0f, deltaTime);
            if (delayTimer > 0f)
            {
                delayTimer = Mathf.Max(0f, delayTimer - dt);
                return;
            }

            trailRatio = Mathf.MoveTowards(trailRatio, clampedTarget, Mathf.Max(0.01f, trailSpeed) * dt);
        }
    }
}
