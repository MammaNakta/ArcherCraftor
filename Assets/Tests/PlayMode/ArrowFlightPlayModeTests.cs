using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ArcherCraftor.Combat;
using ArcherCraftor.Core;
using ArcherCraftor.Player;
using ArcherCraftor.Tests.Harness;
using ArcherCraftor.UI;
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

            // 카메라와 플레이어 가슴 사이 시선 중앙에 배치 (트리거 가림 볼륨도 정상 감지되어야 함)
            box.isTrigger = true;
            Vector3 chestPos = new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);
            occluder.transform.position = Vector3.Lerp(camObj.transform.position, chestPos, 0.5f);

            yield return new WaitForSeconds(0.25f);

            Assert.GreaterOrEqual(controller.ActiveOccludedCount, 1, "시선을 가리는 Occluder(트리거 볼륨 포함)가 감지되어야 합니다.");
            Assert.Less(fadeTarget.CurrentAlpha, 0.9f, "가림 오브젝트는 반투명 알파로 감소해야 합니다.");
            Assert.GreaterOrEqual(fadeTarget.CurrentAlpha, IsometricCameraMath.MinOcclusionAlpha - 0.01f);

            // 플레이어가 프랍 앞쪽에 서 있을 때(프랍이 플레이어 뒤쪽)는 페이드되지 않아야 함
            Vector3 camForward = camObj.transform.forward;
            occluder.transform.position = player.transform.position + camForward * 1.5f;
            yield return new WaitForSeconds(0.35f);

            Assert.AreEqual(0, controller.ActiveOccludedCount, "플레이어 뒤쪽 프랍은 가림 대상으로 판정되지 않아야 합니다.");
            Assert.AreEqual(1.0f, fadeTarget.CurrentAlpha, 0.02f, "가림이 해제되면 불투명도 1.0으로 복원되어야 합니다.");
        }

        [UnityTest]
        public IEnumerator PlayerMovement_SlidesSmoothlyAroundTreeTrunk_AndCanopyTriggerDoesNotBlock()
        {
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            if (obstacleLayer < 0) obstacleLayer = 0;

            var zeroFriction = new PhysicsMaterial("Test_ZeroFriction")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };

            GameObject treeRoot = TestHarnessHelper.CreateTestObject("Test_ForestTree");
            treeRoot.tag = "Obstacle";
            treeRoot.layer = obstacleLayer;
            treeRoot.transform.position = new Vector3(0.5f, 0f, 4.5f);

            var trunkCol = treeRoot.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, 0.85f, 0f);
            trunkCol.radius = 0.42f;
            trunkCol.height = 1.70f;
            trunkCol.sharedMaterial = zeroFriction;

            GameObject canopyObj = new GameObject("CanopyOccluder");
            canopyObj.tag = "Obstacle";
            canopyObj.layer = obstacleLayer;
            canopyObj.transform.SetParent(treeRoot.transform, false);
            var canopyCol = canopyObj.AddComponent<BoxCollider>();
            canopyCol.isTrigger = true;
            canopyCol.center = new Vector3(0f, 2.95f, 0f);
            canopyCol.size = new Vector3(3.4f, 2.3f, 2.8f);

            // 과거 BoxCollider 모서리에 걸렸던 좌표에서 시작해 나무 뒤를 통과해 이동
            GameObject player = TestHarnessHelper.CreateTestObject("Test_PlayerSlide");
            player.tag = "Player";
            player.transform.position = treeRoot.transform.position + new Vector3(-0.926f, 0f, 0.806f);
            var playerRb = player.AddComponent<Rigidbody>();
            playerRb.useGravity = false;
            playerRb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            var playerCol = player.AddComponent<CapsuleCollider>();
            playerCol.center = new Vector3(0f, 0.8f, 0f);
            playerCol.height = 1.6f;
            playerCol.radius = 0.36f;
            var pc = player.AddComponent<PlayerController>();
            pc.enabled = false;
            Assert.IsNotNull(playerCol.sharedMaterial, "PlayerController.Awake에서 무마찰 PhysicsMaterial이 자동 할당되어야 합니다.");

            Vector3 startPos = player.transform.position;
            float elapsed = 0f;
            while (elapsed < 0.25f)
            {
                playerRb.linearVelocity = new Vector3(6.5f, 0f, 0f);
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }

            Assert.Greater(player.transform.position.x, startPos.x + 1.0f,
                "과거 걸림 위치에서 나무 뒤쪽을 가로질러 막힘없이 이동해야 합니다.");

            // 줄기 CapsuleCollider에 비스듬히 접촉한 상태에서 미끄러지며 전진해야 함
            player.transform.position = treeRoot.transform.position + new Vector3(-0.74f, 0f, 0.20f);
            Vector3 obliqueStart = player.transform.position;
            elapsed = 0f;
            while (elapsed < 0.25f)
            {
                playerRb.linearVelocity = new Vector3(5.0f, 0f, 3.5f);
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }

            Assert.Greater(player.transform.position.z, obliqueStart.z + 0.45f,
                "무마찰 CapsuleCollider 접촉 시 비스듬한 입력으로 멈추지 않고 미끄러져야 합니다.");

            // 화살이 CanopyOccluder 트리거를 통과해도 파괴되지 않아야 함
            GameObject arrowObj = TestHarnessHelper.CreateTestObject("TestArrow_ThroughCanopy");
            arrowObj.transform.position = treeRoot.transform.position + new Vector3(-2.5f, 2.2f, 0f);
            var arrowCol = arrowObj.AddComponent<SphereCollider>();
            arrowCol.isTrigger = true;
            arrowCol.radius = 0.35f;
            var arrowRb = arrowObj.AddComponent<Rigidbody>();
            arrowRb.isKinematic = true;
            arrowRb.useGravity = false;
            var arrow = arrowObj.AddComponent<ArrowProjectile>();
            arrow.Initialize(Vector3.right, 1.0f, 20f, 30f, 1);

            yield return new WaitForSeconds(0.25f);

            Assert.IsTrue(arrowObj != null, "CanopyOccluder 트리거는 화살을 가로막아 파괴하지 않아야 합니다.");
            Object.Destroy(zeroFriction);
        }

        [UnityTest]
        public IEnumerator EnemyBullet_AlignsBillboardRoll_ToScreenFlightDirection()
        {
            GameObject camObj = TestHarnessHelper.CreateTestObject("TestCamera_BulletRoll");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            camObj.transform.rotation = IsometricCameraMath.GetFixedIsometricRotation();
            camObj.transform.position = IsometricCameraMath.GetCameraOffset();

            GameObject bulletObj = TestHarnessHelper.CreateTestObject("TestEnemyBullet_Billboard");
            bulletObj.transform.position = new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);
            var col = bulletObj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            var rb = bulletObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            GameObject visualObj = new GameObject("BulletVisual");
            visualObj.transform.SetParent(bulletObj.transform, false);
            visualObj.AddComponent<IsometricBillboard>();

            var bullet = bulletObj.AddComponent<EnemyBullet>();
            bullet.SetVisualAlignment(align: true, forwardOffsetDegrees: 180f);

            Vector3 camRightXZ = new Vector3(camObj.transform.right.x, 0f, camObj.transform.right.z).normalized;
            Vector3 forwardXZ = IsometricCameraMath.ConvertScreenInputToIsometricXZ(new Vector2(0f, 1f), IsometricCameraMath.DefaultYawDegrees);
            Vector3 moveDir = (-camRightXZ - forwardXZ).normalized;

            bullet.Initialize(moveDir, customSpeed: 8f, customDamage: 10f);

            yield return null;

            Vector2 spriteScreenForward = new Vector2(
                Vector3.Dot(-visualObj.transform.right, camObj.transform.right),
                Vector3.Dot(-visualObj.transform.right, camObj.transform.up)).normalized;
            Vector2 moveScreenDir = new Vector2(
                Vector3.Dot(moveDir, camObj.transform.right),
                Vector3.Dot(moveDir, camObj.transform.up)).normalized;

            Assert.Greater(Vector2.Dot(spriteScreenForward, moveScreenDir), 0.999f,
                "좌향 투사체 스프라이트(-right)의 화면상 전방이 비행 방향과 일치해야 합니다.");
        }

        [UnityTest]
        public IEnumerator Arrow_HitsEnemy_ReducesHealth_AndUpdatesEnemyHealthBar()
        {
            GameObject enemyObj = TestHarnessHelper.CreateTestObject("TestEnemy_HealthBarHit");
            enemyObj.tag = "Enemy";
            enemyObj.transform.position = new Vector3(0f, 0f, 6f);

            var enemyCol = enemyObj.AddComponent<CapsuleCollider>();
            enemyCol.center = new Vector3(0f, 0.725f, 0f);
            enemyCol.height = 1.45f;
            enemyCol.radius = 0.52f;

            Health enemyHealth = enemyObj.AddComponent<Health>();
            var maxHpField = typeof(Health).GetField("maxHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var curHpField = typeof(Health).GetField("currentHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            maxHpField?.SetValue(enemyHealth, 150f);
            curHpField?.SetValue(enemyHealth, 150f);

            EnemyHealthBar healthBar = enemyObj.AddComponent<EnemyHealthBar>();

            GameObject arrowObj = TestHarnessHelper.CreateTestObject("TestArrow_HitEnemy");
            arrowObj.transform.position = new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);
            var arrowCol = arrowObj.AddComponent<SphereCollider>();
            arrowCol.isTrigger = true;
            arrowCol.radius = 0.42f;
            var arrowRb = arrowObj.AddComponent<Rigidbody>();
            arrowRb.isKinematic = true;
            arrowRb.useGravity = false;
            var arrow = arrowObj.AddComponent<ArrowProjectile>();

            yield return null; // Start() 완료 대기

            Assert.IsTrue(healthBar.IsBarVisible, "몬스터 위의 체력바가 표시되어야 합니다.");
            Assert.AreEqual(1.0f, healthBar.DisplayedFillRatio, 0.001f);

            const float baseSpeed = 26f;
            const float baseDamage = 35f;
            float expectedDamage = AimChargeMath.CalculateArrowSpecs(1.0f, baseSpeed, baseDamage, 1).damage;
            arrow.Initialize(Vector3.forward, 1.0f, baseSpeed, baseDamage, 1);

            yield return new WaitForSeconds(0.35f);

            Assert.AreEqual(150f - expectedDamage, enemyHealth.CurrentHealth, 0.01f,
                "고속 풀차징 화살 피격 시 적 체력이 정확히 1회 대미지만큼 감소해야 합니다.");
            Assert.IsTrue(healthBar.IsBarVisible, "생존 상태에서는 체력바가 계속 표시되어야 합니다.");
            Assert.AreEqual(enemyHealth.CurrentHealth / enemyHealth.MaxHealth, healthBar.DisplayedFillRatio, 0.01f,
                "체력바 비율이 실제 몬스터 체력 비율과 동기화되어야 합니다.");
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
