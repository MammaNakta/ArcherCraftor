using System.Collections.Generic;
using UnityEngine;

namespace ArcherCraftor.Core
{
    public enum ElevationSurfaceKind
    {
        EllipticalPlateau,
        Ramp
    }

    /// <summary>
    /// 씬 내 고지대 및 경사로의 높이 볼륨을 Zero-GC 레지스트리에 등록하는 컴포넌트
    /// </summary>
    [ExecuteAlways]
    public class TerrainElevationSurface : MonoBehaviour
    {
        [SerializeField] private ElevationSurfaceKind surfaceKind = ElevationSurfaceKind.EllipticalPlateau;

        [Header("Plateau Settings")]
        [SerializeField] private Vector3 centerWorld;
        [SerializeField] private Vector3 axisRight = Vector3.right;
        [SerializeField] private Vector3 axisForward = Vector3.forward;
        [SerializeField] private float radiusRight = 10f;
        [SerializeField] private float radiusForward = 10f;
        [SerializeField] private float plateauHeight = 2f;

        [Header("Ramp Settings")]
        [SerializeField] private Vector3 rampStartWorld;
        [SerializeField] private Vector3 rampEndWorld;
        [SerializeField] private float rampWidth = 6f;
        [SerializeField] private float rampStartHeight;
        [SerializeField] private float rampEndHeight = 2f;

        public void ConfigurePlateau(
            Vector3 center,
            Vector3 rightAxis,
            Vector3 forwardAxis,
            float rightRadius,
            float forwardRadius,
            float height)
        {
            surfaceKind = ElevationSurfaceKind.EllipticalPlateau;
            centerWorld = center;
            axisRight = rightAxis;
            axisForward = forwardAxis;
            radiusRight = Mathf.Max(0.1f, rightRadius);
            radiusForward = Mathf.Max(0.1f, forwardRadius);
            plateauHeight = height;
        }

        public void ConfigureRamp(
            Vector3 startWorld,
            Vector3 endWorld,
            float width,
            float startHeight,
            float endHeight)
        {
            surfaceKind = ElevationSurfaceKind.Ramp;
            rampStartWorld = startWorld;
            rampEndWorld = endWorld;
            rampWidth = Mathf.Max(0.5f, width);
            rampStartHeight = startHeight;
            rampEndHeight = endHeight;
        }

        public bool EvaluateHeight(Vector3 worldPos, out float height)
        {
            if (surfaceKind == ElevationSurfaceKind.Ramp)
            {
                return TerrainElevationMath.EvaluateRamp(
                    worldPos,
                    rampStartWorld,
                    rampEndWorld,
                    rampWidth,
                    rampStartHeight,
                    rampEndHeight,
                    out height);
            }

            return TerrainElevationMath.EvaluateEllipticalPlateau(
                worldPos,
                centerWorld,
                axisRight,
                axisForward,
                radiusRight,
                radiusForward,
                plateauHeight,
                out height);
        }

        private void OnEnable()
        {
            TerrainElevationRegistry.Register(this);
        }

        private void OnDisable()
        {
            TerrainElevationRegistry.Unregister(this);
        }
    }

    /// <summary>
    /// 런타임 및 에디터에서 할당 없이 현재 XZ 위치의 지형 바닥 높이를 샘플링하는 전역 레지스트리
    /// </summary>
    public static class TerrainElevationRegistry
    {
        private static readonly List<TerrainElevationSurface> Surfaces = new List<TerrainElevationSurface>(32);

        public static bool HasSurfaces => Surfaces.Count > 0;

        public static void Register(TerrainElevationSurface surface)
        {
            if (surface != null && !Surfaces.Contains(surface))
            {
                Surfaces.Add(surface);
            }
        }

        public static void Unregister(TerrainElevationSurface surface)
        {
            if (surface != null)
            {
                Surfaces.Remove(surface);
            }
        }

        public static void Clear()
        {
            Surfaces.Clear();
        }

        public static float SampleGroundHeight(Vector3 worldPos)
        {
            float maxHeight = 0f;
            for (int i = 0; i < Surfaces.Count; i++)
            {
                TerrainElevationSurface surface = Surfaces[i];
                if (surface == null || !surface.isActiveAndEnabled) continue;

                if (surface.EvaluateHeight(worldPos, out float h) && h > maxHeight)
                {
                    maxHeight = h;
                }
            }
            return maxHeight;
        }
    }
}
