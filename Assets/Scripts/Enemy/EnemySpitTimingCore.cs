using UnityEngine;

namespace ArcherCraftor.Enemy
{
    public enum EnemyVisualState
    {
        Idle,
        Windup,
        Fire
    }

    public struct EnemySpitStepResult
    {
        public bool ShouldEmitProjectile;
        public EnemyVisualState State;
    }

    /// <summary>
    /// 원거리 침 뱉기 공격의 대기(Idle) -> 준비(Windup) -> 발사(Fire) 타이밍과 스프라이트 선택을 제어하는 순수 C# 코어
    /// </summary>
    public sealed class EnemySpitTimingCore
    {
        private float attackInterval;
        private float windupDuration;
        private float firePoseDuration;
        private float cooldownTimer;
        private float phaseTimer;

        public EnemyVisualState VisualState { get; private set; }
        public float AttackInterval => attackInterval;
        public float WindupDuration => windupDuration;
        public float FirePoseDuration => firePoseDuration;
        public float CooldownRemaining => cooldownTimer;
        public float PhaseRemaining => phaseTimer;

        public EnemySpitTimingCore(float attackInterval, float windupDuration = 0f, float firePoseDuration = 0f)
        {
            Configure(attackInterval, windupDuration, firePoseDuration);
            Reset(0f);
        }

        public void Configure(float interval, float windup, float firePose)
        {
            attackInterval = Mathf.Max(0.05f, interval);
            windupDuration = Mathf.Max(0f, windup);
            firePoseDuration = Mathf.Max(0f, firePose);
        }

        public void Reset(float initialCooldown = 0f)
        {
            VisualState = EnemyVisualState.Idle;
            cooldownTimer = Mathf.Max(0f, initialCooldown);
            phaseTimer = 0f;
        }

        public EnemySpitStepResult Tick(float deltaTime, bool canAttack, bool isInterrupted)
        {
            var result = new EnemySpitStepResult
            {
                ShouldEmitProjectile = false,
                State = VisualState
            };

            if (isInterrupted)
            {
                if (VisualState != EnemyVisualState.Idle)
                {
                    VisualState = EnemyVisualState.Idle;
                    phaseTimer = 0f;
                }
                result.State = VisualState;
                return result;
            }

            float dt = Mathf.Max(0f, deltaTime);

            switch (VisualState)
            {
                case EnemyVisualState.Idle:
                    if (!canAttack)
                    {
                        break;
                    }

                    cooldownTimer -= dt;
                    if (cooldownTimer <= 0f)
                    {
                        if (windupDuration > 0f)
                        {
                            VisualState = EnemyVisualState.Windup;
                            phaseTimer = windupDuration;
                        }
                        else
                        {
                            result.ShouldEmitProjectile = true;
                            cooldownTimer = attackInterval;
                            if (firePoseDuration > 0f)
                            {
                                VisualState = EnemyVisualState.Fire;
                                phaseTimer = firePoseDuration;
                            }
                        }
                    }
                    break;

                case EnemyVisualState.Windup:
                    phaseTimer -= dt;
                    if (phaseTimer <= 0f)
                    {
                        result.ShouldEmitProjectile = true;
                        cooldownTimer = attackInterval;
                        if (firePoseDuration > 0f)
                        {
                            VisualState = EnemyVisualState.Fire;
                            phaseTimer = firePoseDuration;
                        }
                        else
                        {
                            VisualState = EnemyVisualState.Idle;
                            phaseTimer = 0f;
                        }
                    }
                    break;

                case EnemyVisualState.Fire:
                    phaseTimer -= dt;
                    if (phaseTimer <= 0f)
                    {
                        VisualState = EnemyVisualState.Idle;
                        phaseTimer = 0f;
                    }
                    break;
            }

            result.State = VisualState;
            return result;
        }

        public static Sprite SelectSprite(
            EnemyVisualState state,
            bool facingBack,
            Sprite frontIdle,
            Sprite backIdle,
            Sprite windupSprite,
            Sprite fireSprite)
        {
            if (state == EnemyVisualState.Windup && windupSprite != null)
            {
                return windupSprite;
            }

            if (state == EnemyVisualState.Fire && fireSprite != null)
            {
                return fireSprite;
            }

            if (facingBack && backIdle != null)
            {
                return backIdle;
            }

            return frontIdle;
        }

        public static Vector3 GetVisualScaleMultiplier(EnemyVisualState state)
        {
            switch (state)
            {
                case EnemyVisualState.Windup:
                    return new Vector3(1.06f, 0.95f, 1f);
                case EnemyVisualState.Fire:
                    return new Vector3(1.09f, 0.93f, 1f);
                default:
                    return Vector3.one;
            }
        }
    }
}
