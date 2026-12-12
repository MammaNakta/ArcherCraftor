using UnityEngine;
using ArcherCraftor.Crafting;

namespace ArcherCraftor.Combat
{
    /// <summary>
    /// 3D XZ 가슴 높이 평면에서 비행하며 적 타격 및 5종 특수 화살 기믹을 수행하는 투사체
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class ArrowProjectile : MonoBehaviour
    {
        [Header("Flight Settings")]
        [SerializeField] private float speed = 25f;
        [SerializeField] private float damage = 30f;
        [SerializeField] private float lifetime = 4f;
        [SerializeField] private float maxRange = 22f;
        [SerializeField] private int pierceCount = 1;

        [Header("VFX Prefabs")]
        [SerializeField] private GameObject explosionEffectPrefab;
        [SerializeField] private GameObject hitFleshPrefab;
        [SerializeField] private GameObject hitObstaclePrefab;
        [SerializeField] private Sprite zoneSprite;

        private Vector3 moveDirection = Vector3.forward;
        private ArrowType arrowType = ArrowType.Standard;
        private float chargeRatio;
        private float traveledDistance;
        private float lifeTimer;
        private int remainingPierce;
        private bool isDisposed;

        private readonly Collider[] overlapBuffer = new Collider[32];

        private void Awake()
        {
            remainingPierce = pierceCount;
            if (TryGetComponent<SphereCollider>(out var col))
            {
                col.isTrigger = true;
            }
        }

        public void Initialize(
            Vector2 direction,
            float charge,
            float baseSpeed = 25f,
            float baseDamage = 30f,
            int basePierce = 1,
            ArrowType type = ArrowType.Standard,
            float minRange = 7f,
            float maxAimRange = 22f)
        {
            Initialize(new Vector3(direction.x, 0f, direction.y), charge, baseSpeed, baseDamage, basePierce, type, minRange, maxAimRange);
        }

        public void Initialize(
            Vector3 direction3D,
            float charge,
            float baseSpeed = 25f,
            float baseDamage = 30f,
            int basePierce = 1,
            ArrowType type = ArrowType.Standard,
            float minRange = 7f,
            float maxAimRange = 22f)
        {
            Vector3 flat = new Vector3(direction3D.x, 0f, direction3D.z);
            moveDirection = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward;
            chargeRatio = Mathf.Clamp01(charge);
            arrowType = type;

            var specs = AimChargeMath.CalculateArrowSpecs(chargeRatio, baseSpeed, baseDamage, basePierce);
            speed = specs.speed;
            damage = specs.damage;
            remainingPierce = specs.pierce;
            maxRange = AimChargeMath.CalculateAimRange(chargeRatio, minRange, maxAimRange);

            if (arrowType == ArrowType.Toxic)
            {
                remainingPierce += 1;
            }

            transform.rotation = Quaternion.LookRotation(moveDirection, Vector3.up);

            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = ArrowVisualProfile.GetArrowColor(arrowType);
            }
        }

        private void Update()
        {
            if (isDisposed) return;

            float stepDist = speed * Time.deltaTime;
            transform.position += moveDirection * stepDist;
            traveledDistance += stepDist;

            lifeTimer += Time.deltaTime;
            if (lifeTimer >= lifetime || traveledDistance >= maxRange)
            {
                if (arrowType == ArrowType.Blast || arrowType == ArrowType.Toxic)
                {
                    TriggerSpecialImpact(transform.position, null, hitObstacle: false);
                }
                DestroySelf();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isDisposed) return;
            if (other.CompareTag("Player")) return;

            if (other.CompareTag("Enemy") || other.GetComponent<IDamageable>() != null)
            {
                if (other.TryGetComponent<IDamageable>(out var damageable))
                {
                    damageable.TakeDamage(damage, transform.position, moveDirection);
                }

                TriggerSpecialImpact(transform.position, other, hitObstacle: false);
                SpawnEffect(hitFleshPrefab, transform.position);

                remainingPierce--;
                if (remainingPierce <= 0)
                {
                    DestroySelf();
                }
            }
            else if (other.gameObject.layer == LayerMask.NameToLayer("Obstacle") || other.CompareTag("Obstacle"))
            {
                TriggerSpecialImpact(transform.position, other, hitObstacle: true);
                SpawnEffect(hitObstaclePrefab, transform.position);
                DestroySelf();
            }
        }

        private void TriggerSpecialImpact(Vector3 impactPoint, Collider directTarget, bool hitObstacle)
        {
            bool isCharged = chargeRatio >= 0.5f;

            switch (arrowType)
            {
                case ArrowType.Impact:
                    if (directTarget != null && directTarget.TryGetComponent<ICrowdControlTarget>(out var cc))
                    {
                        cc.ApplyKnockback(moveDirection * (isCharged ? 16f : 10f));
                        if (isCharged) cc.ApplyStun(1.4f);
                    }
                    if (hitObstacle && isCharged)
                    {
                        ApplyRadialCrowdControl(impactPoint, 3.2f, stunDuration: 1.6f, knockbackForce: 12f);
                    }
                    break;

                case ArrowType.Blast:
                    TriggerBlastExplosion(impactPoint, isCharged);
                    break;

                case ArrowType.Frost:
                    if (directTarget != null && directTarget.TryGetComponent<ICrowdControlTarget>(out var frostTarget))
                    {
                        frostTarget.ApplySlow(0.3f, 3.0f); // 70% 감속
                    }
                    if (isCharged)
                    {
                        ApplyRadialFreeze(impactPoint, 3.4f, 2.2f);
                    }
                    break;

                case ArrowType.Spark:
                    TriggerSparkChain(impactPoint);
                    break;

                case ArrowType.Toxic:
                    if (directTarget != null && directTarget.TryGetComponent<Health>(out var targetHealth))
                    {
                        targetHealth.ApplyVulnerability(1.35f, 4.5f);
                    }
                    SpawnHazardZone(impactPoint, HazardZone2D.ZoneKind.ToxicCloud, isCharged ? 3.2f : 1.9f, isCharged ? 4.5f : 2.8f, 7f);
                    break;
            }
        }

        private void TriggerBlastExplosion(Vector3 center, bool isCharged)
        {
            float radius = isCharged ? 3.4f : 2.0f;
            float aoeDamage = isCharged ? damage * 0.9f : damage * 0.5f;

            int count = Physics.OverlapSphereNonAlloc(center, radius, overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null) continue;

                if (col.CompareTag("Enemy") && col.TryGetComponent<IDamageable>(out var enemyDmg))
                {
                    enemyDmg.TakeDamage(aoeDamage, center, Vector3.zero);
                }
            }

            SpawnEffect(explosionEffectPrefab, center);
            if (isCharged)
            {
                SpawnHazardZone(center, HazardZone2D.ZoneKind.FirePool, 2.8f, 3.5f, 9f);
            }
        }

        private void TriggerSparkChain(Vector3 center)
        {
            bool isCharged = chargeRatio >= 0.5f;
            float chainRadius = isCharged ? 5.0f : 3.4f;

            int count = Physics.OverlapSphereNonAlloc(center, chainRadius, overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null) continue;

                if (col.CompareTag("Enemy") && col.TryGetComponent<IDamageable>(out var enemyDmg))
                {
                    enemyDmg.TakeDamage(isCharged ? damage * 0.85f : damage * 0.45f, col.transform.position, Vector3.zero);
                }
            }
        }

        private void ApplyRadialCrowdControl(Vector3 center, float radius, float stunDuration, float knockbackForce)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null || !col.CompareTag("Enemy")) continue;

                if (col.TryGetComponent<ICrowdControlTarget>(out var cc))
                {
                    Vector3 pushDir = col.transform.position - center;
                    pushDir.y = 0f;
                    pushDir = pushDir.sqrMagnitude > 0.0001f ? pushDir.normalized : Vector3.forward;
                    cc.ApplyKnockback(pushDir * knockbackForce);
                    cc.ApplyStun(stunDuration);
                }
            }
        }

        private void ApplyRadialFreeze(Vector3 center, float radius, float freezeDuration)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null || !col.CompareTag("Enemy")) continue;

                if (col.TryGetComponent<ICrowdControlTarget>(out var cc))
                {
                    cc.ApplyFreeze(freezeDuration);
                }
            }
        }

        private void SpawnHazardZone(Vector3 position, HazardZone2D.ZoneKind kind, float radius, float duration, float tickDamage)
        {
            GameObject zoneObj = new GameObject($"Zone_{kind}");
            zoneObj.transform.position = new Vector3(position.x, 0.04f, position.z);
            zoneObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            SpriteRenderer sr = null;
            if (zoneSprite != null)
            {
                sr = zoneObj.AddComponent<SpriteRenderer>();
                sr.sprite = zoneSprite;
                sr.sortingLayerName = "GroundDecal";
                sr.sortingOrder = 1;
            }

            var zone = zoneObj.AddComponent<HazardZone2D>();
            zone.Initialize(kind, radius, duration, tickDamage, sr);
        }

        private void SpawnEffect(GameObject prefab, Vector3 position)
        {
            if (prefab != null)
            {
                Instantiate(prefab, position, Quaternion.identity);
            }
        }

        private void DestroySelf()
        {
            isDisposed = true;
            Destroy(gameObject);
        }
    }
}
