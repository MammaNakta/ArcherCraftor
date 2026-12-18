using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using ArcherCraftor.Combat;
using ArcherCraftor.Player;
using ArcherCraftor.Enemy;
using ArcherCraftor.Core;
using ArcherCraftor.Crafting;
using ArcherCraftor.UI;
using ArcherCraftor.Vision;

namespace ArcherCraftor.Editor
{
    /// <summary>
    /// 최소 구성(플레이어 + 고정된 적 1체) 2D 테스트 샌드박스 씬 빌더
    /// </summary>
    public static class ArcherCraftorSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/PrototypeSandbox.unity";
        private const string SpritesDir = "Assets/Sprites";
        private const string PrefabsDir = "Assets/Prefabs";

        [MenuItem("ArcherCraftor/Setup Prototype Sandbox Scene")]
        public static void SetupPrototypeScene()
        {
            BuildSceneInternal(showDialog: true);
        }

        [MenuItem("ArcherCraftor/Setup Prototype Sandbox Scene (Silent)")]
        public static void SetupPrototypeSceneBatch()
        {
            BuildSceneInternal(showDialog: false);
        }

        [MenuItem("ArcherCraftor/Spawn Kero Monster in Active Scene")]
        public static void SpawnKeroInActiveScene()
        {
            EnsureDirectories();
            EnsureTagExists("Enemy");

            Sprite keroFrontSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_Front.png");
            Sprite keroBackSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_Back.png");
            Sprite keroWindupSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_SpitWindup.png");
            Sprite keroFireSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_SpitFire.png");
            Sprite keroSpitBulletSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_SpitBullet.png");
            Sprite circleSprite = LoadExistingOrGenerateSprite("Spr_Circle", () => CreateCircleSprite("Spr_Circle", 32, Color.white, outline: Color.clear));
            Sprite shadowSprite = LoadGroundShadowSprite(circleSprite);
            Sprite fallbackBulletSprite = LoadExistingOrGenerateSprite("Spr_Bullet", () => CreateCircleSprite("Spr_Bullet", 24, Color.white, outline: new Color(1f, 0.65f, 0.65f)));

            GameObject keroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Enemy_Kero.prefab");
            if (keroPrefab == null && keroFrontSprite != null)
            {
                GameObject spitBulletPrefab = CreateKeroSpitBulletPrefab(keroSpitBulletSprite, fallbackBulletSprite);
                keroPrefab = CreateKeroEnemyPrefab(keroFrontSprite, keroBackSprite, keroWindupSprite, keroFireSprite, shadowSprite, spitBulletPrefab);
            }

            if (keroPrefab == null)
            {
                EditorUtility.DisplayDialog("Spawn Kero Monster",
                    "Enemy_Kero.prefab 또는 Spr_EnemyKero_Front.png를 찾을 수 없습니다.", "확인");
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(keroPrefab);
            instance.transform.position = new Vector3(5f, 0f, -2f);
            Undo.RegisterCreatedObjectUndo(instance, "Spawn Kero Monster");
            Selection.activeGameObject = instance;
        }

        [MenuItem("ArcherCraftor/Replace 3D Props with 2D Props in Active Scene")]
        public static void Replace3DPropsWith2DInActiveScene()
        {
            EnsureDirectories();
            EnsureTagExists("Obstacle");

            Sprite shadowSprite = LoadGroundShadowSprite(LoadExistingOrGenerateSprite("Spr_Circle", () => CreateCircleSprite("Spr_Circle", 32, Color.white, outline: Color.clear)));
            Sprite treeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_Prop_ForestTree.png");
            Sprite pillarSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_Prop_RuinPillar.png");

            if (treeSprite == null || pillarSprite == null)
            {
                EditorUtility.DisplayDialog("Replace 2D Props",
                    "Spr_Prop_ForestTree.png 또는 Spr_Prop_RuinPillar.png를 찾을 수 없습니다.", "확인");
                return;
            }

            Material spriteOcclusionMat = LoadOrCreateSpriteOcclusionMaterial();
            GameObject pillarPrefab = CreateRuinPillar2DPrefab(pillarSprite, shadowSprite, spriteOcclusionMat);
            GameObject treePrefab = CreateForestTree2DPrefab(treeSprite, shadowSprite, spriteOcclusionMat);

            int replacedCount = 0;
            replacedCount += ReplaceNamedPropInActiveScene("Occluder_RuinPillar", pillarPrefab, new Vector3(-4.5f, 0f, -0.5f));
            replacedCount += ReplaceNamedPropInActiveScene("Occluder_ForestTree", treePrefab, new Vector3(0.5f, 0f, 4.5f));

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog("Replace 2D Props",
                $"현재 씬의 3D 프랍을 2D 빌보드 프랍으로 교체 완료했습니다. (총 {replacedCount}개 반영)", "확인");
        }

        [MenuItem("ArcherCraftor/Sync Ground Shadows in Active Scene")]
        public static void SyncGroundShadowsInActiveScene()
        {
            Sprite circleSprite = LoadExistingOrGenerateSprite("Spr_Circle", () => CreateCircleSprite("Spr_Circle", 32, Color.white, outline: Color.clear));
            Sprite shadowSprite = LoadGroundShadowSprite(circleSprite);

            int updatedCount = 0;
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                GameObject go = sr.gameObject;
                if (!go.scene.IsValid() || go.name != "ShadowDisc")
                {
                    continue;
                }

                Undo.RecordObject(go, "Sync Ground Shadow");
                Undo.RecordObject(go.transform, "Sync Ground Shadow Transform");
                Undo.RecordObject(sr, "Sync Ground Shadow Sprite");

                sr.sprite = shadowSprite;
                sr.sortingLayerName = "GroundDecal";
                sr.sortingOrder = 1;

                var groundShadow = go.GetComponent<IsometricGroundShadow>();
                if (groundShadow == null)
                {
                    groundShadow = Undo.AddComponent<IsometricGroundShadow>(go);
                }
                else
                {
                    Undo.RecordObject(groundShadow, "Sync Ground Shadow Component");
                }

                string parentName = go.transform.parent != null ? go.transform.parent.name : string.Empty;
                if (parentName.Contains("ForestTree"))
                {
                    sr.color = new Color(0.04f, 0.07f, 0.03f, 0.46f);
                    groundShadow.Configure(3.10f, 0.46f, 0.14f, 0.06f, 0.015f);
                }
                else if (parentName.Contains("RuinPillar"))
                {
                    sr.color = new Color(0.04f, 0.07f, 0.03f, 0.50f);
                    groundShadow.Configure(2.05f, 0.48f, 0.14f, 0.05f, 0.015f);
                }
                else if (parentName.Contains("Player"))
                {
                    sr.color = new Color(0.04f, 0.07f, 0.03f, 0.46f);
                    groundShadow.Configure(0.80f, 0.42f, 0.05f, 0.03f, 0.015f);
                }
                else
                {
                    sr.color = new Color(0.04f, 0.07f, 0.03f, 0.48f);
                    groundShadow.Configure(1.15f, 0.44f, 0.06f, 0.03f, 0.015f);
                }

                updatedCount++;
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Sync Ground Shadows",
                $"현재 씬의 바닥 그림자 {updatedCount}개를 카메라 기울기 기준으로 정렬했습니다.", "확인");
        }

        private static int ReplaceNamedPropInActiveScene(string targetName, GameObject prefab, Vector3 defaultPos)
        {
            var existingTargets = new System.Collections.Generic.List<GameObject>();
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.scene.IsValid() && go.name == targetName)
                {
                    existingTargets.Add(go);
                }
            }

            if (existingTargets.Count == 0)
            {
                GameObject spawned = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                spawned.transform.position = defaultPos;
                Undo.RegisterCreatedObjectUndo(spawned, $"Create {targetName}");
                return 1;
            }

            int count = 0;
            foreach (var oldObj in existingTargets)
            {
                Vector3 pos = oldObj.transform.position;
                Quaternion rot = oldObj.transform.rotation;
                Transform parent = oldObj.transform.parent;

                GameObject replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                replacement.transform.SetParent(parent, false);
                replacement.transform.SetPositionAndRotation(pos, rot);
                Undo.RegisterCreatedObjectUndo(replacement, $"Replace {targetName}");
                Undo.DestroyObjectImmediate(oldObj);
                count++;
            }

            return count;
        }

        private static void BuildSceneInternal(bool showDialog)
        {
            EnsureDirectories();
            EnsureTagExists("Player");
            EnsureTagExists("Enemy");
            EnsureTagExists("Obstacle");
            EnsureURPPipelineAsset();

            var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. 기본 2D 스프라이트 로드 또는 생성
            Sprite groundGridSprite = LoadExistingOrGenerateSprite("Spr_GroundTile", () => CreateGridFloorSprite("Spr_GroundTile", 64));
            Sprite playerBodySprite = LoadExistingOrGenerateSprite("Spr_PlayerBody", () => CreateArcherBodySprite("Spr_PlayerBody", 32));
            Sprite playerBackSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_PlayerBody_Back.png");
            Sprite bowSprite = LoadExistingOrGenerateSprite("Spr_Bow", () => CreateBowSprite("Spr_Bow", 32));
            Sprite bowDraw1Sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_Bow_Draw1.png");
            Sprite bowDraw2Sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_Bow_Draw2.png");
            Sprite quiverSprite = CreateDiamondSprite("Spr_QuiverGlow", 16, Color.white);
            Sprite arrowSprite = CreateArrowSprite("Spr_Arrow", 32);
            Sprite enemySprite = CreateEnemyGolemSprite("Spr_EnemyGolem", 32);
            Sprite keroFrontSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_Front.png");
            Sprite keroBackSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_Back.png");
            Sprite keroWindupSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_SpitWindup.png");
            Sprite keroFireSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_SpitFire.png");
            Sprite keroSpitBulletSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_EnemyKero_SpitBullet.png");
            Sprite bulletSprite = CreateCircleSprite("Spr_Bullet", 24, Color.white, outline: new Color(1f, 0.65f, 0.65f));
            Sprite circleSprite = CreateCircleSprite("Spr_Circle", 32, Color.white, outline: Color.clear);
            Sprite shadowSprite = LoadGroundShadowSprite(circleSprite);
            Sprite ringSprite = CreateRingSprite("Spr_Ring", 64, thickness: 6);

            // 2. 조명, 바닥 격자 & 매니저
            CreateDirectionalLight();
            CreateGridFloor(groundGridSprite);
            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
            gmObj.AddComponent<FieldCraftingManager>();
            gmObj.AddComponent<ConsumableQuickBarManager>();

            // 3. 프리팹 생성
            GameObject sparkPrefab = CreateSparkVFXPrefab();
            GameObject bulletPrefab = CreateEnemyBulletPrefab(bulletSprite);
            GameObject arrowPrefab = CreateArrowPrefab(arrowSprite, sparkPrefab, circleSprite);

            // 4. 플레이어 (2.5D 빌보드 + 발밑 그림자 + 가슴 높이 Aim Plane)
            GameObject player = CreatePlayerObject(playerBodySprite, playerBackSprite, bowSprite, bowDraw1Sprite, bowDraw2Sprite, quiverSprite, shadowSprite, arrowPrefab);

            // 5. 고정 아이소메트릭 Orthographic 카메라 + Aim Peek + Occlusion Fade
            CreateIsometricCamera(player);

            // 6. 고정된 적 1체 (케로 스프라이트 존재 시 케로 침 뱉기 원거리 몬스터, 미존재 시 기본 골렘)
            if (keroFrontSprite != null)
            {
                GameObject keroSpitBulletPrefab = CreateKeroSpitBulletPrefab(keroSpitBulletSprite, bulletSprite);
                GameObject keroPrefab = CreateKeroEnemyPrefab(
                    keroFrontSprite,
                    keroBackSprite,
                    keroWindupSprite,
                    keroFireSprite,
                    shadowSprite,
                    keroSpitBulletPrefab);
                SpawnStationaryEnemyWithRespawner(keroPrefab, new Vector3(5f, 0f, -2f));
            }
            else
            {
                CreateSingleStationaryEnemy(enemySprite, shadowSprite, bulletPrefab);
            }

            // 7. 가림 반투명 컷아웃(Occlusion Fade) 검증용 환경 프랍
            CreateOcclusionFadeProps(shadowSprite);

            // 7. 최소 조준선 및 3대 인게임 HUD (체력바, 1~5 소모품 바, 컴팩트 Dual Quiver)
            HudSpriteBundle hudSprites = HudSpriteGenerator.GenerateAll();
            CreateMinimalUI(player, circleSprite, ringSprite, hudSprites);

            // 8. 씬 저장 및 빌드 등록
            EditorSceneManager.SaveScene(newScene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (showDialog)
            {
                EditorUtility.DisplayDialog("ArcherCraftor 2.5D Isometric Scene",
                    "2.5D 고정 아이소메트릭 테스트 씬(PrototypeSandbox.unity) 생성이 완료되었습니다!\n\n" +
                    "- 고정 아이소메트릭 Orthographic 카메라 + Aim Peek가 적용됩니다.\n" +
                    "- 플레이어와 적은 발바닥 피벗 빌보드 + 발밑 그림자로 배치됩니다.\n" +
                    "- 기둥/나무 뒤로 이동하면 Occlusion Fade 컷아웃이 동작합니다.", "확인");
            }
        }

        private static void EnsureDirectories()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder(SpritesDir)) AssetDatabase.CreateFolder("Assets", "Sprites");
            if (!AssetDatabase.IsValidFolder(PrefabsDir)) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        }

        private static void CreateDirectionalLight()
        {
            GameObject lightObj = new GameObject("Sun_DirectionalLight");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.90f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void CreateGridFloor(Sprite groundGridSprite)
        {
            GameObject ground = new GameObject("Ground_Grid");
            ground.transform.position = Vector3.zero;
            ground.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var sr = ground.AddComponent<SpriteRenderer>();
            sr.sprite = groundGridSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(80f, 80f);
            sr.sortingLayerName = "Background";
            sr.sortingOrder = 0;
        }

        private static GameObject CreateSparkVFXPrefab()
        {
            GameObject spark = new GameObject("FX_ImpactSpark");
            var ps = spark.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.35f;
            main.startLifetime = 0.28f;
            main.startSpeed = 7f;
            main.startSize = 0.22f;
            main.startColor = new Color(1f, 0.88f, 0.25f);
            main.loop = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;

            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

            if (spark.TryGetComponent<ParticleSystemRenderer>(out var psr))
            {
                psr.sortingLayerName = "Effects";
                psr.sortingOrder = 10;
            }

            spark.AddComponent<ImpactEffect>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(spark, $"{PrefabsDir}/FX_ImpactSpark.prefab");
            Object.DestroyImmediate(spark);
            return prefab;
        }

        private static GameObject CreateEnemyBulletPrefab(Sprite bulletSprite)
        {
            GameObject bulletObj = new GameObject("EnemyBullet");
            int bulletLayer = LayerMask.NameToLayer("EnemyBullet");
            if (bulletLayer >= 0) bulletObj.layer = bulletLayer;

            var col = bulletObj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.36f;

            var rb = bulletObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            bulletObj.AddComponent<EnemyBullet>();

            GameObject visualObj = new GameObject("BulletVisual");
            visualObj.transform.SetParent(bulletObj.transform, false);
            visualObj.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            visualObj.AddComponent<IsometricBillboard>();
            var sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sprite = bulletSprite;
            sr.color = new Color(1f, 0.24f, 0.24f);
            sr.sortingLayerName = "Projectiles";
            sr.sortingOrder = 5;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(bulletObj, $"{PrefabsDir}/EnemyBullet.prefab");
            Object.DestroyImmediate(bulletObj);
            return prefab;
        }

        private static GameObject CreateArrowPrefab(Sprite arrowSprite, GameObject sparkPrefab, Sprite circleSprite)
        {
            GameObject arrowObj = new GameObject("ArrowProjectile");
            int arrowLayer = LayerMask.NameToLayer("PlayerArrow");
            if (arrowLayer >= 0) arrowObj.layer = arrowLayer;

            var col = arrowObj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.42f;

            var rb = arrowObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var arrow = arrowObj.AddComponent<ArrowProjectile>();
            SerializedObject so = new SerializedObject(arrow);
            so.FindProperty("explosionEffectPrefab").objectReferenceValue = sparkPrefab;
            so.FindProperty("zoneSprite").objectReferenceValue = circleSprite;
            so.ApplyModifiedProperties();

            GameObject visualObj = new GameObject("ArrowVisual");
            visualObj.transform.SetParent(arrowObj.transform, false);
            visualObj.transform.localRotation = Quaternion.Euler(-90f, -90f, 0f);
            var sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite;
            sr.color = new Color(0.75f, 0.96f, 1f);
            sr.sortingLayerName = "Projectiles";
            sr.sortingOrder = 8;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(arrowObj, $"{PrefabsDir}/ArrowProjectile.prefab");
            Object.DestroyImmediate(arrowObj);
            return prefab;
        }

        private static GameObject CreatePlayerObject(
            Sprite bodySprite,
            Sprite bodyBackSprite,
            Sprite bowSprite,
            Sprite bowDraw1Sprite,
            Sprite bowDraw2Sprite,
            Sprite quiverSprite,
            Sprite shadowSprite,
            GameObject arrowPrefab)
        {
            GameObject player = new GameObject("Player_Archer");
            player.tag = "Player";
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) player.layer = playerLayer;
            player.transform.position = Vector3.zero;

            var rb = player.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var col = player.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.height = 1.6f;
            col.radius = 0.36f;
            col.sharedMaterial = LoadOrCreateZeroFrictionPhysicsMaterial();

            player.AddComponent<Health>();
            var controller = player.AddComponent<PlayerController>();
            var bow = player.AddComponent<PlayerBow>();

            CreateAlignedGroundShadow(player.transform, shadowSprite, 0.80f, 0.42f, 0.05f, 0.03f, 0.46f);

            GameObject billboardObj = new GameObject("VisualBillboard");
            billboardObj.transform.SetParent(player.transform, false);
            billboardObj.transform.localPosition = Vector3.zero;
            billboardObj.AddComponent<IsometricBillboard>();
            var playerSortingGroup = billboardObj.AddComponent<SortingGroup>();
            playerSortingGroup.sortingLayerName = "Actors";
            playerSortingGroup.sortingOrder = 0;

            float bodyOffsetY = bodySprite != null ? -bodySprite.bounds.min.y : 0.8f;
            GameObject bodyObj = new GameObject("BodySprite");
            bodyObj.transform.SetParent(billboardObj.transform, false);
            bodyObj.transform.localPosition = new Vector3(0f, bodyOffsetY, 0f);
            var bodySr = bodyObj.AddComponent<SpriteRenderer>();
            bodySr.sprite = bodySprite;
            bodySr.sortingLayerName = "Actors";
            bodySr.sortingOrder = 10;

            Vector3 frontQuiverPos = new Vector3(-0.30f, bodyOffsetY + 0.24f, 0f);
            Vector3 backQuiverPos = new Vector3(-0.14f, bodyOffsetY + 0.14f, 0f);
            GameObject quiverObj = new GameObject("QuiverGlow");
            quiverObj.transform.SetParent(billboardObj.transform, false);
            quiverObj.transform.localPosition = frontQuiverPos;
            quiverObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            var quiverSr = quiverObj.AddComponent<SpriteRenderer>();
            quiverSr.sprite = quiverSprite;
            quiverSr.color = ArrowVisualProfile.GetArrowColor(ArrowType.Impact);
            quiverSr.sortingLayerName = "Actors";
            quiverSr.sortingOrder = 9;

            GameObject bowPivot = new GameObject("BowPivot");
            bowPivot.transform.SetParent(billboardObj.transform, false);
            bowPivot.transform.localPosition = new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);

            GameObject bowObj = new GameObject("BowSprite");
            bowObj.transform.SetParent(bowPivot.transform, false);
            bowObj.transform.localPosition = new Vector3(0.58f, -0.04f, 0f);
            var bowSr = bowObj.AddComponent<SpriteRenderer>();
            bowSr.sprite = bowSprite;
            bowSr.sortingLayerName = "Actors";
            bowSr.sortingOrder = 11;

            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(player.transform, false);
            firePoint.transform.localPosition = new Vector3(0.90f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);

            // 머플러(스카프)는 장비창 UI 전용 장착 아이템으로만 관리하며 인게임 플레이 화면에는 표시하지 않음

            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
            ctrlSo.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
            ctrlSo.FindProperty("bowPivot").objectReferenceValue = bowPivot.transform;
            ctrlSo.FindProperty("bowRenderer").objectReferenceValue = bowSr;
            ctrlSo.FindProperty("quiverGlowRenderer").objectReferenceValue = quiverSr;
            ctrlSo.FindProperty("bodyFrontSprite").objectReferenceValue = bodySprite;
            ctrlSo.FindProperty("bodyBackSprite").objectReferenceValue = bodyBackSprite;
            ctrlSo.FindProperty("bowIdleSprite").objectReferenceValue = bowSprite;
            ctrlSo.FindProperty("bowMidDrawSprite").objectReferenceValue = bowDraw1Sprite;
            ctrlSo.FindProperty("bowFullDrawSprite").objectReferenceValue = bowDraw2Sprite;
            ctrlSo.FindProperty("quiverFrontLocalPos").vector3Value = frontQuiverPos;
            ctrlSo.FindProperty("quiverBackLocalPos").vector3Value = backQuiverPos;
            ctrlSo.ApplyModifiedProperties();

            SerializedObject bowSo = new SerializedObject(bow);
            bowSo.FindProperty("arrowPrefab").objectReferenceValue = arrowPrefab;
            bowSo.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
            bowSo.ApplyModifiedProperties();

            return player;
        }

        private static void CreateIsometricCamera(GameObject player)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.5f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.backgroundColor = new Color(0.12f, 0.14f, 0.16f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            camObj.AddComponent<UniversalAdditionalCameraData>();
            camObj.AddComponent<AudioListener>();
            var follow = camObj.AddComponent<TopDownCameraFollow>();
            var occlusion = camObj.AddComponent<OcclusionFadeController>();

            SerializedObject followSo = new SerializedObject(follow);
            followSo.FindProperty("target").objectReferenceValue = player.transform;
            followSo.ApplyModifiedProperties();

            SerializedObject occSo = new SerializedObject(occlusion);
            occSo.FindProperty("target").objectReferenceValue = player.transform;
            occSo.FindProperty("occluderLayerMask").intValue = LayerMask.GetMask("Obstacle");
            occSo.FindProperty("minFadeAlpha").floatValue = IsometricCameraMath.DefaultOcclusionAlpha;
            occSo.ApplyModifiedProperties();

            camObj.transform.rotation = IsometricCameraMath.GetFixedIsometricRotation();
            camObj.transform.position = player.transform.position + IsometricCameraMath.GetCameraOffset();
        }

        private static GameObject CreateKeroSpitBulletPrefab(Sprite spitBulletSprite, Sprite fallbackBulletSprite)
        {
            GameObject bulletObj = new GameObject("EnemyBullet_KeroSpit");
            int bulletLayer = LayerMask.NameToLayer("EnemyBullet");
            if (bulletLayer >= 0) bulletObj.layer = bulletLayer;

            var col = bulletObj.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.36f;

            var rb = bulletObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var bullet = bulletObj.AddComponent<EnemyBullet>();
            SerializedObject bulletSo = new SerializedObject(bullet);
            bulletSo.FindProperty("speed").floatValue = 10.5f;
            bulletSo.FindProperty("damage").floatValue = 12f;
            bulletSo.FindProperty("lifetime").floatValue = 5f;
            bulletSo.FindProperty("alignBillboardToFlightDirection").boolValue = true;
            bulletSo.FindProperty("spriteForwardOffsetDegrees").floatValue = 180f;
            bulletSo.ApplyModifiedProperties();

            GameObject visualObj = new GameObject("BulletVisual");
            visualObj.transform.SetParent(bulletObj.transform, false);
            visualObj.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
            visualObj.AddComponent<IsometricBillboard>();
            var sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sprite = spitBulletSprite != null ? spitBulletSprite : fallbackBulletSprite;
            sr.color = spitBulletSprite != null ? Color.white : new Color(0.5f, 0.95f, 0.75f);
            sr.sortingLayerName = "Projectiles";
            sr.sortingOrder = 5;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(bulletObj, $"{PrefabsDir}/EnemyBullet_KeroSpit.prefab");
            Object.DestroyImmediate(bulletObj);
            return prefab;
        }

        private static GameObject CreateKeroEnemyPrefab(
            Sprite frontSprite,
            Sprite backSprite,
            Sprite windupSprite,
            Sprite fireSprite,
            Sprite shadowSprite,
            GameObject spitBulletPrefab)
        {
            GameObject keroObj = new GameObject("Enemy_Kero");
            keroObj.tag = "Enemy";
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0) keroObj.layer = enemyLayer;

            var rb = keroObj.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeAll;

            var col = keroObj.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.725f, 0f);
            col.height = 1.45f;
            col.radius = 0.52f;

            var health = keroObj.AddComponent<Health>();
            SerializedObject healthSo = new SerializedObject(health);
            healthSo.FindProperty("maxHealth").floatValue = 80f;
            healthSo.ApplyModifiedProperties();

            var healthBar = keroObj.AddComponent<EnemyHealthBar>();
            SerializedObject hbSo = new SerializedObject(healthBar);
            hbSo.FindProperty("verticalOffset").floatValue = 1.78f;
            hbSo.FindProperty("barWidth").floatValue = 1.25f;
            hbSo.FindProperty("barHeight").floatValue = 0.16f;
            hbSo.FindProperty("hideWhenFull").boolValue = false;
            hbSo.ApplyModifiedProperties();

            var emitter = keroObj.AddComponent<EnemyBulletEmitter>();
            var ai = keroObj.AddComponent<EnemyAI>();

            CreateAlignedGroundShadow(keroObj.transform, shadowSprite, 1.15f, 0.44f, 0.06f, 0.03f, 0.48f);

            GameObject billboardObj = new GameObject("VisualBillboard");
            billboardObj.transform.SetParent(keroObj.transform, false);
            billboardObj.transform.localPosition = Vector3.zero;
            billboardObj.AddComponent<IsometricBillboard>();
            var keroSortingGroup = billboardObj.AddComponent<SortingGroup>();
            keroSortingGroup.sortingLayerName = "Actors";
            keroSortingGroup.sortingOrder = 0;

            GameObject bodyObj = new GameObject("BodySprite");
            bodyObj.transform.SetParent(billboardObj.transform, false);
            bodyObj.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            var sr = bodyObj.AddComponent<SpriteRenderer>();
            sr.sprite = frontSprite;
            sr.sortingLayerName = "Actors";
            sr.sortingOrder = 0;

            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(keroObj.transform, false);
            firePoint.transform.localPosition = new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);

            SerializedObject emitterSo = new SerializedObject(emitter);
            emitterSo.FindProperty("bulletPrefab").objectReferenceValue = spitBulletPrefab;
            emitterSo.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
            emitterSo.ApplyModifiedProperties();

            SerializedObject aiSo = new SerializedObject(ai);
            aiSo.FindProperty("isStationary").boolValue = true;
            aiSo.FindProperty("detectionRadius").floatValue = 24f;
            aiSo.FindProperty("attackRadius").floatValue = 18f;
            aiSo.FindProperty("moveSpeed").floatValue = 0f;
            aiSo.FindProperty("attackInterval").floatValue = 3.0f;
            aiSo.FindProperty("defaultPattern").enumValueIndex = (int)EnemyAI.AttackPattern.AimShot;
            aiSo.FindProperty("attackWindupDuration").floatValue = 0.45f;
            aiSo.FindProperty("attackFirePoseDuration").floatValue = 0.30f;
            aiSo.FindProperty("bulletSpeed").floatValue = 10.5f;
            aiSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            aiSo.FindProperty("frontIdleSprite").objectReferenceValue = frontSprite;
            aiSo.FindProperty("backIdleSprite").objectReferenceValue = backSprite;
            aiSo.FindProperty("attackWindupSprite").objectReferenceValue = windupSprite;
            aiSo.FindProperty("attackFireSprite").objectReferenceValue = fireSprite;
            aiSo.FindProperty("dropResourceType").enumValueIndex = (int)ResourceType.ToxicSac;
            aiSo.ApplyModifiedProperties();

            GameObject keroPrefab = PrefabUtility.SaveAsPrefabAsset(keroObj, $"{PrefabsDir}/Enemy_Kero.prefab");
            Object.DestroyImmediate(keroObj);
            return keroPrefab;
        }

        private static void SpawnStationaryEnemyWithRespawner(GameObject enemyPrefab, Vector3 spawnPos)
        {
            GameObject initialEnemy = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab);
            initialEnemy.transform.position = spawnPos;

            GameObject spawnerObj = new GameObject("Enemy_Spawner");
            spawnerObj.transform.position = spawnPos;
            var respawner = spawnerObj.AddComponent<EnemyRespawner2D>();
            SerializedObject respSo = new SerializedObject(respawner);
            respSo.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
            respSo.FindProperty("currentEnemy").objectReferenceValue = initialEnemy;
            respSo.FindProperty("respawnDelay").floatValue = 3.0f;
            respSo.ApplyModifiedProperties();
        }

        private static void CreateSingleStationaryEnemy(Sprite enemySprite, Sprite shadowSprite, GameObject bulletPrefab)
        {
            Vector3 spawnPos = new Vector3(5f, 0f, -2f);

            GameObject enemyTemplate = new GameObject("Enemy_Golem");
            enemyTemplate.tag = "Enemy";
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0) enemyTemplate.layer = enemyLayer;

            var rb = enemyTemplate.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeAll;

            var col = enemyTemplate.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.height = 1.6f;
            col.radius = 0.55f;

            enemyTemplate.AddComponent<Health>();
            var healthBar = enemyTemplate.AddComponent<EnemyHealthBar>();
            SerializedObject hbSo = new SerializedObject(healthBar);
            hbSo.FindProperty("verticalOffset").floatValue = 1.95f;
            hbSo.FindProperty("barWidth").floatValue = 1.40f;
            hbSo.FindProperty("barHeight").floatValue = 0.17f;
            hbSo.FindProperty("hideWhenFull").boolValue = false;
            hbSo.ApplyModifiedProperties();
            var emitter = enemyTemplate.AddComponent<EnemyBulletEmitter>();
            var ai = enemyTemplate.AddComponent<EnemyAI>();

            CreateAlignedGroundShadow(enemyTemplate.transform, shadowSprite, 1.15f, 0.44f, 0.06f, 0.03f, 0.48f);

            GameObject billboardObj = new GameObject("VisualBillboard");
            billboardObj.transform.SetParent(enemyTemplate.transform, false);
            billboardObj.transform.localPosition = Vector3.zero;
            billboardObj.AddComponent<IsometricBillboard>();
            var golemSortingGroup = billboardObj.AddComponent<SortingGroup>();
            golemSortingGroup.sortingLayerName = "Actors";
            golemSortingGroup.sortingOrder = 0;

            float enemyOffsetY = enemySprite != null ? -enemySprite.bounds.min.y : 0.6f;
            GameObject bodyObj = new GameObject("BodySprite");
            bodyObj.transform.SetParent(billboardObj.transform, false);
            bodyObj.transform.localPosition = new Vector3(0f, enemyOffsetY, 0f);
            var sr = bodyObj.AddComponent<SpriteRenderer>();
            sr.sprite = enemySprite;
            sr.sortingLayerName = "Actors";
            sr.sortingOrder = 0;

            GameObject firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(enemyTemplate.transform, false);
            firePoint.transform.localPosition = new Vector3(0f, IsometricCameraMath.DefaultAimPlaneHeight, 0f);

            SerializedObject emitterSo = new SerializedObject(emitter);
            emitterSo.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
            emitterSo.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
            emitterSo.ApplyModifiedProperties();

            SerializedObject aiSo = new SerializedObject(ai);
            aiSo.FindProperty("isStationary").boolValue = true;
            aiSo.FindProperty("detectionRadius").floatValue = 30f;
            aiSo.FindProperty("attackRadius").floatValue = 30f;
            aiSo.FindProperty("attackInterval").floatValue = 5.0f;
            aiSo.FindProperty("defaultPattern").enumValueIndex = (int)EnemyAI.AttackPattern.AimShot;
            aiSo.ApplyModifiedProperties();

            GameObject enemyPrefab = PrefabUtility.SaveAsPrefabAsset(enemyTemplate, $"{PrefabsDir}/Enemy_Golem.prefab");
            Object.DestroyImmediate(enemyTemplate);

            GameObject initialEnemy = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab);
            initialEnemy.transform.position = spawnPos;

            GameObject spawnerObj = new GameObject("Enemy_Spawner");
            spawnerObj.transform.position = spawnPos;
            var respawner = spawnerObj.AddComponent<EnemyRespawner2D>();
            SerializedObject respSo = new SerializedObject(respawner);
            respSo.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
            respSo.FindProperty("currentEnemy").objectReferenceValue = initialEnemy;
            respSo.FindProperty("respawnDelay").floatValue = 3.0f;
            respSo.ApplyModifiedProperties();
        }

        private static void CreateOcclusionFadeProps(Sprite shadowSprite)
        {
            Sprite treeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_Prop_ForestTree.png");
            Sprite pillarSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_Prop_RuinPillar.png");

            if (treeSprite != null && pillarSprite != null)
            {
                Material spriteOcclusionMat = LoadOrCreateSpriteOcclusionMaterial();
                GameObject pillarPrefab = CreateRuinPillar2DPrefab(pillarSprite, shadowSprite, spriteOcclusionMat);
                GameObject treePrefab = CreateForestTree2DPrefab(treeSprite, shadowSprite, spriteOcclusionMat);

                GameObject pillarInstance = (GameObject)PrefabUtility.InstantiatePrefab(pillarPrefab);
                pillarInstance.transform.position = new Vector3(-4.5f, 0f, -0.5f);

                GameObject treeInstance = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
                treeInstance.transform.position = new Vector3(0.5f, 0f, 4.5f);
                return;
            }

            Shader occlusionShader = Shader.Find("ArcherCraftor/URP/OcclusionFadeCutout");
            if (occlusionShader == null)
            {
                occlusionShader = Shader.Find("Universal Render Pipeline/Lit");
            }

            Material stoneMat = LoadOrCreateOcclusionMaterial("Assets/Materials/Mat_OccluderStone.mat", occlusionShader, new Color(0.48f, 0.50f, 0.54f, 1f));
            Material barkMat = LoadOrCreateOcclusionMaterial("Assets/Materials/Mat_OccluderBark.mat", occlusionShader, new Color(0.36f, 0.24f, 0.16f, 1f));
            Material leafMat = LoadOrCreateOcclusionMaterial("Assets/Materials/Mat_OccluderLeaf.mat", occlusionShader, new Color(0.18f, 0.46f, 0.24f, 1f));

            int obstacleLayer = LayerMask.NameToLayer("Obstacle");

            // 폴백 3D 기둥
            GameObject pillar = new GameObject("Occluder_RuinPillar");
            pillar.tag = "Obstacle";
            if (obstacleLayer >= 0) pillar.layer = obstacleLayer;
            pillar.transform.position = new Vector3(-4.5f, 0f, -0.5f);
            var pillarCol = pillar.AddComponent<BoxCollider>();
            pillarCol.center = new Vector3(0f, 2.0f, 0f);
            pillarCol.size = new Vector3(1.8f, 4.0f, 1.8f);
            pillar.AddComponent<OcclusionFadeTarget>();

            CreatePrimitiveVisual(pillar.transform, "PillarShaft", PrimitiveType.Cube,
                new Vector3(0f, 2.0f, 0f), new Vector3(1.5f, 4.0f, 1.5f), stoneMat);
            CreatePrimitiveVisual(pillar.transform, "PillarCap", PrimitiveType.Cube,
                new Vector3(0f, 4.15f, 0f), new Vector3(2.1f, 0.35f, 2.1f), stoneMat);

            // 폴백 3D 나무
            GameObject tree = new GameObject("Occluder_ForestTree");
            tree.tag = "Obstacle";
            if (obstacleLayer >= 0) tree.layer = obstacleLayer;
            tree.transform.position = new Vector3(0.5f, 0f, 4.5f);
            var treeCol = tree.AddComponent<BoxCollider>();
            treeCol.center = new Vector3(0f, 2.1f, 0f);
            treeCol.size = new Vector3(2.4f, 4.2f, 2.4f);
            tree.AddComponent<OcclusionFadeTarget>();

            CreatePrimitiveVisual(tree.transform, "TreeTrunk", PrimitiveType.Cylinder,
                new Vector3(0f, 1.1f, 0f), new Vector3(0.65f, 1.1f, 0.65f), barkMat);
            CreatePrimitiveVisual(tree.transform, "TreeCanopy", PrimitiveType.Sphere,
                new Vector3(0f, 2.9f, 0f), new Vector3(2.8f, 2.4f, 2.8f), leafMat);
        }

        private static Material LoadOrCreateSpriteOcclusionMaterial()
        {
            Shader spriteShader = Shader.Find("ArcherCraftor/URP/SpriteOcclusionFade");
            if (spriteShader == null)
            {
                spriteShader = Shader.Find("Sprites/Default");
            }

            const string matPath = "Assets/Materials/Mat_SpriteOcclusionFade.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(spriteShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (spriteShader != null && mat.shader != spriteShader)
            {
                mat.shader = spriteShader;
            }

            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_OcclusionFade")) mat.SetFloat("_OcclusionFade", 1.0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static PhysicsMaterial LoadOrCreateZeroFrictionPhysicsMaterial()
        {
            const string matPath = "Assets/Materials/PhysMat_ZeroFriction.physicMaterial";
            PhysicsMaterial mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(matPath);
            if (mat == null)
            {
                mat = new PhysicsMaterial("PhysMat_ZeroFriction")
                {
                    dynamicFriction = 0f,
                    staticFriction = 0f,
                    bounciness = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum,
                    bounceCombine = PhysicsMaterialCombine.Minimum
                };
                AssetDatabase.CreateAsset(mat, matPath);
                AssetDatabase.SaveAssets();
            }
            else
            {
                mat.dynamicFriction = 0f;
                mat.staticFriction = 0f;
                mat.bounciness = 0f;
                mat.frictionCombine = PhysicsMaterialCombine.Minimum;
                mat.bounceCombine = PhysicsMaterialCombine.Minimum;
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static GameObject CreateForestTree2DPrefab(Sprite treeSprite, Sprite shadowSprite, Material spriteOcclusionMat)
        {
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            GameObject root = new GameObject("Occluder_ForestTree");
            root.tag = "Obstacle";
            if (obstacleLayer >= 0) root.layer = obstacleLayer;

            var trunkCol = root.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, 0.85f, 0f);
            trunkCol.radius = 0.42f;
            trunkCol.height = 1.70f;
            trunkCol.sharedMaterial = LoadOrCreateZeroFrictionPhysicsMaterial();

            var fadeTarget = root.AddComponent<OcclusionFadeTarget>();

            GameObject canopyObj = new GameObject("CanopyOccluder");
            canopyObj.tag = "Obstacle";
            if (obstacleLayer >= 0) canopyObj.layer = obstacleLayer;
            canopyObj.transform.SetParent(root.transform, false);
            var canopyCol = canopyObj.AddComponent<BoxCollider>();
            canopyCol.isTrigger = true;
            canopyCol.center = new Vector3(0f, 2.95f, 0f);
            canopyCol.size = new Vector3(3.4f, 2.3f, 2.8f);

            CreateAlignedGroundShadow(root.transform, shadowSprite, 3.10f, 0.46f, 0.14f, 0.06f, 0.46f);
            SpriteRenderer propSr = CreatePropBillboardSprite(root.transform, treeSprite, spriteOcclusionMat, 2.05f);
            fadeTarget.SetTargetRenderers(propSr);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/Prop_ForestTree.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateRuinPillar2DPrefab(Sprite pillarSprite, Sprite shadowSprite, Material spriteOcclusionMat)
        {
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            GameObject root = new GameObject("Occluder_RuinPillar");
            root.tag = "Obstacle";
            if (obstacleLayer >= 0) root.layer = obstacleLayer;

            var pillarCol = root.AddComponent<CapsuleCollider>();
            pillarCol.center = new Vector3(0f, 1.90f, 0f);
            pillarCol.radius = 0.62f;
            pillarCol.height = 3.80f;
            pillarCol.sharedMaterial = LoadOrCreateZeroFrictionPhysicsMaterial();

            var fadeTarget = root.AddComponent<OcclusionFadeTarget>();

            CreateAlignedGroundShadow(root.transform, shadowSprite, 2.05f, 0.48f, 0.14f, 0.05f, 0.50f);
            SpriteRenderer propSr = CreatePropBillboardSprite(root.transform, pillarSprite, spriteOcclusionMat, 1.97f);
            fadeTarget.SetTargetRenderers(propSr);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/Prop_RuinPillar.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Sprite LoadGroundShadowSprite(Sprite fallback)
        {
            Sprite softShadow = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Spr_SoftShadow.png");
            return softShadow != null ? softShadow : fallback;
        }

        private static void CreateAlignedGroundShadow(
            Transform parent,
            Sprite shadowSprite,
            float width,
            float screenRatio,
            float offsetRight,
            float offsetBack,
            float alpha)
        {
            GameObject shadowObj = new GameObject("ShadowDisc");
            shadowObj.transform.SetParent(parent, false);
            var shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = shadowSprite;
            shadowSr.color = new Color(0.04f, 0.07f, 0.03f, alpha);
            shadowSr.sortingLayerName = "GroundDecal";
            shadowSr.sortingOrder = 1;

            var groundShadow = shadowObj.AddComponent<IsometricGroundShadow>();
            groundShadow.Configure(width, screenRatio, offsetRight, offsetBack, 0.015f);
        }

        private static SpriteRenderer CreatePropBillboardSprite(Transform parent, Sprite sprite, Material mat, float localY)
        {
            GameObject billboardObj = new GameObject("VisualBillboard");
            billboardObj.transform.SetParent(parent, false);
            billboardObj.transform.localPosition = Vector3.zero;
            billboardObj.AddComponent<IsometricBillboard>();
            var propSortingGroup = billboardObj.AddComponent<SortingGroup>();
            propSortingGroup.sortingLayerName = "Actors";
            propSortingGroup.sortingOrder = 0;

            GameObject spriteObj = new GameObject("PropSprite");
            spriteObj.transform.SetParent(billboardObj.transform, false);
            spriteObj.transform.localPosition = new Vector3(0f, localY, 0f);
            var sr = spriteObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingLayerName = "Actors";
            sr.sortingOrder = 0;
            return sr;
        }

        private static Material LoadOrCreateOcclusionMaterial(string assetPath, Shader shader, Color baseColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_OcclusionFade")) mat.SetFloat("_OcclusionFade", 1.0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreatePrimitiveVisual(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material sharedMat)
        {
            GameObject prim = GameObject.CreatePrimitive(type);
            prim.name = name;
            prim.transform.SetParent(parent, false);
            prim.transform.localPosition = localPos;
            prim.transform.localScale = localScale;

            if (prim.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }
            if (prim.TryGetComponent<Renderer>(out var r) && sharedMat != null)
            {
                r.sharedMaterial = sharedMat;
            }
        }

        private static void CreateMinimalUI(GameObject player, Sprite circleSprite, Sprite ringSprite, HudSpriteBundle hudSprites)
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                var uiInputModule = esObj.AddComponent<InputSystemUIInputModule>();
                uiInputModule.AssignDefaultActions();
            }

            GameObject canvasObj = new GameObject("InGame_Canvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 마우스 크로스헤어 & 차징 링
            GameObject crosshairObj = new GameObject("AimCrosshair", typeof(RectTransform));
            crosshairObj.transform.SetParent(canvasObj.transform, false);
            var crosshairRect = crosshairObj.GetComponent<RectTransform>();
            crosshairRect.sizeDelta = new Vector2(44f, 44f);

            var centerDot = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            centerDot.transform.SetParent(crosshairObj.transform, false);
            centerDot.GetComponent<RectTransform>().sizeDelta = new Vector2(8f, 8f);
            var dotImg = centerDot.GetComponent<Image>();
            dotImg.sprite = circleSprite;
            dotImg.color = Color.white;
            dotImg.raycastTarget = false;

            var chargeRingObj = new GameObject("ChargeRing", typeof(RectTransform), typeof(Image));
            chargeRingObj.transform.SetParent(crosshairObj.transform, false);
            chargeRingObj.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
            var chargeImg = chargeRingObj.GetComponent<Image>();
            chargeImg.sprite = ringSprite;
            chargeImg.type = Image.Type.Filled;
            chargeImg.fillMethod = Image.FillMethod.Radial360;
            chargeImg.fillAmount = 0f;
            chargeImg.raycastTarget = false;

            GameObject aimConeObj = new GameObject("AimConeGuide");
            var aimConeLine = aimConeObj.AddComponent<LineRenderer>();
            aimConeLine.startWidth = 0.05f;
            aimConeLine.endWidth = 0.05f;
            aimConeLine.alignment = LineAlignment.View;
            aimConeLine.material = new Material(Shader.Find("Sprites/Default"));
            aimConeLine.sortingLayerName = "GroundDecal";
            aimConeLine.sortingOrder = 3;
            aimConeLine.enabled = false;

            var aimUI = canvasObj.AddComponent<AimReticleUI>();
            SerializedObject aimSo = new SerializedObject(aimUI);
            aimSo.FindProperty("playerBow").objectReferenceValue = player.GetComponent<PlayerBow>();
            aimSo.FindProperty("playerController").objectReferenceValue = player.GetComponent<PlayerController>();
            aimSo.FindProperty("crosshairRect").objectReferenceValue = crosshairRect;
            aimSo.FindProperty("chargeFillImage").objectReferenceValue = chargeImg;
            aimSo.FindProperty("aimConeLine").objectReferenceValue = aimConeLine;
            aimSo.ApplyModifiedProperties();

            // -----------------------------------------------------------------
            // 1. 좌상단 체력바 (하단 파란 대시 바 제거, 우드+에메랄드 프레임)
            // -----------------------------------------------------------------
            GameObject healthRoot = CreateUiRect("HealthBarRoot", canvasObj.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -24f), new Vector2(360f, 68f));

            GameObject hpBarFrame = CreateSlicedImage("HealthFrame", healthRoot.transform, hudSprites.woodFrame, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(56f, 0f), new Vector2(296f, 46f));

            GameObject hpTrack = CreateUiImage("HealthTrack", hpBarFrame.transform, hudSprites.bevelFill,
                new Color(0.08f, 0.05f, 0.04f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            RectTransform hpTrackRect = hpTrack.GetComponent<RectTransform>();
            hpTrackRect.offsetMin = new Vector2(12f, 9f);
            hpTrackRect.offsetMax = new Vector2(-10f, -9f);

            GameObject hpTrailObj = CreateUiImage("HealthTrail", hpTrack.transform, hudSprites.bevelFill,
                new Color(0.86f, 0.16f, 0.18f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image hpTrailImg = hpTrailObj.GetComponent<Image>();
            hpTrailImg.type = Image.Type.Filled;
            hpTrailImg.fillMethod = Image.FillMethod.Horizontal;
            hpTrailImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpTrailImg.fillAmount = 1f;

            GameObject hpFillObj = CreateUiImage("HealthFill", hpTrack.transform, hudSprites.bevelFill,
                new Color(0.18f, 0.80f, 0.34f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image hpFillImg = hpFillObj.GetComponent<Image>();
            hpFillImg.type = Image.Type.Filled;
            hpFillImg.fillMethod = Image.FillMethod.Horizontal;
            hpFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpFillImg.fillAmount = 1f;

            Text hpText = CreateOutlinedText("HealthText", hpTrack.transform, uiFont, "HP 100/100", 20, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            GameObject heartCrest = CreateSlicedImage("HeartCrest", healthRoot.transform, hudSprites.woodFrame, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(68f, 68f));
            CreateUiImage("HeartIcon", heartCrest.transform, hudSprites.heart, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(40f, 40f));

            // -----------------------------------------------------------------
            // 2. 하단 중앙 1~5번 소모품 퀵슬롯 바
            // -----------------------------------------------------------------
            GameObject consumableRoot = CreateSlicedImage("ConsumableBarRoot", canvasObj.transform, hudSprites.woodFrame, Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(396f, 86f));
            var hLayout = consumableRoot.AddComponent<HorizontalLayoutGroup>();
            hLayout.padding = new RectOffset(12, 12, 9, 9);
            hLayout.spacing = 8f;
            hLayout.childAlignment = TextAnchor.MiddleCenter;
            hLayout.childControlWidth = false;
            hLayout.childControlHeight = false;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            Button[] slotButtons = new Button[ConsumableQuickBarCore.SlotCount];
            Image[] slotIcons = new Image[ConsumableQuickBarCore.SlotCount];
            Text[] slotCounts = new Text[ConsumableQuickBarCore.SlotCount];
            Image[] slotBorders = new Image[ConsumableQuickBarCore.SlotCount];
            RectTransform[] slotRects = new RectTransform[ConsumableQuickBarCore.SlotCount];

            int[] defaultCounts = { 3, 2, 1, 2, 0 };
            for (int i = 0; i < ConsumableQuickBarCore.SlotCount; i++)
            {
                GameObject slotObj = CreateSlicedImage($"ConsumableSlot_{i + 1}", consumableRoot.transform, hudSprites.slotWell, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(68f, 68f));
                slotObj.GetComponent<Image>().raycastTarget = true;
                Button btn = slotObj.AddComponent<Button>();
                btn.targetGraphic = slotObj.GetComponent<Image>();

                GameObject borderObj = CreateSlicedImage("BorderGlow", slotObj.transform, hudSprites.borderGlow,
                    new Color(1f, 1f, 1f, 0.25f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

                Sprite initialItemSprite = (hudSprites.itemIcons != null && i < hudSprites.itemIcons.Length) ? hudSprites.itemIcons[i] : null;
                GameObject iconObj = CreateUiImage("Icon", slotObj.transform, initialItemSprite, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(44f, 44f));
                Image iconImg = iconObj.GetComponent<Image>();
                iconImg.enabled = initialItemSprite != null;

                CreateOutlinedText("Hotkey", slotObj.transform, uiFont, (i + 1).ToString(), 15, TextAnchor.UpperLeft,
                    new Color(0.99f, 0.85f, 0.45f, 1f),
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(5f, -3f), new Vector2(-8f, -6f));

                string initCountText = i < 4 ? defaultCounts[i].ToString() : string.Empty;
                Text countTxt = CreateOutlinedText("Count", slotObj.transform, uiFont, initCountText, 17, TextAnchor.LowerRight, Color.white,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(4f, 2f), new Vector2(-10f, -6f));

                slotButtons[i] = btn;
                slotIcons[i] = iconImg;
                slotCounts[i] = countTxt;
                slotBorders[i] = borderObj.GetComponent<Image>();
                slotRects[i] = slotObj.GetComponent<RectTransform>();
            }

            GameObject toastObj = CreateUiRect("ActionToast", canvasObj.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 118f), new Vector2(460f, 34f));
            CanvasGroup toastGroup = toastObj.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            Text toastTxt = CreateOutlinedText("ToastText", toastObj.transform, uiFont, string.Empty, 20, TextAnchor.MiddleCenter,
                new Color(1f, 0.90f, 0.58f, 1f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // -----------------------------------------------------------------
            // 3. 우하단 컴팩트 Dual Quiver (배경 축소, 화살 아이콘 대폭 확대)
            // -----------------------------------------------------------------
            GameObject quiverRoot = CreateUiRect("DualQuiverRoot", canvasObj.transform,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-22f, 22f), new Vector2(276f, 182f));

            GameObject quiverBody = CreateSlicedImage("DualQuiverBody", quiverRoot.transform, hudSprites.woodFrame, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(272f, 158f));

            GameObject quiverTab = CreateSlicedImage("DualQuiverTab", quiverRoot.transform, hudSprites.woodFrame, Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 154f), new Vector2(142f, 26f));
            CreateOutlinedText("TabTitle", quiverTab.transform, uiFont, "Dual Quiver", 14, TextAnchor.MiddleCenter,
                new Color(1f, 0.94f, 0.80f, 1f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // L Card (기본 화살)
            GameObject lCard = CreateUiRect("StandardCard", quiverBody.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10f, -4f), new Vector2(96f, 138f));
            CreateUiImage("MouseLIcon", lCard.transform, hudSprites.mouseL, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-8f, -2f), new Vector2(16f, 20f));
            CreateOutlinedText("MouseLText", lCard.transform, uiFont, "L", 14, TextAnchor.MiddleLeft,
                new Color(1f, 0.86f, 0.45f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, -2f), new Vector2(22f, 20f));

            GameObject lWell = CreateSlicedImage("StandardSlotWell", lCard.transform, hudSprites.slotWell, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 2f), new Vector2(92f, 92f));
            CreateSlicedImage("StandardBorder", lWell.transform, hudSprites.borderGlow,
                new Color(0.32f, 0.88f, 0.64f, 0.45f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            CreateUiImage("StandardArrowIcon", lWell.transform, hudSprites.arrowStandard, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(78f, 78f));

            CreateOutlinedText("StandardLabel", lCard.transform, uiFont, "기본 (∞)", 14, TextAnchor.MiddleCenter,
                new Color(1f, 0.94f, 0.80f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -2f), new Vector2(96f, 22f));

            // R Card (특수 화살)
            GameObject rCard = CreateUiRect("SpecialCard", quiverBody.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(114f, -4f), new Vector2(98f, 138f));
            CreateOutlinedText("MouseRText", rCard.transform, uiFont, "R", 14, TextAnchor.MiddleRight,
                new Color(1f, 0.86f, 0.45f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                new Vector2(-4f, -2f), new Vector2(22f, 20f));
            CreateUiImage("MouseRIcon", rCard.transform, hudSprites.mouseR, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(8f, -2f), new Vector2(16f, 20f));

            GameObject rWell = CreateSlicedImage("SpecialSlotWell", rCard.transform, hudSprites.slotWell, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 2f), new Vector2(92f, 92f));
            GameObject rBorder = CreateSlicedImage("SpecialBorder", rWell.transform, hudSprites.borderGlow,
                new Color(1f, 0.72f, 0.2f, 0.9f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            GameObject rAura = CreateUiImage("SpecialAura", rWell.transform, hudSprites.glowDisc,
                new Color(1f, 0.72f, 0.2f, 0.35f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(8f, 8f), new Vector2(74f, 74f));
            GameObject rArrowImg = CreateUiImage("SpecialArrowIcon", rWell.transform, hudSprites.arrowSpecial, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(78f, 78f));

            GameObject qcBadge = CreateUiImage("QuickCraftBadge", rWell.transform, hudSprites.bevelFill,
                new Color(0.96f, 0.66f, 0.14f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(4f, 4f), new Vector2(36f, 18f));
            CreateOutlinedText("QuickCraftText", qcBadge.transform, uiFont, "즉석", 11, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            qcBadge.SetActive(false);

            Text rLabel = CreateOutlinedText("SpecialLabel", rCard.transform, uiFont, "충격 (2/10)", 14, TextAnchor.MiddleCenter,
                new Color(1f, 0.94f, 0.80f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -2f), new Vector2(98f, 22f));

            // W Wheel Rail (우측 끝 5속성 세로 레일)
            GameObject wRail = CreateUiRect("WheelRail", quiverBody.transform,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-8f, -2f), new Vector2(38f, 140f));
            CreateUiImage("MouseWIcon", wRail.transform, hudSprites.mouseW, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -2f), new Vector2(16f, 20f));

            GameObject railList = CreateUiRect("ElementIcons", wRail.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 2f), new Vector2(30f, 114f));
            var vLayout = railList.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 2f;
            vLayout.childAlignment = TextAnchor.MiddleCenter;
            vLayout.childControlWidth = false;
            vLayout.childControlHeight = false;
            vLayout.childForceExpandWidth = false;
            vLayout.childForceExpandHeight = false;

            Button[] railBtns = new Button[5];
            Image[] railHighs = new Image[5];
            Image[] railIcons = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                GameObject eObj = CreateUiImage($"WheelElem_{i}", railList.transform, hudSprites.borderGlow,
                    new Color(0.08f, 0.08f, 0.08f, 0.45f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(21f, 21f));
                eObj.GetComponent<Image>().raycastTarget = true;
                Button eBtn = eObj.AddComponent<Button>();
                eBtn.targetGraphic = eObj.GetComponent<Image>();

                GameObject eIcon = CreateUiImage("Icon", eObj.transform, hudSprites.elemIcons[i], Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(15f, 15f));

                railBtns[i] = eBtn;
                railHighs[i] = eObj.GetComponent<Image>();
                railIcons[i] = eIcon.GetComponent<Image>();
            }

            // -----------------------------------------------------------------
            // 4. 우하단 대시 충전 위젯 (Dual Quiver 바로 좌측, 기본 2회 + 확장형 핍)
            // -----------------------------------------------------------------
            GameObject dashRoot = CreateUiRect("DashStatusRoot", canvasObj.transform,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-308f, 22f), new Vector2(108f, 158f));

            GameObject dashFrame = CreateSlicedImage("DashFrame", dashRoot.transform, hudSprites.woodFrame, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            CreateOutlinedText("DashKeyText", dashFrame.transform, uiFont, "SPACE", 12, TextAnchor.MiddleCenter,
                new Color(1f, 0.86f, 0.45f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f), new Vector2(92f, 18f));

            GameObject dashWell = CreateSlicedImage("DashSlotWell", dashFrame.transform, hudSprites.slotWell, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -30f), new Vector2(76f, 76f));
            GameObject dashBorder = CreateSlicedImage("DashBorder", dashWell.transform, hudSprites.borderGlow,
                new Color(0.26f, 0.90f, 0.86f, 0.90f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            GameObject dashAura = CreateUiImage("DashAura", dashWell.transform, hudSprites.glowDisc,
                new Color(0.26f, 0.90f, 0.86f, 0.34f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(64f, 64f));
            GameObject dashIconObj = CreateUiImage("DashIcon", dashWell.transform, hudSprites.dashIcon, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(56f, 56f));
            GameObject dashCooldownObj = CreateUiImage("DashCooldownOverlay", dashWell.transform, hudSprites.bevelFill,
                new Color(0.04f, 0.08f, 0.12f, 0.68f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform dashCooldownRt = dashCooldownObj.GetComponent<RectTransform>();
            dashCooldownRt.offsetMin = new Vector2(2f, 2f);
            dashCooldownRt.offsetMax = new Vector2(-2f, -2f);
            Image dashCooldownImg = dashCooldownObj.GetComponent<Image>();
            dashCooldownImg.type = Image.Type.Filled;
            dashCooldownImg.fillMethod = Image.FillMethod.Vertical;
            dashCooldownImg.fillOrigin = (int)Image.OriginVertical.Bottom;
            dashCooldownImg.fillAmount = 0f;

            GameObject dashPipsRoot = CreateUiRect("DashChargePips", dashFrame.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -112f), new Vector2(84f, 12f));
            var pipLayout = dashPipsRoot.AddComponent<HorizontalLayoutGroup>();
            pipLayout.spacing = 3f;
            pipLayout.childAlignment = TextAnchor.MiddleCenter;
            pipLayout.childControlWidth = true;
            pipLayout.childControlHeight = true;
            pipLayout.childForceExpandWidth = true;
            pipLayout.childForceExpandHeight = true;

            GameObject[] dashPipContainers = new GameObject[DashChargeCore.MaxAllowedCharges];
            Image[] dashPipFills = new Image[DashChargeCore.MaxAllowedCharges];
            for (int i = 0; i < DashChargeCore.MaxAllowedCharges; i++)
            {
                GameObject pipObj = CreateUiImage($"DashChargePip_{i}", dashPipsRoot.transform, hudSprites.bevelFill,
                    new Color(0.08f, 0.11f, 0.14f, 0.95f),
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

                GameObject pipFillObj = CreateUiImage("Fill", pipObj.transform, hudSprites.bevelFill,
                    new Color(0.26f, 0.92f, 0.86f, 1f),
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                RectTransform pipFillRt = pipFillObj.GetComponent<RectTransform>();
                pipFillRt.offsetMin = new Vector2(1f, 1f);
                pipFillRt.offsetMax = new Vector2(-1f, -1f);
                Image pipFillImg = pipFillObj.GetComponent<Image>();
                pipFillImg.type = Image.Type.Filled;
                pipFillImg.fillMethod = Image.FillMethod.Horizontal;
                pipFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
                pipFillImg.fillAmount = 1f;

                pipObj.SetActive(i < DashChargeCore.DefaultBaseMaxCharges);
                dashPipContainers[i] = pipObj;
                dashPipFills[i] = pipFillImg;
            }

            Text dashCountTxt = CreateOutlinedText("DashCountText", dashFrame.transform, uiFont,
                $"대시 {DashChargeCore.DefaultBaseMaxCharges}/{DashChargeCore.DefaultBaseMaxCharges}",
                13, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.80f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 10f), new Vector2(96f, 20f));

            // InGameHUD 연결
            var hud = canvasObj.AddComponent<InGameHUD>();
            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("healthFillImage").objectReferenceValue = hpFillImg;
            hudSo.FindProperty("healthTrailImage").objectReferenceValue = hpTrailImg;
            hudSo.FindProperty("healthText").objectReferenceValue = hpText;
            hudSo.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<Health>();
            hudSo.FindProperty("playerBow").objectReferenceValue = player.GetComponent<PlayerBow>();

            SetArrayProperty(hudSo, "consumableSlotButtons", slotButtons);
            SetArrayProperty(hudSo, "consumableSlotIcons", slotIcons);
            SetArrayProperty(hudSo, "consumableSlotCounts", slotCounts);
            SetArrayProperty(hudSo, "consumableSlotBorders", slotBorders);
            SetArrayProperty(hudSo, "consumableSlotRects", slotRects);
            SetArrayProperty(hudSo, "consumableItemSprites", hudSprites.itemIcons);
            hudSo.FindProperty("toastText").objectReferenceValue = toastTxt;
            hudSo.FindProperty("toastCanvasGroup").objectReferenceValue = toastGroup;

            hudSo.FindProperty("standardCardRect").objectReferenceValue = lCard.GetComponent<RectTransform>();
            hudSo.FindProperty("specialCardRect").objectReferenceValue = rCard.GetComponent<RectTransform>();
            hudSo.FindProperty("specialArrowTipImage").objectReferenceValue = rArrowImg.GetComponent<Image>();
            hudSo.FindProperty("specialArrowAuraImage").objectReferenceValue = rAura.GetComponent<Image>();
            hudSo.FindProperty("specialArrowBorderImage").objectReferenceValue = rBorder.GetComponent<Image>();
            hudSo.FindProperty("specialArrowLabelText").objectReferenceValue = rLabel;
            hudSo.FindProperty("quickCraftBadgeObject").objectReferenceValue = qcBadge;
            SetArrayProperty(hudSo, "wheelRailButtons", railBtns);
            SetArrayProperty(hudSo, "wheelRailHighlights", railHighs);
            SetArrayProperty(hudSo, "wheelRailIcons", railIcons);

            hudSo.FindProperty("playerController").objectReferenceValue = player.GetComponent<PlayerController>();
            hudSo.FindProperty("dashCardRect").objectReferenceValue = dashRoot.GetComponent<RectTransform>();
            hudSo.FindProperty("dashIconImage").objectReferenceValue = dashIconObj.GetComponent<Image>();
            hudSo.FindProperty("dashAuraImage").objectReferenceValue = dashAura.GetComponent<Image>();
            hudSo.FindProperty("dashBorderImage").objectReferenceValue = dashBorder.GetComponent<Image>();
            hudSo.FindProperty("dashCooldownOverlay").objectReferenceValue = dashCooldownImg;
            hudSo.FindProperty("dashCountText").objectReferenceValue = dashCountTxt;
            SetArrayProperty(hudSo, "dashPipContainers", dashPipContainers);
            SetArrayProperty(hudSo, "dashPipFills", dashPipFills);

            hudSo.ApplyModifiedProperties();
        }

        private static GameObject CreateUiRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return obj;
        }

        private static GameObject CreateUiImage(string name, Transform parent, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject obj = CreateUiRect(name, parent, anchorMin, anchorMax, pivot, pos, size);
            var img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return obj;
        }

        private static GameObject CreateSlicedImage(string name, Transform parent, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject obj = CreateUiImage(name, parent, sprite, color, anchorMin, anchorMax, pivot, pos, size);
            obj.GetComponent<Image>().type = Image.Type.Sliced;
            return obj;
        }

        private static Text CreateOutlinedText(string name, Transform parent, Font font, string content, int fontSize, TextAnchor alignment, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offsetMin, Vector2 offsetMax)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            if (anchorMin == anchorMax)
            {
                rt.anchoredPosition = offsetMin;
                rt.sizeDelta = offsetMax;
            }
            else
            {
                rt.offsetMin = offsetMin;
                rt.offsetMax = offsetMax;
            }

            var txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;

            var outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.92f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return txt;
        }

        private static void SetArrayProperty<T>(SerializedObject so, string propName, T[] values) where T : Object
        {
            SerializedProperty prop = so.FindProperty(propName);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        #region Procedural 2D Sprite Generators

        private static Sprite LoadExistingOrGenerateSprite(string name, System.Func<Sprite> fallback)
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/{name}.png");
            return existing != null ? existing : fallback();
        }

        private static Sprite SaveAndLoadSprite(string name, Texture2D tex, float pixelsPerUnit = 32f)
        {
            string path = $"{SpritesDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateGridFloorSprite(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color cellA = new Color(0.13f, 0.15f, 0.18f);
            Color cellB = new Color(0.15f, 0.17f, 0.21f);
            Color gridLine = new Color(0.24f, 0.28f, 0.34f);

            int half = size / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isLine = x == 0 || y == 0 || x == half || y == half;
                    bool checker = ((x / half) + (y / half)) % 2 == 0;
                    tex.SetPixel(x, y, isLine ? gridLine : (checker ? cellA : cellB));
                }
            }
            tex.Apply();
            return SaveAndLoadSprite(name, tex, pixelsPerUnit: 32f);
        }

        private static Sprite CreateArcherBodySprite(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            Color cloak = new Color(0.2f, 0.72f, 0.42f);
            Color hood = new Color(0.14f, 0.52f, 0.3f);
            Color face = new Color(0.95f, 0.85f, 0.72f);

            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / (size * 0.35f);
                    float dy = (y - c) / (size * 0.42f);
                    float d = dx * dx + dy * dy;

                    if (d > 1.0f) tex.SetPixel(x, y, clear);
                    else if (y > size * 0.65f) tex.SetPixel(x, y, hood);
                    else if (y > size * 0.48f && Mathf.Abs(x - c) < size * 0.18f) tex.SetPixel(x, y, face);
                    else tex.SetPixel(x, y, cloak);
                }
            }
            tex.Apply();
            return SaveAndLoadSprite(name, tex);
        }

        private static Sprite CreateEnemyGolemSprite(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            Color body = new Color(0.75f, 0.25f, 0.25f);
            Color core = new Color(1f, 0.45f, 0.2f);
            Color dark = new Color(0.35f, 0.12f, 0.14f);

            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - c) / (size * 0.42f);
                    float dy = Mathf.Abs(y - c) / (size * 0.42f);
                    if (dx > 1f || dy > 1f || dx + dy > 1.55f)
                        tex.SetPixel(x, y, clear);
                    else if (dx < 0.22f && dy < 0.22f)
                        tex.SetPixel(x, y, core);
                    else if (dx > 0.85f || dy > 0.85f)
                        tex.SetPixel(x, y, dark);
                    else
                        tex.SetPixel(x, y, body);
                }
            }
            tex.Apply();
            return SaveAndLoadSprite(name, tex);
        }

        private static Sprite CreateBowSprite(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            Color wood = new Color(0.82f, 0.6f, 0.32f);
            Color stringCol = new Color(0.85f, 0.96f, 1f, 0.8f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ny = (y - size * 0.5f) / (size * 0.42f);
                    float arcX = size * 0.65f - (ny * ny) * (size * 0.35f);
                    if (Mathf.Abs(ny) <= 1f && Mathf.Abs(x - arcX) <= 2.2f)
                        tex.SetPixel(x, y, wood);
                    else if (Mathf.Abs(ny) <= 0.95f && Mathf.Abs(x - size * 0.3f) <= 0.8f)
                        tex.SetPixel(x, y, stringCol);
                    else
                        tex.SetPixel(x, y, clear);
                }
            }
            tex.Apply();
            return SaveAndLoadSprite(name, tex);
        }

        private static Sprite CreateArrowSprite(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            int mid = size / 2;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dy = Mathf.Abs(y - mid);
                    bool isShaft = x >= 4 && x < size - 6 && dy <= 1;
                    bool isTip = x >= size - 9 && dy <= (size - 1 - x) / 2;
                    bool isFletch = x >= 2 && x <= 7 && dy <= 3 && dy >= 1;
                    tex.SetPixel(x, y, (isShaft || isTip || isFletch) ? Color.white : clear);
                }
            }
            tex.Apply();
            return SaveAndLoadSprite(name, tex);
        }

        private static Sprite CreateCircleSprite(string name, int size, Color fill, Color outline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            float c = (size - 1) * 0.5f;
            float r = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (d > r) tex.SetPixel(x, y, clear);
                    else if (outline.a > 0f && d > r - 2.5f) tex.SetPixel(x, y, outline);
                    else tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply();
            return SaveAndLoadSprite(name, tex);
        }

        private static Sprite CreateRingSprite(string name, int size, int thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            float c = (size - 1) * 0.5f;
            float outer = size * 0.47f;
            float inner = outer - thickness;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    tex.SetPixel(x, y, (d <= outer && d >= inner) ? Color.white : clear);
                }
            }
            tex.Apply();
            return SaveAndLoadSprite(name, tex, pixelsPerUnit: 64f);
        }

        private static Sprite CreateDiamondSprite(string name, int size, Color fill)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            float c = (size - 1) * 0.5f;
            float r = size * 0.44f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float manhattan = Mathf.Abs(x - c) + Mathf.Abs(y - c);
                    tex.SetPixel(x, y, manhattan <= r ? fill : clear);
                }
            }
            tex.Apply();
            return SaveAndLoadSprite(name, tex);
        }

        #endregion

        #region Project Settings Helpers

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            var existing = EditorBuildSettings.scenes;
            foreach (var s in existing)
            {
                if (s.path == scenePath)
                {
                    s.enabled = true;
                    EditorBuildSettings.scenes = existing;
                    return;
                }
            }

            var updated = new EditorBuildSettingsScene[existing.Length + 1];
            updated[0] = new EditorBuildSettingsScene(scenePath, true);
            for (int i = 0; i < existing.Length; i++)
            {
                updated[i + 1] = existing[i];
            }
            EditorBuildSettings.scenes = updated;
        }

        private static void EnsureTagExists(string tag)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tagsProp = tagManager.FindProperty("tags");

            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue.Equals(tag))
                {
                    return;
                }
            }

            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
            tagManager.ApplyModifiedProperties();
        }

        private static void EnsureURPPipelineAsset()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset existingUrp)
            {
                if (QualitySettings.renderPipeline == null)
                {
                    QualitySettings.renderPipeline = existingUrp;
                }
                return;
            }

            const string urpAssetPath = "Assets/UniversalRenderPipelineAsset.asset";
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(urpAsset, urpAssetPath);
                urpAsset.LoadBuiltinRendererData();
                EditorUtility.SetDirty(urpAsset);
                AssetDatabase.SaveAssets();
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
        }

        #endregion
    }
}
