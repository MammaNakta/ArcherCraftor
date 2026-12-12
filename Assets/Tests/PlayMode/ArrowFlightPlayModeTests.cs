using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ArcherCraftor.Combat;
using ArcherCraftor.Core;
using ArcherCraftor.Tests.Harness;
using ArcherCraftor.Vision;

namespace ArcherCraftor.Tests.PlayMode
{
    public class ArrowFlightPlayModeTests
    {
        private GameObject arrowObject;
        private ArrowProjectile arrowProjectile;

        [TearDown]
        public void TearDown()
        {
            TestHarnessHelper.Cleanup();
        }

        [UnityTest]
        public IEnumerator ArrowMovesForward_Along3DXZDirection()
        {
            arrowObject = TestHarnessHelper.CreateTestObject("TestArrow3D");
            arrowObject.AddComponent<SphereCollider>().isTrigger = true;
            var rb = arrowObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            arrowProjectile = arrowObject.AddComponent<ArrowProjectile>();

            Vector3 startPos = new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);
            Vector3 shootDirection = Vector3.forward;
            float baseSpeed = 20f;

            arrowObject.transform.position = startPos;
            arrowProjectile.Initialize(shootDirection, 0.5f, baseSpeed, 30f);

            yield return new WaitForSeconds(0.2f);

            Assert.Greater(arrowObject.transform.position.z, startPos.z + 1.0f, "3D XZ 화살이 발사 방향(+Z)으로 정상 이동해야 함");
            Assert.AreEqual(startPos.y, arrowObject.transform.position.y, 0.01f, "화살 비행 중 가슴 높이(Y=0.8m)가 유지되어야 함");
        }

        [UnityTest]
        public IEnumerator EnemyBullet_PassesThroughPlayer_WhenInvulnerable()
        {
            GameObject player = CreateTestPlayer(new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f), invulnerable: true, out Health playerHealth);
            EnemyBullet bullet = CreateTestEnemyBullet(
                new Vector3(-1.5f, IsometricCameraMath.DefaultAimPlaneHeight, 0f),
                Vector3.right,
                speed: 12f,
                damage: 20f);

            yield return new WaitForSeconds(0.35f);

            Assert.IsNotNull(player);
            Assert.IsNotNull(bullet, "대시 무적 중에는 적 탄환이 파괴되지 않고 통과해야 합니다.");
            Assert.IsFalse(bullet.IsDestroyed, "대시 무적 중에는 적 탄환이 소멸 상태로 전환되지 않아야 합니다.");
            Assert.Greater(bullet.transform.position.x, 1.0f, "적 탄환이 플레이어를 지나쳐 계속 비행해야 합니다.");
            Assert.AreEqual(playerHealth.MaxHealth, playerHealth.CurrentHealth, 0.001f);
        }

        [UnityTest]
        public IEnumerator EnemyBullet_HitsAndDestroys_WhenPlayerNotInvulnerable()
        {
            CreateTestPlayer(new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f), invulnerable: false, out Health playerHealth);
            EnemyBullet bullet = CreateTestEnemyBullet(
                new Vector3(-1.5f, IsometricCameraMath.DefaultAimPlaneHeight, 0f),
                Vector3.right,
                speed: 12f,
                damage: 20f);

            yield return new WaitForSeconds(0.35f);

            Assert.IsTrue(bullet == null || bullet.IsDestroyed, "무적이 아닐 때는 적 탄환이 플레이어에 적중해 소멸해야 합니다.");
            Assert.Less(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        [UnityTest]
        public IEnumerator OcclusionFade_FadesOccluderBetweenCameraAndPlayer_AndRestoresWhenClear()
        {
            GameObject player = TestHarnessHelper.CreateTestObject("TestPlayer_Occlusion");
            player.tag = "Player";
            player.transform.position = Vector3.zero;

            GameObject camObj = TestHarnessHelper.CreateTestObject("TestCamera_Occlusion");
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.5f;
            camObj.transform.rotation = IsometricCameraMath.GetFixedIsometricRotation();
            camObj.transform.position = IsometricCameraMath.GetCameraOffset();

            var controller = camObj.AddComponent<OcclusionFadeController>();
            controller.SetTarget(player.transform);
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            if (obstacleLayer < 0) obstacleLayer = 0;
            controller.SetOccluderLayerMask(1 << obstacleLayer);

            GameObject occluder = TestHarnessHelper.CreateTestObject("TestOccluder_Cube");
            occluder.layer = obstacleLayer;
            occluder.AddComponent<MeshFilter>();
            occluder.AddComponent<MeshRenderer>();
            var box = occluder.AddComponent<BoxCollider>();
            box.size = new Vector3(3f, 4f, 3f);
            var fadeTarget = occluder.AddComponent<OcclusionFadeTarget>();

            // 카메라와 플레이어 가슴 사이 시선 중앙에 배치
            Vector3 chestPos = new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);
            occluder.transform.position = Vector3.Lerp(camObj.transform.position, chestPos, 0.5f);

            yield return new WaitForSeconds(0.25f);

            Assert.GreaterOrEqual(controller.ActiveOccludedCount, 1, "시선을 가리는 Occluder가 감지되어야 합니다.");
            Assert.Less(fadeTarget.CurrentAlpha, 0.9f, "가림 오브젝트는 반투명 컷아웃 알파로 감소해야 합니다.");
            Assert.GreaterOrEqual(fadeTarget.CurrentAlpha, IsometricCameraMath.MinOcclusionAlpha - 0.01f);

            // 장애물을 시선 밖으로 치우면 1.0으로 복원
            occluder.transform.position = new Vector3(50f, 0f, 50f);
            yield return new WaitForSeconds(0.35f);

            Assert.AreEqual(0, controller.ActiveOccludedCount);
            Assert.AreEqual(1.0f, fadeTarget.CurrentAlpha, 0.02f, "가림이 해제되면 불투명도 1.0으로 복원되어야 합니다.");
        }

        private static GameObject CreateTestPlayer(Vector3 position, bool invulnerable, out Health health)
        {
            GameObject player = TestHarnessHelper.CreateTestObject("TestPlayer_BulletCheck");
            player.tag = "Player";
            player.transform.position = position;

            var rb = player.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var col = player.AddComponent<CapsuleCollider>();
            col.height = 1.6f;
            col.radius = 0.42f;

            health = player.AddComponent<Health>();
            health.SetInvulnerable(invulnerable);
            return player;
        }

        private static EnemyBullet CreateTestEnemyBullet(Vector3 position, Vector3 direction, float speed, float damage)
        {
            GameObject bulletObj = TestHarnessHelper.CreateTestObject("TestEnemyBullet");
            bulletObj.transform.position = position;

            var col = bulletObj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.36f;

            var rb = bulletObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var bullet = bulletObj.AddComponent<EnemyBullet>();
            bullet.Initialize(direction, customSpeed: speed, customDamage: damage);
            return bullet;
        }
    }
}
