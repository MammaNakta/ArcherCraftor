using System.Collections.Generic;
using UnityEngine;
using ArcherCraftor.Core;

namespace ArcherCraftor.Vision
{
    /// <summary>
    /// 카메라→플레이어 가슴 시선을 가리는 Occluder만 Zero-GC SphereCastNonAlloc + MaterialPropertyBlock으로 반투명 컷아웃 처리합니다.
    /// </summary>
    public class OcclusionFadeController : MonoBehaviour
    {
        [Header("Target & Cast Settings")]
        [SerializeField] private Transform target;
        [Tooltip("가림 시선 판정 목표 높이(플레이어 가슴 높이 권장 0.8m)")]
        [Range(0f, 2f)]
        [SerializeField] private float targetHeightOffset = IsometricCameraMath.DefaultAimPlaneHeight;
        [Tooltip("카메라→플레이어 시선 판정 SphereCast 반경")]
        [Range(0.1f, 2f)]
        [SerializeField] private float sphereCastRadius = 0.55f;
        [SerializeField] private LayerMask occluderLayerMask;

        [Header("Fade Settings")]
        [Tooltip("가림 시 최소 유지 불투명도 (0.20 ~ 0.70, 기본 권장 0.50)")]
        [Range(IsometricCameraMath.MinOcclusionAlpha, IsometricCameraMath.MaxOcclusionAlpha)]
        [SerializeField] private float minFadeAlpha = IsometricCameraMath.DefaultOcclusionAlpha;
        [SerializeField] private float fadeOutSpeed = 7f;
        [SerializeField] private float fadeInSpeed = 5f;

        private readonly RaycastHit[] raycastHits = new RaycastHit[32];
        private readonly HashSet<OcclusionFadeTarget> currentFrameOccluders = new HashSet<OcclusionFadeTarget>();
        private readonly List<OcclusionFadeTarget> trackedOccluders = new List<OcclusionFadeTarget>();
        private readonly List<OcclusionFadeTarget> toRemoveOccluders = new List<OcclusionFadeTarget>();

        public int ActiveOccludedCount => currentFrameOccluders.Count;

        private void Awake()
        {
            if (occluderLayerMask.value == 0)
            {
                int obstacleMask = LayerMask.GetMask("Obstacle");
                if (obstacleMask != 0)
                {
                    occluderLayerMask = obstacleMask;
                }
            }
        }

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void SetOccluderLayerMask(LayerMask mask)
        {
            occluderLayerMask = mask;
        }

        private void LateUpdate()
        {
            currentFrameOccluders.Clear();

            if (target != null && occluderLayerMask.value != 0)
            {
                Vector3 camPos = transform.position;
                Vector3 targetPoint = target.position + Vector3.up * targetHeightOffset;
                Vector3 toTarget = targetPoint - camPos;
                float distance = toTarget.magnitude;

                if (distance > 0.05f)
                {
                    Vector3 dir = toTarget / distance;
                    int hitCount = Physics.SphereCastNonAlloc(
                        camPos,
                        sphereCastRadius,
                        dir,
                        raycastHits,
                        distance,
                        occluderLayerMask,
                        QueryTriggerInteraction.Collide);

                    for (int i = 0; i < hitCount; i++)
                    {
                        Collider col = raycastHits[i].collider;
                        if (col == null) continue;

                        if (!col.TryGetComponent<OcclusionFadeTarget>(out var fadeTarget))
                        {
                            fadeTarget = col.GetComponentInParent<OcclusionFadeTarget>();
                        }

                        if (fadeTarget != null && IsometricCameraMath.IsOccluderInFrontOfTarget(
                            fadeTarget.transform.position,
                            target.position,
                            transform.forward,
                            0.05f))
                        {
                            currentFrameOccluders.Add(fadeTarget);
                            if (!trackedOccluders.Contains(fadeTarget))
                            {
                                trackedOccluders.Add(fadeTarget);
                            }
                        }
                    }
                }
            }

            toRemoveOccluders.Clear();
            for (int i = 0; i < trackedOccluders.Count; i++)
            {
                OcclusionFadeTarget occ = trackedOccluders[i];
                if (occ == null)
                {
                    toRemoveOccluders.Add(occ);
                    continue;
                }

                bool isOccluding = currentFrameOccluders.Contains(occ);
                float nextAlpha = IsometricCameraMath.StepOcclusionFade(
                    occ.CurrentAlpha,
                    isOccluding,
                    minFadeAlpha,
                    fadeOutSpeed,
                    fadeInSpeed,
                    Time.deltaTime);

                occ.SetFade(nextAlpha);

                if (!isOccluding && nextAlpha >= 0.999f)
                {
                    occ.SetFade(1f);
                    toRemoveOccluders.Add(occ);
                }
            }

            for (int i = 0; i < toRemoveOccluders.Count; i++)
            {
                trackedOccluders.Remove(toRemoveOccluders[i]);
            }
        }
    }
}
