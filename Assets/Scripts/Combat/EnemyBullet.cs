using UnityEngine;
using ArcherCraftor.Core;

namespace ArcherCraftor.Combat
{
    /// <summary>
    /// 3D XZ 가슴 높이 평면에서 비행하며 플레이어/장애물에 적중하는 적 탄환
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class EnemyBullet : MonoBehaviour
    {
        [Header("Bullet Settings")]
        [SerializeField] private float speed = 10f;
        [SerializeField] private float damage = 15f;
        [SerializeField] private float lifetime = 6f;

        [Header("Effects")]
        [SerializeField] private GameObject hitEffectPrefab;

        [Header("Visual Alignment")]
        [Tooltip("자식 IsometricBillboard를 카메라 화면상 비행 방향에 맞춰 회전할지 여부")]
        [SerializeField] private bool alignBillboardToFlightDirection = true;
        [Tooltip("스프라이트 기본 전방 오프셋(도). 우향(+X)=0, 상향(+Y)=-90, 좌향(-X)=180")]
        [Range(-180f, 180f)]
        [SerializeField] private float spriteForwardOffsetDegrees = 0f;

        private IsometricBillboard visualBillboard;
        private Camera mainCamera;
        private Vector3 moveDirection = Vector3.forward;
        private float lifeTimer;
        private bool isDestroyed;

        public float Damage => damage;
        public bool IsDestroyed => isDestroyed;

        private void Awake()
        {
            if (TryGetComponent<SphereCollider>(out var col))
            {
                col.isTrigger = true;
            }

            visualBillboard = GetComponentInChildren<IsometricBillboard>();
            mainCamera = Camera.main;
        }

        public void SetVisualAlignment(bool align, float forwardOffsetDegrees)
        {
            alignBillboardToFlightDirection = align;
            spriteForwardOffsetDegrees = forwardOffsetDegrees;
        }

        public void Initialize(Vector2 direction, float customSpeed = -1f, float customDamage = -1f)
        {
            Initialize(new Vector3(direction.x, 0f, direction.y), customSpeed, customDamage);
        }

        public void Initialize(Vector3 direction3D, float customSpeed = -1f, float customDamage = -1f)
        {
            Vector3 flat = new Vector3(direction3D.x, 0f, direction3D.z);
            moveDirection = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward;

            if (customSpeed > 0f) speed = customSpeed;
            if (customDamage > 0f) damage = customDamage;

            transform.rotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            ApplyBillboardFlightRotation();
        }

        private void ApplyBillboardFlightRotation()
        {
            if (!alignBillboardToFlightDirection || visualBillboard == null) return;

            Vector3 camRight;
            Vector3 camUp;
            Camera cam = mainCamera != null ? mainCamera : Camera.main;
            if (cam != null)
            {
                mainCamera = cam;
                camRight = cam.transform.right;
                camUp = cam.transform.up;
            }
            else
            {
                Quaternion fallbackRot = IsometricCameraMath.GetFixedIsometricRotation();
                camRight = fallbackRot * Vector3.right;
                camUp = fallbackRot * Vector3.up;
            }

            float roll = IsometricCameraMath.CalculateBillboardRollDegrees(
                moveDirection,
                camRight,
                camUp,
                spriteForwardOffsetDegrees);
            visualBillboard.SetRollAngle(roll);
        }

        private void Update()
        {
            if (isDestroyed) return;

            float stepDist = speed * Time.deltaTime;
            Vector3 nextPos = transform.position + moveDirection * stepDist;
            if (TerrainElevationRegistry.HasSurfaces)
            {
                float targetY = TerrainElevationRegistry.SampleGroundHeight(nextPos) + IsometricCameraMath.DefaultAimPlaneHeight;
                if (targetY <= transform.position.y + 0.65f)
                {
                    nextPos.y = Mathf.MoveTowards(transform.position.y, targetY, stepDist * 0.45f);
                }
            }
            transform.position = nextPos;

            lifeTimer += Time.deltaTime;
            if (lifeTimer >= lifetime)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isDestroyed) return;

            if (other.CompareTag("Player"))
            {
                if (other.TryGetComponent<Health>(out var health))
                {
                    if (health.IsInvulnerable || health.IsDead)
                    {
                        return;
                    }

                    health.TakeDamage(damage, transform.position, -moveDirection);
                }
                else if (other.TryGetComponent<IDamageable>(out var damageable))
                {
                    damageable.TakeDamage(damage, transform.position, -moveDirection);
                }

                SpawnEffect(hitEffectPrefab);
                DestroyBullet();
            }
            else if (!other.isTrigger && (other.gameObject.layer == LayerMask.NameToLayer("Obstacle") || other.CompareTag("Obstacle")))
            {
                SpawnEffect(hitEffectPrefab);
                DestroyBullet();
            }
        }

        private void SpawnEffect(GameObject effectPrefab)
        {
            if (effectPrefab != null)
            {
                Instantiate(effectPrefab, transform.position, Quaternion.identity);
            }
        }

        private void DestroyBullet()
        {
            isDestroyed = true;
            Destroy(gameObject);
        }
    }
}
