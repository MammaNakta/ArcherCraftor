using UnityEngine;
using ArcherCraftor.Combat;
using ArcherCraftor.Core;
using ArcherCraftor.Crafting;

namespace ArcherCraftor.Enemy
{
    /// <summary>
    /// 3D XZ 평면에서 카이팅 거리를 유지하며 탄막을 발사하고 군중 제어(넉백/기절/둔화/빙결) 및 재료 드롭을 처리하는 적 AI
    /// </summary>
    [RequireComponent(typeof(EnemyBulletEmitter), typeof(Rigidbody))]
    public class EnemyAI : MonoBehaviour, ICrowdControlTarget
    {
        public enum AttackPattern
        {
            AimShot,
            SpreadShot,
            RingBurst
        }

        [Header("Detection & Movement (3D XZ)")]
        [SerializeField] private bool isStationary;
        [SerializeField] private float detectionRadius = 16f;
        [SerializeField] private float attackRadius = 12f;
        [SerializeField] private float keepDistance = 6f;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float targetAimHeight = IsometricCameraMath.DefaultAimPlaneHeight;

        [Header("Combat Patterns")]
        [SerializeField] private float attackInterval = 2.0f;
        [SerializeField] private AttackPattern defaultPattern = AttackPattern.SpreadShot;

        [Header("Attack Timing & Projectile")]
        [SerializeField] private float attackWindupDuration = 0f;
        [SerializeField] private float attackFirePoseDuration = 0f;
        [SerializeField] private float bulletSpeed = 10f;

        [Header("Directional & Attack Visual Sprites")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite frontIdleSprite;
        [SerializeField] private Sprite backIdleSprite;
        [SerializeField] private Sprite attackWindupSprite;
        [SerializeField] private Sprite attackFireSprite;
        [SerializeField] private float scaleResponseSpeed = 14f;

        [Header("Loot Drop")]
        [SerializeField] private GameObject pickupPrefab;
        [SerializeField] private ResourceType dropResourceType = ResourceType.FlameBerry;

        [Header("Hit Feedback")]
        [Tooltip("피격 시 몬스터 스프라이트 플래시 지속 시간(초)")]
        [Range(0.02f, 0.5f)]
        [SerializeField] private float hitFlashDuration = 0.10f;
        [Tooltip("피격 시 몬스터 스프라이트에 적용할 플래시 색상")]
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.45f, 0.45f, 1f);

        private Transform playerTarget;
        private EnemyBulletEmitter emitter;
        private Rigidbody rb;
        private Camera mainCamera;
        private Health health;
        private Color baseColor = Color.white;
        private EnemySpitTimingCore attackTiming;
        private Vector3 spriteBaseLocalScale = Vector3.one;
        private bool facingBack;

        private float stunTimer;
        private float freezeTimer;
        private float slowTimer;
        private float slowMultiplier = 1f;
        private float hitFlashTimer;
        private float lastKnownHealth = -1f;
        private Vector3 knockbackVelocity;

        public EnemyVisualState CurrentVisualState => attackTiming != null ? attackTiming.VisualState : EnemyVisualState.Idle;

        public void SetTarget(Transform target)
        {
            playerTarget = target;
        }

        public void ConfigurePattern(AttackPattern pattern, ResourceType dropType)
        {
            defaultPattern = pattern;
            dropResourceType = dropType;
        }

        private void Awake()
        {
            emitter = GetComponent<EnemyBulletEmitter>();
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = isStationary
                ? RigidbodyConstraints.FreezeAll
                : RigidbodyConstraints.FreezeRotation;

            if (spriteRenderer == null)
            {
                Transform bodyTransform = transform.Find("VisualBillboard/BodySprite");
                if (bodyTransform != null)
                {
                    spriteRenderer = bodyTransform.GetComponent<SpriteRenderer>();
                }
                if (spriteRenderer == null)
                {
                    spriteRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            if (spriteRenderer != null)
            {
                baseColor = spriteRenderer.color;
                spriteBaseLocalScale = spriteRenderer.transform.localScale;
                if (frontIdleSprite == null) frontIdleSprite = spriteRenderer.sprite;
            }

            mainCamera = Camera.main;
            health = GetComponent<Health>();
            attackTiming = new EnemySpitTimingCore(attackInterval, attackWindupDuration, attackFirePoseDuration);
        }

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (playerTarget == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    playerTarget = player.transform;
                }
            }

            if (health != null)
            {
                lastKnownHealth = health.CurrentHealth;
                health.OnHealthChanged += HandleHealthChanged;
                health.OnDied += HandleEnemyDied;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnHealthChanged -= HandleHealthChanged;
                health.OnDied -= HandleEnemyDied;
            }
        }

        private void Update()
        {
            UpdateCrowdControlTimers();

            if (attackTiming == null)
            {
                attackTiming = new EnemySpitTimingCore(attackInterval, attackWindupDuration, attackFirePoseDuration);
            }

            bool isDisabled = playerTarget == null || freezeTimer > 0f || stunTimer > 0f;
            float dist = float.MaxValue;
            if (playerTarget != null)
            {
                Vector3 delta = playerTarget.position - transform.position;
                delta.y = 0f;
                dist = delta.magnitude;
            }

            if (!isDisabled && dist <= detectionRadius)
            {
                LookAtPlayer();
            }

            bool canAttack = !isDisabled && dist <= detectionRadius && dist <= attackRadius;
            EnemySpitStepResult step = attackTiming.Tick(Time.deltaTime, canAttack, isDisabled);
            if (step.ShouldEmitProjectile && playerTarget != null)
            {
                ExecuteAttack();
            }

            UpdateVisualSprite(step.State);
        }

        private void FixedUpdate()
        {
            if (isStationary)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            Vector3 horizontalVel = Vector3.zero;
            if (knockbackVelocity.sqrMagnitude > 0.05f)
            {
                horizontalVel = new Vector3(knockbackVelocity.x, 0f, knockbackVelocity.z);
                knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, Time.fixedDeltaTime * 9f);
            }
            else if (playerTarget != null && freezeTimer <= 0f && stunTimer <= 0f)
            {
                Vector3 toPlayer = playerTarget.position - transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                if (dist <= detectionRadius)
                {
                    float effectiveSpeed = moveSpeed * (slowTimer > 0f ? slowMultiplier : 1f);
                    Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.zero;

                    if (dist > keepDistance + 1f)
                    {
                        horizontalVel = dir * effectiveSpeed;
                    }
                    else if (dist < keepDistance - 1f)
                    {
                        horizontalVel = -dir * (effectiveSpeed * 0.7f);
                    }
                }
            }

            float verticalVel = 0f;
            if (TerrainElevationRegistry.HasSurfaces)
            {
                Vector3 nextXZ = transform.position + horizontalVel * Time.fixedDeltaTime;
                float targetGroundY = TerrainElevationRegistry.SampleGroundHeight(nextXZ);
                verticalVel = TerrainElevationMath.ComputeVerticalTrackingVelocity(transform.position.y, targetGroundY, Time.fixedDeltaTime);
            }

            rb.linearVelocity = new Vector3(horizontalVel.x, verticalVel, horizontalVel.z);
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (lastKnownHealth >= 0f && current < lastKnownHealth)
            {
                hitFlashTimer = hitFlashDuration;
            }
            lastKnownHealth = current;
        }

        private void UpdateCrowdControlTimers()
        {
            if (hitFlashTimer > 0f) hitFlashTimer -= Time.deltaTime;
            if (stunTimer > 0f) stunTimer -= Time.deltaTime;
            if (freezeTimer > 0f) freezeTimer -= Time.deltaTime;
            if (slowTimer > 0f)
            {
                slowTimer -= Time.deltaTime;
                if (slowTimer <= 0f) slowMultiplier = 1f;
            }

            if (spriteRenderer != null)
            {
                if (hitFlashTimer > 0f)
                    spriteRenderer.color = hitFlashColor;
                else if (freezeTimer > 0f)
                    spriteRenderer.color = new Color(0.45f, 0.85f, 1f);
                else if (stunTimer > 0f)
                    spriteRenderer.color = new Color(1f, 0.88f, 0.35f);
                else if (slowTimer > 0f)
                    spriteRenderer.color = Color.Lerp(baseColor, new Color(0.4f, 0.75f, 1f), 0.55f);
                else
                    spriteRenderer.color = baseColor;
            }
        }

        private void LookAtPlayer()
        {
            if (spriteRenderer == null || playerTarget == null) return;

            Vector3 toPlayer = playerTarget.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.0001f) return;

            Vector3 dir = toPlayer.normalized;

            if (mainCamera != null)
            {
                Vector3 camRight = mainCamera.transform.right;
                Vector3 camRightXZ = new Vector3(camRight.x, 0f, camRight.z);
                camRightXZ = camRightXZ.sqrMagnitude > 0.0001f ? camRightXZ.normalized : Vector3.right;

                Vector3 camForward = mainCamera.transform.forward;
                Vector3 camForwardXZ = new Vector3(camForward.x, 0f, camForward.z);
                camForwardXZ = camForwardXZ.sqrMagnitude > 0.0001f ? camForwardXZ.normalized : Vector3.forward;

                float projRight = Vector3.Dot(dir, camRightXZ);
                float projForward = Vector3.Dot(dir, camForwardXZ);

                if (projRight < -0.05f) spriteRenderer.flipX = true;
                else if (projRight > 0.05f) spriteRenderer.flipX = false;

                facingBack = projForward > 0.25f;
                return;
            }

            spriteRenderer.flipX = dir.x < 0f;
            facingBack = dir.z > 0.25f;
        }

        private void UpdateVisualSprite(EnemyVisualState state)
        {
            if (spriteRenderer == null) return;

            Sprite targetSprite = EnemySpitTimingCore.SelectSprite(
                state,
                facingBack,
                frontIdleSprite,
                backIdleSprite,
                attackWindupSprite,
                attackFireSprite);

            if (targetSprite != null && spriteRenderer.sprite != targetSprite)
            {
                spriteRenderer.sprite = targetSprite;
            }

            if (attackWindupDuration > 0f || attackFirePoseDuration > 0f)
            {
                Vector3 mult = EnemySpitTimingCore.GetVisualScaleMultiplier(state);
                Vector3 targetScale = new Vector3(
                    spriteBaseLocalScale.x * mult.x,
                    spriteBaseLocalScale.y * mult.y,
                    spriteBaseLocalScale.z * mult.z);
                spriteRenderer.transform.localScale = Vector3.Lerp(
                    spriteRenderer.transform.localScale,
                    targetScale,
                    Time.deltaTime * scaleResponseSpeed);
            }
        }

        private void ExecuteAttack()
        {
            Vector3 targetPos = new Vector3(playerTarget.position.x, playerTarget.position.y + targetAimHeight, playerTarget.position.z);
            switch (defaultPattern)
            {
                case AttackPattern.AimShot:
                    emitter.FireAimShot(targetPos, bulletSpeed);
                    break;
                case AttackPattern.SpreadShot:
                    emitter.FireSpread(targetPos, count: 5, spreadAngle: 40f, bulletSpeed: bulletSpeed);
                    break;
                case AttackPattern.RingBurst:
                    emitter.FireRing(bulletCount: 14, bulletSpeed: bulletSpeed);
                    break;
            }
        }

        private void HandleEnemyDied()
        {
            Core.GameManager.Instance?.AddEnemyKill();

            if (pickupPrefab != null)
            {
                Vector3 dropPos = new Vector3(transform.position.x, transform.position.y + 0.35f, transform.position.z);
                GameObject drop = Instantiate(pickupPrefab, dropPos, Quaternion.identity);
                if (drop.TryGetComponent<PickupResource2D>(out var pickup))
                {
                    pickup.Configure(dropResourceType, 2);
                }
            }
        }

        public void ApplyKnockback(Vector3 impulse)
        {
            if (isStationary) return;
            knockbackVelocity = new Vector3(impulse.x, 0f, impulse.z);
        }

        public void ApplyStun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        public void ApplySlow(float speedMultiplier, float duration)
        {
            slowMultiplier = Mathf.Min(slowMultiplier, Mathf.Clamp(speedMultiplier, 0.1f, 1f));
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyFreeze(float duration)
        {
            freezeTimer = Mathf.Max(freezeTimer, duration);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRadius);
        }
    }
}
