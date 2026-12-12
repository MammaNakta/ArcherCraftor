using UnityEngine;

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
        }

        private void Update()
        {
            if (isDestroyed) return;

            transform.position += moveDirection * (speed * Time.deltaTime);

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
            else if (other.gameObject.layer == LayerMask.NameToLayer("Obstacle") || other.CompareTag("Obstacle"))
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
