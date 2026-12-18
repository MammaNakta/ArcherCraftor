using NUnit.Framework;
using UnityEngine;
using ArcherCraftor.Enemy;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class EnemySpitTimingTests
    {
        private Sprite frontSprite;
        private Sprite backSprite;
        private Sprite windupSprite;
        private Sprite fireSprite;

        [SetUp]
        public void SetUp()
        {
            Rect rect = new Rect(0f, 0f, 4f, 4f);
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            frontSprite = Sprite.Create(Texture2D.whiteTexture, rect, pivot, 100f);
            backSprite = Sprite.Create(Texture2D.whiteTexture, rect, pivot, 100f);
            windupSprite = Sprite.Create(Texture2D.whiteTexture, rect, pivot, 100f);
            fireSprite = Sprite.Create(Texture2D.whiteTexture, rect, pivot, 100f);
        }

        [TearDown]
        public void TearDown()
        {
            if (frontSprite != null) Object.DestroyImmediate(frontSprite);
            if (backSprite != null) Object.DestroyImmediate(backSprite);
            if (windupSprite != null) Object.DestroyImmediate(windupSprite);
            if (fireSprite != null) Object.DestroyImmediate(fireSprite);
        }

        [Test]
        public void WindupThenFire_EmitsProjectileOnlyAtWindupCompletion()
        {
            var core = new EnemySpitTimingCore(attackInterval: 3.0f, windupDuration: 0.45f, firePoseDuration: 0.30f);

            // 최초 쿨다운 0 -> 사거리 내 진입 시 즉시 Windup 진입 (아직 발사 안 함)
            EnemySpitStepResult enterWindup = core.Tick(0.016f, canAttack: true, isInterrupted: false);
            Assert.IsFalse(enterWindup.ShouldEmitProjectile);
            Assert.AreEqual(EnemyVisualState.Windup, enterWindup.State);

            // Windup 진행 중
            EnemySpitStepResult midWindup = core.Tick(0.20f, canAttack: true, isInterrupted: false);
            Assert.IsFalse(midWindup.ShouldEmitProjectile);
            Assert.AreEqual(EnemyVisualState.Windup, midWindup.State);

            // Windup 완료 시 정확히 1회 발사 후 Fire 포즈 전이
            EnemySpitStepResult fireStep = core.Tick(0.26f, canAttack: true, isInterrupted: false);
            Assert.IsTrue(fireStep.ShouldEmitProjectile, "Windup 종료 시점에 투사체를 정확히 1회 발사해야 합니다.");
            Assert.AreEqual(EnemyVisualState.Fire, fireStep.State);

            // Fire 포즈 유지 중 추가 발사 없음
            EnemySpitStepResult holdFire = core.Tick(0.15f, canAttack: true, isInterrupted: false);
            Assert.IsFalse(holdFire.ShouldEmitProjectile);
            Assert.AreEqual(EnemyVisualState.Fire, holdFire.State);

            // Fire 포즈 종료 후 Idle 복귀
            EnemySpitStepResult backToIdle = core.Tick(0.20f, canAttack: true, isInterrupted: false);
            Assert.IsFalse(backToIdle.ShouldEmitProjectile);
            Assert.AreEqual(EnemyVisualState.Idle, backToIdle.State);
            Assert.Greater(core.CooldownRemaining, 2.5f);
        }

        [Test]
        public void ZeroWindup_FiresImmediatelyForLegacyEnemyCompatibility()
        {
            var core = new EnemySpitTimingCore(attackInterval: 5.0f, windupDuration: 0f, firePoseDuration: 0f);

            EnemySpitStepResult step = core.Tick(0.016f, canAttack: true, isInterrupted: false);

            Assert.IsTrue(step.ShouldEmitProjectile);
            Assert.AreEqual(EnemyVisualState.Idle, step.State);
            Assert.AreEqual(5.0f, core.CooldownRemaining, 0.001f);
        }

        [Test]
        public void InterruptDuringWindup_ResetsToIdleWithoutFiring()
        {
            var core = new EnemySpitTimingCore(attackInterval: 3.0f, windupDuration: 0.45f, firePoseDuration: 0.30f);

            core.Tick(0.016f, canAttack: true, isInterrupted: false);
            Assert.AreEqual(EnemyVisualState.Windup, core.VisualState);

            EnemySpitStepResult interrupted = core.Tick(0.50f, canAttack: true, isInterrupted: true);
            Assert.IsFalse(interrupted.ShouldEmitProjectile, "빙결/기절로 중단되면 투사체를 발사하지 않아야 합니다.");
            Assert.AreEqual(EnemyVisualState.Idle, interrupted.State);
            Assert.AreEqual(0f, core.PhaseRemaining, 0.001f);
        }

        [Test]
        public void SelectSprite_ChoosesAttackAndDirectionalSpritesWithFallbacks()
        {
            Assert.AreSame(windupSprite, EnemySpitTimingCore.SelectSprite(
                EnemyVisualState.Windup, facingBack: true, frontSprite, backSprite, windupSprite, fireSprite));
            Assert.AreSame(fireSprite, EnemySpitTimingCore.SelectSprite(
                EnemyVisualState.Fire, facingBack: true, frontSprite, backSprite, windupSprite, fireSprite));
            Assert.AreSame(backSprite, EnemySpitTimingCore.SelectSprite(
                EnemyVisualState.Idle, facingBack: true, frontSprite, backSprite, windupSprite, fireSprite));
            Assert.AreSame(frontSprite, EnemySpitTimingCore.SelectSprite(
                EnemyVisualState.Idle, facingBack: false, frontSprite, backSprite, windupSprite, fireSprite));

            // Null 폴백 검증
            Assert.AreSame(frontSprite, EnemySpitTimingCore.SelectSprite(
                EnemyVisualState.Idle, facingBack: true, frontSprite, backIdle: null, windupSprite, fireSprite));
            Assert.AreSame(backSprite, EnemySpitTimingCore.SelectSprite(
                EnemyVisualState.Windup, facingBack: true, frontSprite, backSprite, windupSprite: null, fireSprite));
        }

        [Test]
        public void VisualScaleMultiplier_DiffersByAttackPhase()
        {
            Vector3 idleScale = EnemySpitTimingCore.GetVisualScaleMultiplier(EnemyVisualState.Idle);
            Vector3 windupScale = EnemySpitTimingCore.GetVisualScaleMultiplier(EnemyVisualState.Windup);
            Vector3 fireScale = EnemySpitTimingCore.GetVisualScaleMultiplier(EnemyVisualState.Fire);

            Assert.AreEqual(Vector3.one, idleScale);
            Assert.Greater(windupScale.x, 1f);
            Assert.Less(windupScale.y, 1f);
            Assert.Greater(fireScale.x, windupScale.x);
            Assert.Less(fireScale.y, windupScale.y);
        }
    }
}
