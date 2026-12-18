using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArcherCraftor.Core;
using ArcherCraftor.Crafting;
using ArcherCraftor.Enemy;
using ArcherCraftor.Player;

namespace ArcherCraftor.Editor
{
    /// <summary>
    /// 240m x 240m 샌드박스 씬 위에 2.5D 계단식 지형 단차·오르막길·도로·강·숲·적·재료를 배치하는 에디터 빌더
    /// </summary>
    public static class Theme1ForestLayoutBuilder
    {
        private const string LayoutRootName = "Theme1_Forest_Layout";
        private const float MapRadius = 108f;
        private const float MinGroundSize = 240f;

        private const string MeshesDir = "Assets/Meshes/Theme1";
        private const string MaterialsDir = "Assets/Materials";

        private const string TreePrefabPath = "Assets/Prefabs/Prop_ForestTree.prefab";
        private const string PillarPrefabPath = "Assets/Prefabs/Prop_RuinPillar.prefab";
        private const string KeroPrefabPath = "Assets/Prefabs/Enemy_Kero.prefab";
        private const string GolemPrefabPath = "Assets/Prefabs/Enemy_Golem.prefab";
        private const string PickupPrefabPath = "Assets/Prefabs/PickupResource2D.prefab";
        private const string CircleSpritePath = "Assets/Sprites/Spr_Circle.png";
        private const string GroundTilePath = "Assets/Sprites/Spr_GroundTile.png";
        private const string UnlitSpriteMatPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private struct PathSegment
        {
            public Vector2[] Points;
            public float Width;
            public Color Color;
            public int SortingOrder;
            public string Name;
        }

        private struct CircleZone
        {
            public Vector2 MapPos;
            public float Radius;
            public Color Color;
            public string Name;
        }

        private struct PlateauDef
        {
            public string Name;
            public Vector2 CenterMap;
            public float RadiusRight;
            public float RadiusForward;
            public float Height;
            public bool IsSummit;
        }

        private struct RampDef
        {
            public string Name;
            public Vector2 StartMap;
            public Vector2 EndMap;
            public float Width;
            public float StartHeight;
            public float EndHeight;
        }

        private struct TerrainMaterialSet
        {
            public Material PlateauTop;
            public Material SummitTop;
            public Material Cliff;
            public Material Ramp;
        }

        private static readonly Quaternion IsoYaw = Quaternion.Euler(0f, IsometricCameraMath.DefaultYawDegrees, 0f);
        private static readonly Vector3 IsoRight = IsoYaw * Vector3.right;
        private static readonly Vector3 IsoForward = IsoYaw * Vector3.forward;

        private static readonly Color PavedRoadColor = new Color(0.49f, 0.50f, 0.48f, 0.96f);
        private static readonly Color DirtRoadColor = new Color(0.79f, 0.62f, 0.40f, 0.95f);
        private static readonly Color RiverColor = new Color(0.23f, 0.49f, 0.72f, 0.95f);
        private static readonly Color BridgeColor = new Color(0.55f, 0.35f, 0.17f, 1.00f);

        [MenuItem("ArcherCraftor/Build Theme 1 Forest 3-Zone Layout in Active Scene")]
        public static void BuildLayoutInActiveScene()
        {
            ClearLayoutInternal(markDirty: false);
            EnsureGroundSize();
            EnsureFolderExists("Assets/Meshes");
            EnsureFolderExists(MeshesDir);
            EnsureFolderExists(MaterialsDir);

            GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TreePrefabPath);
            GameObject pillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PillarPrefabPath);
            GameObject keroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeroPrefabPath);
            GameObject golemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GolemPrefabPath);
            GameObject pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath);
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            Material lineMat = LoadLineMaterial();
            TerrainMaterialSet terrainMats = LoadOrCreateTerrainMaterials();

            if (treePrefab == null || pillarPrefab == null)
            {
                Debug.LogError("[Theme1ForestLayoutBuilder] Prop_ForestTree.prefab 또는 Prop_RuinPillar.prefab을 찾을 수 없습니다.");
                return;
            }

            GameObject root = new GameObject(LayoutRootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Theme 1 Forest 3-Zone Layout");

            Transform terrainGroup = CreateGroup(root.transform, "00_TerrainElevation");
            Transform pathsGroup = CreateGroup(root.transform, "01_GroundPaths");
            Transform riverGroup = CreateGroup(root.transform, "02_RiverAndBridges");
            Transform treesGroup = CreateGroup(root.transform, "03_ForestTrees");
            Transform pillarsGroup = CreateGroup(root.transform, "04_RuinPillars_Cover");
            Transform actorsGroup = CreateGroup(root.transform, "05_Enemies_And_Resources");

            PlateauDef[] plateaus = BuildPlateauDefinitions();
            RampDef[] ramps = BuildRampDefinitions();
            PathSegment[] roadSegments = BuildRoadDefinitions();
            PathSegment[] riverSegments = BuildRiverDefinitions();
            CircleZone[] waterPonds = BuildPondDefinitions();
            CircleZone[] poiClearings = BuildPoiClearingDefinitions();
            Vector2[] bridgePositions =
            {
                new Vector2(0.46f, 0.24f),
                new Vector2(0.42f, -0.14f),
                new Vector2(0.68f, -0.56f)
            };

            BuildTerrainElevation(terrainGroup, plateaus, ramps, terrainMats);
            BuildGroundPaths(pathsGroup, roadSegments, poiClearings, plateaus, ramps, circleSprite, lineMat);
            BuildRiverAndBridges(riverGroup, riverSegments, waterPonds, bridgePositions, circleSprite, lineMat);
            int treeCount = BuildForestTrees(treesGroup, treePrefab, roadSegments, riverSegments, waterPonds, poiClearings, plateaus, ramps);
            int pillarCount = BuildRuinPillars(pillarsGroup, pillarPrefab, plateaus, ramps);
            (int enemyCount, int resourceCount) = BuildEnemiesAndResources(actorsGroup, keroPrefab, golemPrefab, pickupPrefab, plateaus, ramps);

            MovePlayerToStart(plateaus, ramps);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Theme1ForestLayoutBuilder] 2.5D 고저차 레이아웃 배치 완료 — 고지대 {plateaus.Length}개, 오르막길 {ramps.Length}개, 나무 {treeCount}그루, 기둥 {pillarCount}개, 적 {enemyCount}체, 채집물 {resourceCount}개");
        }

        [MenuItem("ArcherCraftor/Clear Theme 1 Forest Layout in Active Scene")]
        public static void ClearLayoutInActiveScene()
        {
            ClearLayoutInternal(markDirty: true);
        }

        private static void ClearLayoutInternal(bool markDirty)
        {
            GameObject existing = GameObject.Find(LayoutRootName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
                if (markDirty)
                {
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                }
            }
        }

        private static void EnsureGroundSize()
        {
            GameObject ground = GameObject.Find("Ground_Grid");
            if (ground == null) return;

            if (ground.TryGetComponent<SpriteRenderer>(out var sr) && sr.drawMode == SpriteDrawMode.Tiled)
            {
                if (sr.size.x < MinGroundSize || sr.size.y < MinGroundSize)
                {
                    Undo.RecordObject(sr, "Expand Ground_Grid to 240x240");
                    sr.size = new Vector2(Mathf.Max(MinGroundSize, sr.size.x), Mathf.Max(MinGroundSize, sr.size.y));
                }
            }
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static Transform CreateGroup(Transform parent, string groupName)
        {
            GameObject go = new GameObject(groupName);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Vector3 MapToWorld(Vector2 mapPos, float y = 0f)
        {
            Vector3 world = (IsoRight * (mapPos.x * MapRadius)) + (IsoForward * (mapPos.y * MapRadius));
            world.y = y;
            return world;
        }

        private static Vector3 MapToWorld(float u, float v, float y = 0f)
        {
            return MapToWorld(new Vector2(u, v), y);
        }

        private static Material LoadLineMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMatPath);
            if (mat == null)
            {
                mat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            }
            return mat;
        }

        private static TerrainMaterialSet LoadOrCreateTerrainMaterials()
        {
            Texture2D grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(GroundTilePath);

            return new TerrainMaterialSet
            {
                PlateauTop = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_TerrainPlateauTop.mat", grassTex, new Color(0.95f, 1.02f, 0.88f, 1f), 0.1f),
                SummitTop = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_TerrainSummitTop.mat", grassTex, new Color(1.04f, 1.10f, 0.94f, 1f), 0.1f),
                Cliff = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_TerrainCliff.mat", null, new Color(0.45f, 0.40f, 0.34f, 1f), 0.15f),
                Ramp = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_TerrainRamp.mat", null, new Color(0.75f, 0.59f, 0.39f, 1f), 0.12f)
            };
        }

        private static Material CreateOrUpdateLitMaterial(string matPath, Texture2D baseMap, Color baseColor, float smoothness)
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null)
            {
                litShader = Shader.Find("Standard");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != litShader)
            {
                mat.shader = litShader;
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static PlateauDef[] BuildPlateauDefinitions()
        {
            return new[]
            {
                new PlateauDef
                {
                    Name = "Plateau_LowHill",
                    CenterMap = new Vector2(0.00f, 0.16f),
                    RadiusRight = 25f,
                    RadiusForward = 19f,
                    Height = 2.4f,
                    IsSummit = false
                },
                new PlateauDef
                {
                    Name = "Plateau_RoadCamp",
                    CenterMap = new Vector2(0.66f, 0.16f),
                    RadiusRight = 21f,
                    RadiusForward = 20f,
                    Height = 1.8f,
                    IsSummit = false
                },
                new PlateauDef
                {
                    Name = "Plateau_NWCamp",
                    CenterMap = new Vector2(-0.27f, 0.53f),
                    RadiusRight = 27f,
                    RadiusForward = 18f,
                    Height = 2.8f,
                    IsSummit = false
                },
                new PlateauDef
                {
                    Name = "Plateau_NorthMidLanding",
                    CenterMap = new Vector2(-0.62f, 0.64f),
                    RadiusRight = 12f,
                    RadiusForward = 10.5f,
                    Height = 4.0f,
                    IsSummit = false
                },
                new PlateauDef
                {
                    Name = "Plateau_NorthSanctuary",
                    CenterMap = new Vector2(-0.42f, 0.80f),
                    RadiusRight = 24f,
                    RadiusForward = 21f,
                    Height = 5.4f,
                    IsSummit = true
                }
            };
        }

        private static RampDef[] BuildRampDefinitions()
        {
            return new[]
            {
                // 낮은 산 (0m -> 2.4m) 3방향 진입로
                new RampDef { Name = "Ramp_LowHill_West", StartMap = new Vector2(-0.34f, 0.28f), EndMap = new Vector2(-0.18f, 0.20f), Width = 6.8f, StartHeight = 0f, EndHeight = 2.4f },
                new RampDef { Name = "Ramp_LowHill_East", StartMap = new Vector2(0.28f, 0.12f), EndMap = new Vector2(0.16f, 0.14f), Width = 6.8f, StartHeight = 0f, EndHeight = 2.4f },
                new RampDef { Name = "Ramp_LowHill_South", StartMap = new Vector2(-0.17f, 0.01f), EndMap = new Vector2(-0.14f, 0.12f), Width = 6.6f, StartHeight = 0f, EndHeight = 2.4f },

                // 도로 캠프 고지 (0m -> 1.8m) 2방향 다리 진입로
                new RampDef { Name = "Ramp_RoadCamp_North", StartMap = new Vector2(0.46f, 0.24f), EndMap = new Vector2(0.58f, 0.19f), Width = 7.4f, StartHeight = 0f, EndHeight = 1.8f },
                new RampDef { Name = "Ramp_RoadCamp_South", StartMap = new Vector2(0.46f, -0.06f), EndMap = new Vector2(0.57f, 0.09f), Width = 6.8f, StartHeight = 0f, EndHeight = 1.8f },

                // 북서쪽 캠프 (0m -> 2.8m) 서남·동측 오르막
                new RampDef { Name = "Ramp_NWCamp_West", StartMap = new Vector2(-0.54f, 0.22f), EndMap = new Vector2(-0.47f, 0.43f), Width = 7.0f, StartHeight = 0f, EndHeight = 2.8f },
                new RampDef { Name = "Ramp_NWCamp_East", StartMap = new Vector2(0.16f, 0.58f), EndMap = new Vector2(-0.04f, 0.56f), Width = 6.8f, StartHeight = 0f, EndHeight = 2.8f },

                // 북산 성소 2단 굽이 오르막 (2.8m -> 4.0m -> 5.4m)
                new RampDef { Name = "Ramp_NorthMountain_Lower", StartMap = new Vector2(-0.48f, 0.47f), EndMap = new Vector2(-0.60f, 0.61f), Width = 6.8f, StartHeight = 2.8f, EndHeight = 4.0f },
                new RampDef { Name = "Ramp_NorthMountain_Upper", StartMap = new Vector2(-0.61f, 0.68f), EndMap = new Vector2(-0.50f, 0.77f), Width = 6.8f, StartHeight = 4.0f, EndHeight = 5.4f }
            };
        }

        private static PathSegment[] BuildRoadDefinitions()
        {
            return new[]
            {
                // 1) 서남 진입 포장도로
                new PathSegment
                {
                    Name = "Road_WestGate_Paved",
                    Width = 7.6f,
                    Color = PavedRoadColor,
                    SortingOrder = -6,
                    Points = new[]
                    {
                        new Vector2(-0.56f, -0.92f),
                        new Vector2(-0.62f, -0.74f),
                        new Vector2(-0.72f, -0.58f),
                        new Vector2(-0.66f, -0.44f)
                    }
                },
                // 2) 동부 주도로
                new PathSegment
                {
                    Name = "Road_EastMain_Paved",
                    Width = 9.2f,
                    Color = PavedRoadColor,
                    SortingOrder = -6,
                    Points = new[]
                    {
                        new Vector2(0.76f, -0.82f),
                        new Vector2(0.46f, -0.56f),
                        new Vector2(0.32f, -0.20f),
                        new Vector2(0.28f, 0.20f),
                        new Vector2(0.22f, 0.62f),
                        new Vector2(0.24f, 0.86f)
                    }
                },
                // 3) 숲길 서측 간선 흙길 (서남 진입 -> 숲길 -> 북서쪽 캠프 오르막)
                new PathSegment
                {
                    Name = "Trail_WestForest",
                    Width = 6.4f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(-0.66f, -0.44f),
                        new Vector2(-0.62f, -0.28f),
                        new Vector2(-0.66f, -0.06f),
                        new Vector2(-0.54f, 0.22f),
                        new Vector2(-0.47f, 0.43f)
                    }
                },
                // 4) 북산 성소 2단 오르막 굽이길
                new PathSegment
                {
                    Name = "Trail_NorthMountain",
                    Width = 6.2f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(-0.47f, 0.43f),
                        new Vector2(-0.54f, 0.54f),
                        new Vector2(-0.62f, 0.64f),
                        new Vector2(-0.50f, 0.77f),
                        new Vector2(-0.42f, 0.80f)
                    }
                },
                // 5) 북서쪽 캠프 ~ 동부 주도로 횡단길
                new PathSegment
                {
                    Name = "Trail_NWCamp_Cross",
                    Width = 6.2f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(-0.47f, 0.43f),
                        new Vector2(-0.27f, 0.53f),
                        new Vector2(-0.04f, 0.56f),
                        new Vector2(0.22f, 0.58f)
                    }
                },
                // 6) 낮은 산 중앙 횡단길 + 동굴 입구 분기
                new PathSegment
                {
                    Name = "Trail_LowHill_Spine",
                    Width = 6.0f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(-0.54f, 0.22f),
                        new Vector2(-0.34f, 0.28f),
                        new Vector2(-0.18f, 0.20f),
                        new Vector2(0.02f, 0.16f),
                        new Vector2(0.16f, 0.14f),
                        new Vector2(0.28f, 0.12f)
                    }
                },
                new PathSegment
                {
                    Name = "Trail_Cave_Branch",
                    Width = 5.8f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(-0.14f, 0.14f),
                        new Vector2(-0.17f, 0.01f),
                        new Vector2(-0.18f, -0.02f),
                        new Vector2(-0.24f, -0.22f),
                        new Vector2(-0.20f, -0.44f)
                    }
                },
                // 7) 중앙 남부 숲길 ~ 벙커 입구 순환로
                new PathSegment
                {
                    Name = "Trail_SouthForest_Loop",
                    Width = 6.4f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(-0.66f, -0.44f),
                        new Vector2(-0.46f, -0.52f),
                        new Vector2(-0.20f, -0.44f),
                        new Vector2(0.06f, -0.52f),
                        new Vector2(0.22f, -0.72f)
                    }
                },
                new PathSegment
                {
                    Name = "Trail_SouthEast_Link",
                    Width = 6.0f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(0.22f, -0.72f),
                        new Vector2(0.38f, -0.56f),
                        new Vector2(0.46f, -0.44f),
                        new Vector2(0.32f, -0.20f)
                    }
                },
                new PathSegment
                {
                    Name = "Trail_Center_BridgeShortcut",
                    Width = 5.8f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(-0.54f, 0.22f),
                        new Vector2(-0.40f, -0.06f),
                        new Vector2(-0.24f, -0.22f)
                    }
                },
                // 8) 동부 도로 캠프 & 강변 초소 다리 진입로
                new PathSegment
                {
                    Name = "Trail_RoadCamp_Approach",
                    Width = 7.0f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(0.28f, 0.20f),
                        new Vector2(0.46f, 0.24f),
                        new Vector2(0.64f, 0.16f)
                    }
                },
                new PathSegment
                {
                    Name = "Trail_RoadCamp_SouthBridge",
                    Width = 6.4f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(0.32f, -0.18f),
                        new Vector2(0.44f, -0.12f),
                        new Vector2(0.57f, 0.09f),
                        new Vector2(0.64f, 0.16f)
                    }
                },
                new PathSegment
                {
                    Name = "Trail_EastRiverOutpost",
                    Width = 6.2f,
                    Color = DirtRoadColor,
                    SortingOrder = -8,
                    Points = new[]
                    {
                        new Vector2(0.46f, -0.56f),
                        new Vector2(0.64f, -0.56f),
                        new Vector2(0.76f, -0.52f)
                    }
                }
            };
        }

        private static PathSegment[] BuildRiverDefinitions()
        {
            return new[]
            {
                new PathSegment
                {
                    Name = "River_EastMain",
                    Width = 8.0f,
                    Color = RiverColor,
                    SortingOrder = -5,
                    Points = new[]
                    {
                        new Vector2(0.50f, 0.34f),
                        new Vector2(0.44f, 0.22f),
                        new Vector2(0.38f, 0.04f),
                        new Vector2(0.42f, -0.18f),
                        new Vector2(0.54f, -0.40f),
                        new Vector2(0.70f, -0.58f),
                        new Vector2(0.84f, -0.70f)
                    }
                }
            };
        }

        private static CircleZone[] BuildPondDefinitions()
        {
            return new[]
            {
                new CircleZone { Name = "Pond_NorthWest", MapPos = new Vector2(-0.74f, 0.34f), Radius = 7.5f, Color = RiverColor },
                new CircleZone { Name = "Lake_EastUpper", MapPos = new Vector2(0.46f, 0.28f), Radius = 7.5f, Color = RiverColor },
                new CircleZone { Name = "Lake_EastCamp", MapPos = new Vector2(0.44f, 0.04f), Radius = 6.8f, Color = RiverColor }
            };
        }

        private static CircleZone[] BuildPoiClearingDefinitions()
        {
            return new[]
            {
                new CircleZone { Name = "Clearing_OriginBuffer", MapPos = new Vector2(0.00f, 0.00f), Radius = 9.0f, Color = DirtRoadColor },
                new CircleZone { Name = "Clearing_ForestTrail", MapPos = new Vector2(-0.62f, -0.26f), Radius = 13.0f, Color = DirtRoadColor },
                new CircleZone { Name = "Clearing_BunkerEntrance", MapPos = new Vector2(0.22f, -0.72f), Radius = 13.5f, Color = DirtRoadColor },
                new CircleZone { Name = "Clearing_RiverOutpost", MapPos = new Vector2(0.46f, -0.44f), Radius = 11.5f, Color = DirtRoadColor },
                new CircleZone { Name = "Clearing_CaveEntrance", MapPos = new Vector2(-0.18f, -0.02f), Radius = 11.0f, Color = DirtRoadColor },
                new CircleZone { Name = "Clearing_LowHill", MapPos = new Vector2(0.02f, 0.16f), Radius = 12.5f, Color = DirtRoadColor },
                new CircleZone { Name = "Clearing_RoadCamp", MapPos = new Vector2(0.66f, 0.16f), Radius = 17.5f, Color = DirtRoadColor },
                new CircleZone { Name = "Clearing_NWCamp", MapPos = new Vector2(-0.26f, 0.54f), Radius = 13.0f, Color = DirtRoadColor },
                new CircleZone { Name = "Clearing_NorthSanctuary", MapPos = new Vector2(-0.42f, 0.80f), Radius = 19.0f, Color = DirtRoadColor }
            };
        }

        private static void BuildTerrainElevation(
            Transform parent,
            PlateauDef[] plateaus,
            RampDef[] ramps,
            TerrainMaterialSet mats)
        {
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");

            // 1) 고지대 메사 메쉬 + 높이 볼륨 + 절벽 둘레 콜라이더
            for (int i = 0; i < plateaus.Length; i++)
            {
                PlateauDef def = plateaus[i];
                Vector3 centerWorld = MapToWorld(def.CenterMap, 0f);

                GameObject plateauObj = new GameObject(def.Name);
                plateauObj.transform.SetParent(parent, false);
                plateauObj.transform.position = centerWorld;

                Mesh mesh = SaveOrUpdateMeshAsset(
                    $"{MeshesDir}/{def.Name}.asset",
                    BuildPlateauMesh(def.Name, def.RadiusRight, def.RadiusForward, def.Height));

                var mf = plateauObj.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                var mr = plateauObj.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { def.IsSummit ? mats.SummitTop : mats.PlateauTop, mats.Cliff };
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;

                var surface = plateauObj.AddComponent<TerrainElevationSurface>();
                surface.ConfigurePlateau(centerWorld, IsoRight, IsoForward, def.RadiusRight, def.RadiusForward, def.Height);

                BuildCliffPerimeterColliders(plateauObj.transform, def, ramps, obstacleLayer);
            }

            // 2) 오르막길 경사로 메쉬 + 높이 볼륨
            for (int i = 0; i < ramps.Length; i++)
            {
                RampDef r = ramps[i];
                Vector3 startWorld = MapToWorld(r.StartMap, 0f);
                Vector3 endWorld = MapToWorld(r.EndMap, 0f);

                GameObject rampObj = new GameObject(r.Name);
                rampObj.transform.SetParent(parent, false);
                rampObj.transform.position = Vector3.zero;

                Mesh mesh = SaveOrUpdateMeshAsset(
                    $"{MeshesDir}/{r.Name}.asset",
                    BuildRampMesh(r.Name, startWorld, endWorld, r.Width, r.StartHeight, r.EndHeight));

                var mf = rampObj.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                var mr = rampObj.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { mats.Ramp, mats.Cliff };
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;

                var surface = rampObj.AddComponent<TerrainElevationSurface>();
                surface.ConfigureRamp(startWorld, endWorld, r.Width, r.StartHeight, r.EndHeight);
            }
        }

        private static Mesh BuildPlateauMesh(string meshName, float radiusRight, float radiusForward, float height)
        {
            const int segments = 48;
            float bevelOut = 2.0f + height * 0.45f;
            float bottomY = -0.05f;

            var verts = new List<Vector3>(segments * 5 + 2);
            var uvs = new List<Vector2>(segments * 5 + 2);
            var topTris = new List<int>(segments * 3);
            var cliffTris = new List<int>(segments * 6);

            // 상단 중심점 (인덱스 0)
            verts.Add(new Vector3(0f, height, 0f));
            uvs.Add(Vector2.zero);

            for (int i = 0; i <= segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                Vector3 topPos = (IsoRight * (cos * radiusRight)) + (IsoForward * (sin * radiusForward));
                topPos.y = height;

                verts.Add(topPos);
                uvs.Add(new Vector2(topPos.x / 8f, topPos.z / 8f));
            }

            for (int i = 0; i < segments; i++)
            {
                int curr = 1 + i;
                int next = 1 + i + 1;
                topTris.Add(0);
                topTris.Add(next);
                topTris.Add(curr);
            }

            int skirtStartIndex = verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                Vector3 topPos = (IsoRight * (cos * radiusRight)) + (IsoForward * (sin * radiusForward));
                topPos.y = height;

                Vector3 botPos = (IsoRight * (cos * (radiusRight + bevelOut))) + (IsoForward * (sin * (radiusForward + bevelOut)));
                botPos.y = bottomY;

                verts.Add(topPos);
                uvs.Add(new Vector2(i / (float)segments * 8f, 1f));
                verts.Add(botPos);
                uvs.Add(new Vector2(i / (float)segments * 8f, 0f));
            }

            for (int i = 0; i < segments; i++)
            {
                int topCurr = skirtStartIndex + i * 2;
                int botCurr = topCurr + 1;
                int topNext = topCurr + 2;
                int botNext = topCurr + 3;

                cliffTris.Add(topCurr);
                cliffTris.Add(topNext);
                cliffTris.Add(botNext);

                cliffTris.Add(topCurr);
                cliffTris.Add(botNext);
                cliffTris.Add(botCurr);
            }

            Mesh mesh = new Mesh { name = meshName };
            mesh.subMeshCount = 2;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(topTris, 0);
            mesh.SetTriangles(cliffTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildRampMesh(
            string meshName,
            Vector3 startWorld,
            Vector3 endWorld,
            float width,
            float startHeight,
            float endHeight)
        {
            Vector3 dir = endWorld - startWorld;
            dir.y = 0f;
            float length = Mathf.Max(0.5f, dir.magnitude);
            dir /= length;

            Vector3 rightSide = Vector3.Cross(Vector3.up, dir).normalized;
            float halfW = width * 0.5f;
            float bermOut = 1.35f;
            float bottomY = -0.05f;

            Vector3 sL = new Vector3(startWorld.x, startHeight, startWorld.z) - rightSide * halfW;
            Vector3 sR = new Vector3(startWorld.x, startHeight, startWorld.z) + rightSide * halfW;
            Vector3 eL = new Vector3(endWorld.x, endHeight, endWorld.z) - rightSide * halfW;
            Vector3 eR = new Vector3(endWorld.x, endHeight, endWorld.z) + rightSide * halfW;

            Vector3 sLB = new Vector3(startWorld.x, bottomY, startWorld.z) - rightSide * (halfW + bermOut);
            Vector3 sRB = new Vector3(startWorld.x, bottomY, startWorld.z) + rightSide * (halfW + bermOut);
            Vector3 eLB = new Vector3(endWorld.x, bottomY, endWorld.z) - rightSide * (halfW + bermOut);
            Vector3 eRB = new Vector3(endWorld.x, bottomY, endWorld.z) + rightSide * (halfW + bermOut);

            var verts = new List<Vector3>
            {
                // 0..3: 상단 경사로 면
                sL, eL, eR, sR,
                // 4..7: 좌측 흙둑 면
                sLB, eLB, eL, sL,
                // 8..11: 우측 흙둑 면
                sR, eR, eRB, sRB
            };

            var uvs = new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(0f, length / 4f), new Vector2(1f, length / 4f), new Vector2(1f, 0f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f)
            };

            int[] topTris = { 0, 1, 2, 0, 2, 3 };
            int[] sideTris =
            {
                4, 5, 6, 4, 6, 7,
                8, 9, 10, 8, 10, 11
            };

            Mesh mesh = new Mesh { name = meshName };
            mesh.subMeshCount = 2;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(topTris, 0);
            mesh.SetTriangles(sideTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SaveOrUpdateMeshAsset(string assetPath, Mesh sourceMesh)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(sourceMesh, assetPath);
                return sourceMesh;
            }

            existing.Clear();
            existing.subMeshCount = sourceMesh.subMeshCount;
            existing.SetVertices(sourceMesh.vertices);
            existing.SetNormals(sourceMesh.normals);
            existing.SetUVs(0, sourceMesh.uv);
            for (int s = 0; s < sourceMesh.subMeshCount; s++)
            {
                existing.SetTriangles(sourceMesh.GetTriangles(s), s);
            }
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(sourceMesh);
            return existing;
        }

        private static void BuildCliffPerimeterColliders(Transform plateauParent, PlateauDef def, RampDef[] ramps, int obstacleLayer)
        {
            const int segments = 28;
            Vector3 centerWorld = MapToWorld(def.CenterMap, 0f);

            for (int i = 0; i < segments; i++)
            {
                float a0 = (Mathf.PI * 2f * i) / segments;
                float a1 = (Mathf.PI * 2f * (i + 1)) / segments;

                Vector3 p0 = centerWorld + (IsoRight * (Mathf.Cos(a0) * def.RadiusRight)) + (IsoForward * (Mathf.Sin(a0) * def.RadiusForward));
                Vector3 p1 = centerWorld + (IsoRight * (Mathf.Cos(a1) * def.RadiusRight)) + (IsoForward * (Mathf.Sin(a1) * def.RadiusForward));
                Vector3 midWorld = (p0 + p1) * 0.5f;

                if (IsPointInsideAnyRampCorridor(midWorld, ramps, margin: 1.5f))
                {
                    continue;
                }

                Vector3 seg = p1 - p0;
                seg.y = 0f;
                float segLen = seg.magnitude;
                if (segLen < 0.2f) continue;

                GameObject colObj = new GameObject($"CliffCollider_{i}");
                colObj.transform.SetParent(plateauParent, false);
                colObj.transform.position = midWorld;
                colObj.transform.rotation = Quaternion.LookRotation(seg.normalized, Vector3.up);
                colObj.tag = "Obstacle";
                if (obstacleLayer >= 0) colObj.layer = obstacleLayer;

                var box = colObj.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, def.Height * 0.5f + 0.55f, 0f);
                box.size = new Vector3(1.6f, def.Height + 1.8f, segLen + 0.5f);
            }
        }

        private static void BuildGroundPaths(
            Transform parent,
            PathSegment[] roads,
            CircleZone[] clearings,
            PlateauDef[] plateaus,
            RampDef[] ramps,
            Sprite circleSprite,
            Material lineMat)
        {
            for (int i = 0; i < roads.Length; i++)
            {
                CreateElevatedGroundLine(parent, roads[i], plateaus, ramps, lineMat, 0.075f);
            }

            if (circleSprite == null) return;

            for (int i = 0; i < clearings.Length; i++)
            {
                if (clearings[i].Name == "Clearing_OriginBuffer") continue;
                Vector3 pos = MapToWorld(clearings[i].MapPos, 0f);
                pos.y = SampleLayoutHeight(pos, plateaus, ramps) + 0.06f;
                CreateGroundDisc(parent, clearings[i].Name, pos, clearings[i].Radius * 2f, clearings[i].Color, circleSprite, -7);
            }
        }

        private static void BuildRiverAndBridges(
            Transform parent,
            PathSegment[] rivers,
            CircleZone[] ponds,
            Vector2[] bridgeMapPositions,
            Sprite circleSprite,
            Material lineMat)
        {
            for (int i = 0; i < rivers.Length; i++)
            {
                CreateMapSpaceLine(parent, rivers[i].Name, rivers[i].Points, rivers[i].Width, rivers[i].Color, rivers[i].SortingOrder, lineMat, 0.022f);
            }

            if (circleSprite != null)
            {
                for (int i = 0; i < ponds.Length; i++)
                {
                    CreateGroundDisc(parent, ponds[i].Name, MapToWorld(ponds[i].MapPos, 0.023f), ponds[i].Radius * 2f, ponds[i].Color, circleSprite, -5);
                }
            }

            Vector2[] riverPts = rivers[0].Points;
            for (int b = 0; b < bridgeMapPositions.Length; b++)
            {
                Vector3 bridgeWorld = MapToWorld(bridgeMapPositions[b], 0.055f);
                Vector3 tangent = FindNearestTangent(riverPts, bridgeMapPositions[b]);
                Vector3 across = Vector3.Cross(Vector3.up, tangent).normalized;

                CreateWorldSpaceLine(
                    parent,
                    $"Bridge_{b + 1}",
                    new[] { bridgeWorld - across * 5.6f, bridgeWorld + across * 5.6f },
                    5.4f,
                    BridgeColor,
                    -2,
                    lineMat);
            }

            int waterLayer = LayerMask.NameToLayer("Water");
            for (int i = 0; i < riverPts.Length - 1; i++)
            {
                Vector3 a = MapToWorld(riverPts[i], 0f);
                Vector3 b = MapToWorld(riverPts[i + 1], 0f);
                const int subSteps = 3;
                for (int s = 0; s < subSteps; s++)
                {
                    float t0 = s / (float)subSteps;
                    float t1 = (s + 1) / (float)subSteps;
                    Vector3 p0 = Vector3.Lerp(a, b, t0);
                    Vector3 p1 = Vector3.Lerp(a, b, t1);
                    Vector3 mid = (p0 + p1) * 0.5f;

                    bool nearBridge = false;
                    for (int br = 0; br < bridgeMapPositions.Length; br++)
                    {
                        if (Vector3.Distance(mid, MapToWorld(bridgeMapPositions[br], 0f)) < 7.0f)
                        {
                            nearBridge = true;
                            break;
                        }
                    }

                    if (nearBridge) continue;

                    GameObject colObj = new GameObject($"RiverCollider_{i}_{s}");
                    colObj.transform.SetParent(parent, false);
                    colObj.transform.position = mid;
                    Vector3 dir = p1 - p0;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.001f)
                    {
                        colObj.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    }
                    if (waterLayer >= 0) colObj.layer = waterLayer;

                    var box = colObj.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 1.0f, 0f);
                    box.size = new Vector3(6.4f, 2.0f, Mathf.Max(2.0f, dir.magnitude));
                }
            }
        }

        private static int BuildForestTrees(
            Transform parent,
            GameObject treePrefab,
            PathSegment[] roads,
            PathSegment[] rivers,
            CircleZone[] ponds,
            CircleZone[] clearings,
            PlateauDef[] plateaus,
            RampDef[] ramps)
        {
            var rng = new System.Random(101);
            int placedCount = 0;

            const float stepX = 6.2f;
            const float stepZ = 5.4f;
            int rowIndex = 0;

            for (float z = -MapRadius; z <= MapRadius; z += stepZ)
            {
                float rowOffset = (rowIndex % 2 == 0) ? 0f : stepX * 0.5f;
                rowIndex++;

                for (float x = -MapRadius; x <= MapRadius; x += stepX)
                {
                    float jitterX = ((float)rng.NextDouble() - 0.5f) * 2.1f;
                    float jitterZ = ((float)rng.NextDouble() - 0.5f) * 2.1f;
                    Vector3 worldPos = new Vector3(x + rowOffset + jitterX, 0f, z + jitterZ);

                    Vector2 mapPos = WorldToMap(worldPos);
                    float islandLimit = EvaluateIslandRadius(mapPos);
                    float r = mapPos.magnitude;

                    if (r > islandLimit) continue;

                    bool isOuterRim = r > islandLimit - 0.18f;
                    if (!isOuterRim && rng.NextDouble() < 0.20) continue;

                    if (IsBlockedByFeature(worldPos, roads, rivers, ponds, clearings, plateaus, ramps)) continue;

                    worldPos.y = SampleLayoutHeight(worldPos, plateaus, ramps);

                    GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, parent);
                    tree.transform.position = worldPos;
                    float scale = Mathf.Lerp(0.86f, 1.24f, (float)rng.NextDouble());
                    tree.transform.localScale = new Vector3(scale, scale, scale);
                    placedCount++;
                }
            }

            return placedCount;
        }

        private static float EvaluateIslandRadius(Vector2 mapPos)
        {
            float angle = Mathf.Atan2(mapPos.y, mapPos.x);
            float wobble = 0.055f * Mathf.Sin(angle * 3f + 0.6f)
                         + 0.040f * Mathf.Cos(angle * 5f - 0.9f);
            float northBias = mapPos.y > 0.3f ? 0.05f : 0f;
            return 0.94f + wobble + northBias;
        }

        private static bool IsBlockedByFeature(
            Vector3 worldPos,
            PathSegment[] roads,
            PathSegment[] rivers,
            CircleZone[] ponds,
            CircleZone[] clearings,
            PlateauDef[] plateaus,
            RampDef[] ramps)
        {
            for (int i = 0; i < clearings.Length; i++)
            {
                Vector3 cWorld = MapToWorld(clearings[i].MapPos, 0f);
                float minDist = clearings[i].Radius + 1.4f;
                if ((worldPos - cWorld).sqrMagnitude < minDist * minDist) return true;
            }

            for (int i = 0; i < ponds.Length; i++)
            {
                Vector3 pWorld = MapToWorld(ponds[i].MapPos, 0f);
                float minDist = ponds[i].Radius + 2.5f;
                if ((worldPos - pWorld).sqrMagnitude < minDist * minDist) return true;
            }

            for (int i = 0; i < roads.Length; i++)
            {
                float clearance = roads[i].Width * 0.5f + 2.9f;
                if (DistanceToPolylineXZ(worldPos, roads[i].Points) < clearance) return true;
            }

            for (int i = 0; i < rivers.Length; i++)
            {
                float clearance = rivers[i].Width * 0.5f + 2.6f;
                if (DistanceToPolylineXZ(worldPos, rivers[i].Points) < clearance) return true;
            }

            if (IsPointInsideAnyRampCorridor(worldPos, ramps, margin: 2.2f))
            {
                return true;
            }

            // 절벽 경사면(고지대 경계 안팎)에는 나무가 공중에 뜨지 않도록 제외
            for (int i = 0; i < plateaus.Length; i++)
            {
                PlateauDef def = plateaus[i];
                Vector3 delta = worldPos - MapToWorld(def.CenterMap, 0f);
                float nx = Vector3.Dot(delta, IsoRight) / def.RadiusRight;
                float nz = Vector3.Dot(delta, IsoForward) / def.RadiusForward;
                float ellSq = nx * nx + nz * nz;
                if (ellSq >= 0.78f && ellSq <= 1.38f)
                {
                    return true;
                }
            }

            return false;
        }

        private static int BuildRuinPillars(Transform parent, GameObject pillarPrefab, PlateauDef[] plateaus, RampDef[] ramps)
        {
            int count = 0;

            Vector2[] zone1Pillars =
            {
                new Vector2(-0.67f, -0.32f),
                new Vector2(-0.56f, -0.20f),
                new Vector2(0.14f, -0.68f),
                new Vector2(0.30f, -0.68f),
                new Vector2(0.22f, -0.80f),
                new Vector2(0.41f, -0.40f),
                new Vector2(0.51f, -0.49f)
            };
            count += SpawnPillarBatch(parent, pillarPrefab, "Z1_Cover", zone1Pillars, plateaus, ramps);

            Vector2[] zone2Pillars =
            {
                new Vector2(-0.23f, 0.03f),
                new Vector2(-0.14f, -0.08f),
                new Vector2(-0.04f, 0.21f),
                new Vector2(0.09f, 0.12f)
            };
            count += SpawnPillarBatch(parent, pillarPrefab, "Z2_Cover", zone2Pillars, plateaus, ramps);

            Vector2 roadCampCenter = new Vector2(0.66f, 0.16f);
            count += SpawnPillarRing(parent, pillarPrefab, "Z2_RoadCamp_Pillar", roadCampCenter, 12.5f, 8, 22.5f, plateaus, ramps);

            Vector2[] zone3Pillars =
            {
                new Vector2(-0.32f, 0.59f),
                new Vector2(-0.20f, 0.50f),
                new Vector2(-0.30f, 0.48f)
            };
            count += SpawnPillarBatch(parent, pillarPrefab, "Z3_Cover", zone3Pillars, plateaus, ramps);

            Vector2 northSanctuaryCenter = new Vector2(-0.42f, 0.80f);
            count += SpawnPillarRing(parent, pillarPrefab, "Z3_Sanctuary_Pillar", northSanctuaryCenter, 14.5f, 8, 0f, plateaus, ramps);

            return count;
        }

        private static int SpawnPillarBatch(
            Transform parent,
            GameObject pillarPrefab,
            string prefix,
            Vector2[] mapPositions,
            PlateauDef[] plateaus,
            RampDef[] ramps)
        {
            for (int i = 0; i < mapPositions.Length; i++)
            {
                Vector3 pos = MapToWorld(mapPositions[i], 0f);
                pos.y = SampleLayoutHeight(pos, plateaus, ramps);
                GameObject pillar = (GameObject)PrefabUtility.InstantiatePrefab(pillarPrefab, parent);
                pillar.name = $"{prefix}_{i + 1}";
                pillar.transform.position = pos;
            }
            return mapPositions.Length;
        }

        private static int SpawnPillarRing(
            Transform parent,
            GameObject pillarPrefab,
            string prefix,
            Vector2 centerMap,
            float radiusMeters,
            int count,
            float startAngleDeg,
            PlateauDef[] plateaus,
            RampDef[] ramps)
        {
            Vector3 centerWorld = MapToWorld(centerMap, 0f);
            for (int i = 0; i < count; i++)
            {
                float rad = (startAngleDeg + (360f / count) * i) * Mathf.Deg2Rad;
                Vector3 pos = centerWorld + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * radiusMeters;
                pos.y = SampleLayoutHeight(pos, plateaus, ramps);
                GameObject pillar = (GameObject)PrefabUtility.InstantiatePrefab(pillarPrefab, parent);
                pillar.name = $"{prefix}_{i + 1}";
                pillar.transform.position = pos;
            }
            return count;
        }

        private static (int enemies, int resources) BuildEnemiesAndResources(
            Transform parent,
            GameObject keroPrefab,
            GameObject golemPrefab,
            GameObject pickupPrefab,
            PlateauDef[] plateaus,
            RampDef[] ramps)
        {
            int enemyCount = 0;
            int resourceCount = 0;

            enemyCount += SpawnEnemy(parent, keroPrefab, "Z1_Kero_ForestTrail_1", new Vector2(-0.62f, -0.22f), EnemyAI.AttackPattern.SpreadShot, ResourceType.FlintStone, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, keroPrefab, "Z1_Kero_ForestTrail_2", new Vector2(-0.56f, -0.10f), EnemyAI.AttackPattern.AimShot, ResourceType.FlameBerry, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, keroPrefab, "Z1_Kero_Bunker_1", new Vector2(0.18f, -0.72f), EnemyAI.AttackPattern.SpreadShot, ResourceType.FlintStone, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, keroPrefab, "Z1_Kero_RiverOutpost_1", new Vector2(0.46f, -0.46f), EnemyAI.AttackPattern.AimShot, ResourceType.FrostMushroom, 1.0f, plateaus, ramps);

            enemyCount += SpawnEnemy(parent, keroPrefab, "Z2_Kero_Cave_1", new Vector2(-0.18f, -0.02f), EnemyAI.AttackPattern.SpreadShot, ResourceType.FlameBerry, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, keroPrefab, "Z2_Kero_LowHill_1", new Vector2(0.02f, 0.16f), EnemyAI.AttackPattern.AimShot, ResourceType.SparkCrystal, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, keroPrefab, "Z2_Kero_RoadCamp_Guard1", new Vector2(0.60f, 0.22f), EnemyAI.AttackPattern.SpreadShot, ResourceType.FlintStone, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, keroPrefab, "Z2_Kero_RoadCamp_Guard2", new Vector2(0.71f, 0.10f), EnemyAI.AttackPattern.AimShot, ResourceType.ToxicSac, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, golemPrefab, "Z2_Golem_LowHill", new Vector2(0.12f, 0.14f), EnemyAI.AttackPattern.RingBurst, ResourceType.SparkCrystal, 1.05f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, golemPrefab, "Z2_MidBoss_CorruptedRanger", new Vector2(0.66f, 0.16f), EnemyAI.AttackPattern.RingBurst, ResourceType.FlameBerry, 1.30f, plateaus, ramps);

            enemyCount += SpawnEnemy(parent, keroPrefab, "Z3_Kero_NWCamp_1", new Vector2(-0.28f, 0.56f), EnemyAI.AttackPattern.SpreadShot, ResourceType.FrostMushroom, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, keroPrefab, "Z3_Kero_NWCamp_2", new Vector2(-0.22f, 0.52f), EnemyAI.AttackPattern.AimShot, ResourceType.SparkCrystal, 1.0f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, golemPrefab, "Z3_Golem_SanctuaryGuard", new Vector2(-0.62f, 0.64f), EnemyAI.AttackPattern.SpreadShot, ResourceType.FrostMushroom, 1.15f, plateaus, ramps);
            enemyCount += SpawnEnemy(parent, golemPrefab, "Z3_Boss_ForestGuardianDeer", new Vector2(-0.42f, 0.80f), EnemyAI.AttackPattern.RingBurst, ResourceType.ToxicSac, 1.60f, plateaus, ramps);

            (Vector2 pos, ResourceType type)[] pickups =
            {
                (new Vector2(-0.68f, -0.44f), ResourceType.FlintStone),
                (new Vector2(-0.65f, -0.35f), ResourceType.FlameBerry),
                (new Vector2(-0.58f, -0.28f), ResourceType.FlintStone),
                (new Vector2(-0.36f, -0.48f), ResourceType.FlameBerry),
                (new Vector2(0.08f, -0.58f), ResourceType.FlintStone),
                (new Vector2(0.27f, -0.75f), ResourceType.FlameBerry),
                (new Vector2(0.42f, -0.42f), ResourceType.FlintStone),
                (new Vector2(0.72f, -0.55f), ResourceType.FrostMushroom),

                (new Vector2(-0.52f, 0.16f), ResourceType.FlintStone),
                (new Vector2(-0.24f, -0.10f), ResourceType.FrostMushroom),
                (new Vector2(-0.14f, 0.04f), ResourceType.FlameBerry),
                (new Vector2(-0.04f, 0.14f), ResourceType.SparkCrystal),
                (new Vector2(0.08f, 0.19f), ResourceType.FlintStone),
                (new Vector2(0.28f, 0.22f), ResourceType.FlameBerry),
                (new Vector2(0.58f, 0.12f), ResourceType.FlintStone),
                (new Vector2(0.74f, 0.21f), ResourceType.SparkCrystal),
                (new Vector2(0.70f, 0.06f), ResourceType.FlameBerry),
                (new Vector2(0.60f, 0.25f), ResourceType.ToxicSac),

                (new Vector2(-0.46f, 0.44f), ResourceType.FrostMushroom),
                (new Vector2(-0.30f, 0.50f), ResourceType.SparkCrystal),
                (new Vector2(-0.18f, 0.56f), ResourceType.FlintStone),
                (new Vector2(-0.50f, 0.72f), ResourceType.FlintStone),
                (new Vector2(-0.34f, 0.74f), ResourceType.FlameBerry),
                (new Vector2(-0.34f, 0.86f), ResourceType.FrostMushroom),
                (new Vector2(-0.50f, 0.86f), ResourceType.SparkCrystal),
                (new Vector2(-0.42f, 0.70f), ResourceType.ToxicSac)
            };

            for (int i = 0; i < pickups.Length; i++)
            {
                resourceCount += SpawnPickup(parent, pickupPrefab, $"Resource_{i + 1}_{pickups[i].type}", pickups[i].pos, pickups[i].type, plateaus, ramps);
            }

            return (enemyCount, resourceCount);
        }

        private static int SpawnEnemy(
            Transform parent,
            GameObject prefab,
            string objectName,
            Vector2 mapPos,
            EnemyAI.AttackPattern pattern,
            ResourceType dropType,
            float scale,
            PlateauDef[] plateaus,
            RampDef[] ramps)
        {
            if (prefab == null) return 0;

            Vector3 pos = MapToWorld(mapPos, 0f);
            pos.y = SampleLayoutHeight(pos, plateaus, ramps);

            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            enemy.name = objectName;
            enemy.transform.position = pos;
            enemy.transform.localScale = new Vector3(scale, scale, scale);

            if (enemy.TryGetComponent<EnemyAI>(out var ai))
            {
                ai.ConfigurePattern(pattern, dropType);
            }
            return 1;
        }

        private static int SpawnPickup(
            Transform parent,
            GameObject prefab,
            string objectName,
            Vector2 mapPos,
            ResourceType type,
            PlateauDef[] plateaus,
            RampDef[] ramps)
        {
            if (prefab == null) return 0;

            Vector3 pos = MapToWorld(mapPos, 0f);
            pos.y = SampleLayoutHeight(pos, plateaus, ramps) + 0.45f;

            GameObject pickup = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            pickup.name = objectName;
            pickup.transform.position = pos;

            if (pickup.TryGetComponent<PickupResource2D>(out var res))
            {
                res.Configure(type, 1);
            }
            return 1;
        }

        private static void MovePlayerToStart(PlateauDef[] plateaus, RampDef[] ramps)
        {
            PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (player == null) return;

            Vector3 startPos = MapToWorld(new Vector2(-0.66f, -0.44f), 0f);
            startPos.y = SampleLayoutHeight(startPos, plateaus, ramps);
            Undo.RecordObject(player.transform, "Move Player to Theme 1 Start");
            player.transform.position = startPos;

            TopDownCameraFollow camFollow = UnityEngine.Object.FindFirstObjectByType<TopDownCameraFollow>();
            if (camFollow != null)
            {
                Undo.RecordObject(camFollow.transform, "Align Camera to Player Start");
                camFollow.transform.position = startPos + IsometricCameraMath.GetCameraOffset(camFollow.PitchDegrees, camFollow.YawDegrees);
            }
        }

        private static float SampleLayoutHeight(Vector3 worldPos, PlateauDef[] plateaus, RampDef[] ramps)
        {
            float maxHeight = 0f;

            for (int i = 0; i < plateaus.Length; i++)
            {
                PlateauDef def = plateaus[i];
                if (TerrainElevationMath.EvaluateEllipticalPlateau(
                    worldPos,
                    MapToWorld(def.CenterMap, 0f),
                    IsoRight,
                    IsoForward,
                    def.RadiusRight,
                    def.RadiusForward,
                    def.Height,
                    out float h) && h > maxHeight)
                {
                    maxHeight = h;
                }
            }

            for (int i = 0; i < ramps.Length; i++)
            {
                RampDef r = ramps[i];
                if (TerrainElevationMath.EvaluateRamp(
                    worldPos,
                    MapToWorld(r.StartMap, 0f),
                    MapToWorld(r.EndMap, 0f),
                    r.Width,
                    r.StartHeight,
                    r.EndHeight,
                    out float h) && h > maxHeight)
                {
                    maxHeight = h;
                }
            }

            return maxHeight;
        }

        private static bool IsPointInsideAnyRampCorridor(Vector3 worldPos, RampDef[] ramps, float margin)
        {
            for (int i = 0; i < ramps.Length; i++)
            {
                Vector3 s = MapToWorld(ramps[i].StartMap, 0f);
                Vector3 e = MapToWorld(ramps[i].EndMap, 0f);
                if (TerrainElevationMath.EvaluateRamp(worldPos, s, e, ramps[i].Width + margin * 2f, 0f, 1f, out _))
                {
                    return true;
                }
            }
            return false;
        }

        private static void CreateElevatedGroundLine(
            Transform parent,
            PathSegment seg,
            PlateauDef[] plateaus,
            RampDef[] ramps,
            Material lineMat,
            float heightOffset)
        {
            var subdivided = new List<Vector3>(seg.Points.Length * 6);
            for (int i = 0; i < seg.Points.Length - 1; i++)
            {
                Vector3 a = MapToWorld(seg.Points[i], 0f);
                Vector3 b = MapToWorld(seg.Points[i + 1], 0f);
                float dist = Vector3.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(dist / 2.5f));
                for (int s = 0; s < steps; s++)
                {
                    if (i > 0 && s == 0) continue;
                    Vector3 p = Vector3.Lerp(a, b, s / (float)steps);
                    p.y = SampleLayoutHeight(p, plateaus, ramps) + heightOffset;
                    subdivided.Add(p);
                }
            }

            Vector3 last = MapToWorld(seg.Points[seg.Points.Length - 1], 0f);
            last.y = SampleLayoutHeight(last, plateaus, ramps) + heightOffset;
            subdivided.Add(last);

            CreateWorldSpaceLine(parent, seg.Name, subdivided.ToArray(), seg.Width, seg.Color, seg.SortingOrder, lineMat);
        }

        private static void CreateMapSpaceLine(
            Transform parent,
            string lineName,
            Vector2[] mapPoints,
            float width,
            Color color,
            int sortingOrder,
            Material lineMat,
            float heightY)
        {
            Vector3[] worldPts = new Vector3[mapPoints.Length];
            for (int i = 0; i < mapPoints.Length; i++)
            {
                worldPts[i] = MapToWorld(mapPoints[i], heightY);
            }

            CreateWorldSpaceLine(parent, lineName, worldPts, width, color, sortingOrder, lineMat);
        }

        private static void CreateWorldSpaceLine(
            Transform parent,
            string lineName,
            Vector3[] worldPoints,
            float width,
            Color color,
            int sortingOrder,
            Material lineMat)
        {
            GameObject go = new GameObject(lineName);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCapVertices = 8;
            lr.numCornerVertices = 6;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = color;
            lr.endColor = color;
            lr.sortingLayerName = "GroundDecal";
            lr.sortingOrder = sortingOrder;
            if (lineMat != null) lr.sharedMaterial = lineMat;
            lr.positionCount = worldPoints.Length;
            lr.SetPositions(worldPoints);
        }

        private static void CreateGroundDisc(
            Transform parent,
            string discName,
            Vector3 worldPos,
            float diameter,
            Color color,
            Sprite sprite,
            int sortingOrder)
        {
            GameObject go = new GameObject(discName);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            float spriteWidth = Mathf.Max(0.1f, sprite.bounds.size.x);
            float scale = diameter / spriteWidth;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = "GroundDecal";
            sr.sortingOrder = sortingOrder;
        }

        private static Vector2 WorldToMap(Vector3 worldPos)
        {
            float u = Vector3.Dot(worldPos, IsoRight) / MapRadius;
            float v = Vector3.Dot(worldPos, IsoForward) / MapRadius;
            return new Vector2(u, v);
        }

        private static Vector3 FindNearestTangent(Vector2[] mapPoints, Vector2 targetMap)
        {
            Vector3 targetWorld = MapToWorld(targetMap, 0f);
            float bestDistSq = float.MaxValue;
            Vector3 bestDir = IsoForward;

            for (int i = 0; i < mapPoints.Length - 1; i++)
            {
                Vector3 a = MapToWorld(mapPoints[i], 0f);
                Vector3 b = MapToWorld(mapPoints[i + 1], 0f);
                Vector3 seg = b - a;
                float lenSq = seg.sqrMagnitude;
                if (lenSq < 1e-4f) continue;

                float t = Mathf.Clamp01(Vector3.Dot(targetWorld - a, seg) / lenSq);
                Vector3 proj = a + seg * t;
                float distSq = (targetWorld - proj).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestDir = seg.normalized;
                }
            }

            return bestDir;
        }

        private static float DistanceToPolylineXZ(Vector3 point, Vector2[] mapPoints)
        {
            float minSq = float.MaxValue;
            for (int i = 0; i < mapPoints.Length - 1; i++)
            {
                Vector3 a = MapToWorld(mapPoints[i], 0f);
                Vector3 b = MapToWorld(mapPoints[i + 1], 0f);
                Vector3 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                if (lenSq < 1e-6f) continue;

                float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / lenSq);
                Vector3 proj = a + ab * t;
                float distSq = (point.x - proj.x) * (point.x - proj.x) + (point.z - proj.z) * (point.z - proj.z);
                if (distSq < minSq) minSq = distSq;
            }
            return Mathf.Sqrt(minSq);
        }
    }
}
