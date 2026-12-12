using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcherCraftor.Player
{
    /// <summary>
    /// 대시 충전 횟수 및 재충전 속도에 영향을 주는 모디파이어 출처 구분
    /// </summary>
    public enum DashChargeModifierCategory
    {
        Item = 0,
        Skill = 1,
        Buff = 2
    }

    /// <summary>
    /// 아이템·스킬·버프가 대시 최대 충전 횟수 및 재충전 속도를 확장할 때 사용하는 모디파이어 정의
    /// </summary>
    [Serializable]
    public readonly struct DashChargeModifier
    {
        public readonly string sourceId;
        public readonly DashChargeModifierCategory category;
        public readonly int bonusMaxCharges;
        public readonly float rechargeTimeMultiplier;

        public DashChargeModifier(
            string sourceId,
            DashChargeModifierCategory category,
            int bonusMaxCharges,
            float rechargeTimeMultiplier = 1f)
        {
            this.sourceId = sourceId;
            this.category = category;
            this.bonusMaxCharges = bonusMaxCharges;
            this.rechargeTimeMultiplier = Mathf.Max(0.1f, rechargeTimeMultiplier);
        }
    }

    /// <summary>
    /// HUD 및 외부 시스템에 전달하는 대시 충전 상태 스냅샷
    /// </summary>
    public readonly struct DashChargeSnapshot
    {
        public readonly int currentCharges;
        public readonly int maxCharges;
        public readonly float nextChargeProgress;
        public readonly float remainingRechargeTime;
        public readonly bool isDashing;

        public DashChargeSnapshot(
            int currentCharges,
            int maxCharges,
            float nextChargeProgress,
            float remainingRechargeTime,
            bool isDashing)
        {
            this.currentCharges = currentCharges;
            this.maxCharges = maxCharges;
            this.nextChargeProgress = nextChargeProgress;
            this.remainingRechargeTime = remainingRechargeTime;
            this.isDashing = isDashing;
        }
    }

    /// <summary>
    /// Unity 엔진 의존성 없이 EditMode에서 검증 가능한 순수 C# 다중 대시 충전 및 모디파이어 도메인 모델
    /// </summary>
    public class DashChargeCore
    {
        public const int DefaultBaseMaxCharges = 2;
        public const int MinMaxCharges = 1;
        public const int MaxAllowedCharges = 8;
        public const float MinRechargeDuration = 0.15f;

        private int baseMaxCharges;
        private float baseRechargeDuration;
        private int currentCharges;
        private float rechargeElapsed;

        private readonly List<DashChargeModifier> modifiers = new List<DashChargeModifier>();
        private int cachedMaxCharges;
        private float cachedEffectiveRechargeDuration;

        public int BaseMaxCharges => baseMaxCharges;
        public int MaxCharges => cachedMaxCharges;
        public int CurrentCharges => currentCharges;
        public float BaseRechargeDuration => baseRechargeDuration;
        public float EffectiveRechargeDuration => cachedEffectiveRechargeDuration;
        public float RechargeElapsed => rechargeElapsed;

        public bool HasAvailableCharge => currentCharges > 0;
        public bool IsRecharging => currentCharges < cachedMaxCharges;

        public float NextChargeProgress => currentCharges >= cachedMaxCharges
            ? 1f
            : Mathf.Clamp01(rechargeElapsed / cachedEffectiveRechargeDuration);

        public float RemainingRechargeTime => currentCharges >= cachedMaxCharges
            ? 0f
            : Mathf.Max(0f, cachedEffectiveRechargeDuration - rechargeElapsed);

        public DashChargeCore(int baseMaxCharges = DefaultBaseMaxCharges, float baseRechargeDuration = 0.9f)
        {
            this.baseMaxCharges = Mathf.Clamp(baseMaxCharges, MinMaxCharges, MaxAllowedCharges);
            this.baseRechargeDuration = Mathf.Max(MinRechargeDuration, baseRechargeDuration);
            RecalculateLimits();
            currentCharges = cachedMaxCharges;
            rechargeElapsed = 0f;
        }

        public DashChargeSnapshot CreateSnapshot(bool isDashing = false)
        {
            return new DashChargeSnapshot(
                currentCharges,
                cachedMaxCharges,
                NextChargeProgress,
                RemainingRechargeTime,
                isDashing);
        }

        public bool TryConsumeCharge()
        {
            if (currentCharges <= 0)
            {
                return false;
            }

            currentCharges--;
            return true;
        }

        /// <summary>
        /// 경과 시간을 반영해 대시 충전을 진행합니다. 1회 이상 충전이 완료된 프레임에만 true를 반환합니다.
        /// </summary>
        public bool Tick(float deltaTime)
        {
            if (currentCharges >= cachedMaxCharges)
            {
                rechargeElapsed = 0f;
                return false;
            }

            if (deltaTime <= 0f)
            {
                return false;
            }

            rechargeElapsed += deltaTime;
            bool chargeCompleted = false;

            while (currentCharges < cachedMaxCharges && rechargeElapsed >= cachedEffectiveRechargeDuration)
            {
                rechargeElapsed -= cachedEffectiveRechargeDuration;
                currentCharges++;
                chargeCompleted = true;
            }

            if (currentCharges >= cachedMaxCharges)
            {
                rechargeElapsed = 0f;
            }

            return chargeCompleted;
        }

        public void SetBaseConfig(int newBaseMaxCharges, float newBaseRechargeDuration, bool refillToMax = false)
        {
            baseMaxCharges = Mathf.Clamp(newBaseMaxCharges, MinMaxCharges, MaxAllowedCharges);
            baseRechargeDuration = Mathf.Max(MinRechargeDuration, newBaseRechargeDuration);
            RecalculateLimits();

            if (refillToMax)
            {
                currentCharges = cachedMaxCharges;
                rechargeElapsed = 0f;
            }
            else if (currentCharges > cachedMaxCharges)
            {
                currentCharges = cachedMaxCharges;
                rechargeElapsed = 0f;
            }
        }

        public bool SetModifier(
            string sourceId,
            DashChargeModifierCategory category,
            int bonusMaxCharges,
            float rechargeTimeMultiplier = 1f,
            bool grantAddedChargesImmediately = false)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                return false;
            }

            int previousMax = cachedMaxCharges;
            var newModifier = new DashChargeModifier(sourceId, category, bonusMaxCharges, rechargeTimeMultiplier);

            int existingIndex = -1;
            for (int i = 0; i < modifiers.Count; i++)
            {
                if (string.Equals(modifiers[i].sourceId, sourceId, StringComparison.Ordinal))
                {
                    existingIndex = i;
                    break;
                }
            }

            if (existingIndex >= 0)
            {
                modifiers[existingIndex] = newModifier;
            }
            else
            {
                modifiers.Add(newModifier);
            }

            RecalculateLimits();

            if (grantAddedChargesImmediately && cachedMaxCharges > previousMax)
            {
                int added = cachedMaxCharges - previousMax;
                currentCharges = Mathf.Min(cachedMaxCharges, currentCharges + added);
            }

            if (currentCharges >= cachedMaxCharges)
            {
                currentCharges = cachedMaxCharges;
                rechargeElapsed = 0f;
            }

            return true;
        }

        public bool RemoveModifier(string sourceId)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                return false;
            }

            for (int i = 0; i < modifiers.Count; i++)
            {
                if (string.Equals(modifiers[i].sourceId, sourceId, StringComparison.Ordinal))
                {
                    modifiers.RemoveAt(i);
                    RecalculateLimits();
                    if (currentCharges >= cachedMaxCharges)
                    {
                        currentCharges = cachedMaxCharges;
                        rechargeElapsed = 0f;
                    }
                    return true;
                }
            }

            return false;
        }

        public int ClearModifiersByCategory(DashChargeModifierCategory category)
        {
            int removedCount = 0;
            for (int i = modifiers.Count - 1; i >= 0; i--)
            {
                if (modifiers[i].category == category)
                {
                    modifiers.RemoveAt(i);
                    removedCount++;
                }
            }

            if (removedCount > 0)
            {
                RecalculateLimits();
                if (currentCharges >= cachedMaxCharges)
                {
                    currentCharges = cachedMaxCharges;
                    rechargeElapsed = 0f;
                }
            }

            return removedCount;
        }

        public int GetBonusChargesByCategory(DashChargeModifierCategory category)
        {
            int sum = 0;
            for (int i = 0; i < modifiers.Count; i++)
            {
                if (modifiers[i].category == category)
                {
                    sum += modifiers[i].bonusMaxCharges;
                }
            }
            return sum;
        }

        public int GetTotalBonusCharges()
        {
            int sum = 0;
            for (int i = 0; i < modifiers.Count; i++)
            {
                sum += modifiers[i].bonusMaxCharges;
            }
            return sum;
        }

        public void RefillCharges(int amount)
        {
            if (amount <= 0) return;

            currentCharges = Mathf.Min(cachedMaxCharges, currentCharges + amount);
            if (currentCharges >= cachedMaxCharges)
            {
                rechargeElapsed = 0f;
            }
        }

        public void RefillAll()
        {
            currentCharges = cachedMaxCharges;
            rechargeElapsed = 0f;
        }

        private void RecalculateLimits()
        {
            int bonusSum = 0;
            float rechargeMultiplierProduct = 1f;

            for (int i = 0; i < modifiers.Count; i++)
            {
                bonusSum += modifiers[i].bonusMaxCharges;
                rechargeMultiplierProduct *= Mathf.Max(0.1f, modifiers[i].rechargeTimeMultiplier);
            }

            cachedMaxCharges = Mathf.Clamp(baseMaxCharges + bonusSum, MinMaxCharges, MaxAllowedCharges);
            cachedEffectiveRechargeDuration = Mathf.Max(MinRechargeDuration, baseRechargeDuration * rechargeMultiplierProduct);
        }
    }
}
