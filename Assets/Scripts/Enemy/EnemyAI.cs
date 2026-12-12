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

        [Header("Loot Drop")]
        [SerializeField] private GameObject pickupPrefab;
        [SerializeField] private ResourceType dropResourceType = ResourceType.FlameBerry;

        private Transform playerTarget;
        private EnemyBulletEmitter emitter;
        private Rigidbody rb;
        private SpriteRenderer spriteRenderer;
        private Camera mainCamera;
        private Health health;
        private Color baseColor = Color.white;

        private float attackTimer;
        private float stunTimer;
        private float freezeTimer;
        private float slowTimer;
        private float slowMultiplier = 1f;
        private Vector3 knockbackVelocity;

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
                : (RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation);

            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;

            mainCamera = Camera.main;
            health = GetComponent<Health>();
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
                health.OnDied += HandleEnemyDied;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDied -= HandleEnemyDied;
            }
        }

        private void Update()
        {
            UpdateCrowdControlTimers();

            if (playerTarget == null || freezeTimer > 0f || stunTimer > 0f)
            {
                return;
            }

            Vector3 delta = playerTarget.position - transform.position;
            delta.y = 0f;
            float dist = delta.magnitude;

            if (dist <= detectionRadius)
            {
                LookAtPlayer();

                if (dist <= attackRadius)
                {
                    attackTimer -= Time.deltaTime;
                    if (attackTimer <= 0f)
                    {
                        ExecuteAttack();
                        attackTimer = attackInterval;
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            if (isStationary)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            if (knockbackVelocity.sqrMagnitude > 0.05f)
            {
                rb.linearVelocity = new Vector3(knockbackVelocity.x, 0f, knockbackVelocity.z);
                knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, Time.fixedDeltaTime * 9f);
                return;
            }

            if (playerTarget == null || freezeTimer > 0f || stunTimer > 0f)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            Vector3 toPlayer = playerTarget.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (dist > detectionRadius)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            float effectiveSpeed = moveSpeed * (slowTimer > 0f ? slowMultiplier : 1f);
            Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.zero;

            if (dist > keepDistance + 1f)
            {
                rb.linearVelocity = dir * effectiveSpeed;
            }
            else if (dist < keepDistance - 1f)
            {
                rb.linearVelocity = -dir * (effectiveSpeed * 0.7f);
            }
            else
            {
                rb.linearVelocity = Vector3.zero;
            }
        }

        private void UpdateCrowdControlTimers()
        {
            if (stunTimer > 0f) stunTimer -= Time.deltaTime;
            if (freezeTimer > 0f) freezeTimer -= Time.deltaTime;
            if (slowTimer > 0f)
            {
                slowTimer -= Time.deltaTime;
                if (slowTimer <= 0f) slowMultiplier = 1f;
            }

            if (spriteRenderer != null)
            {
                if (freezeTimer > 0f)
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

            if (mainCamera != null)
            {
                Vector3 camRight = mainCamera.transform.right;
                camRight.y = 0f;
                if (camRight.sqrMagnitude > 0.0001f)
                {
                    spriteRenderer.flipX = Vector3.Dot(toPlayer, camRight.normalized) < 0f;
                    return;
                }
            }

            spriteRenderer.flipX = toPlayer.x < 0f;
        }

        private void ExecuteAttack()
        {
            Vector3 targetPos = new Vector3(playerTarget.position.x, targetAimHeight, playerTarget.position.z);
            switch (defaultPattern)
            {
                case AttackPattern.AimShot:
                    emitter.FireAimShot(targetPos);
                    break;
                case AttackPattern.SpreadShot:
                    emitter.FireSpread(targetPos, count: 5, spreadAngle: 40f);
                    break;
                case AttackPattern.RingBurst:
                    emitter.FireRing(bulletCount: 14);
                    break;
            }
        }

        private void HandleEnemyDied()
        {
            Core.GameManager.Instance?.AddEnemyKill();

            if (pickupPrefab != null)
            {
                Vector3 dropPos = new Vector3(transform.position.x, 0.35f, transform.position.z);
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
