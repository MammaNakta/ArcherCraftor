using UnityEngine;
using ArcherCraftor.Combat;

namespace ArcherCraftor.Enemy
{
    /// <summary>
    /// 3D XZ 가슴 높이 평면에서 조준 탄환, 부채꼴 탄막, 360도 링 탄막을 발사하는 적 탄막 에미터
    /// </summary>
    public class EnemyBulletEmitter : MonoBehaviour
    {
        [Header("Bullet Settings")]
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform firePoint;

        private void Awake()
        {
            if (firePoint == null) firePoint = transform;
        }

        public void FireAimShot(Vector3 targetPosition, float bulletSpeed = 10f)
        {
            Vector3 dir = targetPosition - firePoint.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            SpawnBullet(firePoint.position, dir.normalized, bulletSpeed);
        }

        public void FireSpread(Vector3 targetPosition, int count = 5, float spreadAngle = 45f, float bulletSpeed = 9.5f)
        {
            Vector3 baseDir = targetPosition - firePoint.position;
            baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.0001f) baseDir = Vector3.forward;
            baseDir.Normalize();

            float baseAngle = Mathf.Atan2(baseDir.z, baseDir.x) * Mathf.Rad2Deg;
            float startAngle = baseAngle - spreadAngle * 0.5f;
            float step = count > 1 ? spreadAngle / (count - 1) : 0f;

            for (int i = 0; i < count; i++)
            {
                float rad = (startAngle + step * i) * Mathf.Deg2Rad;
                Vector3 shootDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                SpawnBullet(firePoint.position, shootDir, bulletSpeed);
            }
        }

        public void FireRing(int bulletCount = 12, float bulletSpeed = 8f)
        {
            float stepAngle = 360f / bulletCount;
            for (int i = 0; i < bulletCount; i++)
            {
                float rad = stepAngle * i * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                SpawnBullet(firePoint.position, dir, bulletSpeed);
            }
        }

        private void SpawnBullet(Vector3 position, Vector3 direction, float speed)
        {
            if (bulletPrefab == null) return;

            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
            if (flatDir.sqrMagnitude < 0.0001f) flatDir = Vector3.forward;
            flatDir.Normalize();

            Quaternion rot = Quaternion.LookRotation(flatDir, Vector3.up);
            GameObject bulletObj = Instantiate(bulletPrefab, position, rot);
            if (bulletObj.TryGetComponent<EnemyBullet>(out var bullet))
            {
                bullet.Initialize(flatDir, speed);
            }
        }
    }
}
