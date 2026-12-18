using UnityEngine;

namespace ArcherCraftor.Core
{
    /// <summary>
    /// 고정 아이소메트릭 Orthographic 카메라 추적 + 가슴 높이 Aim Plane 기준 Aim Peek (마우스 자유 회전 없음)
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class TopDownCameraFollow : MonoBehaviour
    {
        [Header("Fixed Isometric Camera")]
        [SerializeField] private Transform target;
        [Tooltip("고정 아이소메트릭 피치 각도(도)")]
        [Range(15f, 60f)]
        [SerializeField] private float pitchDegrees = IsometricCameraMath.DefaultPitchDegrees;
        [Tooltip("고정 아이소메트릭 요 각도(도)")]
        [Range(-180f, 180f)]
        [SerializeField] private float yawDegrees = IsometricCameraMath.DefaultYawDegrees;
        [Tooltip("타깃으로부터 카메라까지의 거리(m)")]
        [Range(8f, 60f)]
        [SerializeField] private float cameraDistance = 28f;
        [SerializeField] private float orthographicSize = 8.5f;
        [SerializeField] private float smoothSpeed = 9f;

        [Header("Aim Peek (가슴 높이 Aim Plane 기준 시야 확장)")]
        [Tooltip("마우스 레이캐스트 기준 수평 조준 평면 높이(m)")]
        [Range(0f, 2f)]
        [SerializeField] private float aimPlaneHeight = IsometricCameraMath.DefaultAimPlaneHeight;
        [Tooltip("마우스 커서 방향으로 카메라를 살짝 이동시키는 배율")]
        [Range(0f, 0.5f)]
        [SerializeField] private float aimPeekMultiplier = 0.22f;
        [SerializeField] private float maxPeekDistance = 3.5f;

        private Camera cam;
        private Vector3 currentVelocity;

        public float YawDegrees => yawDegrees;
        public float PitchDegrees => pitchDegrees;
        public float AimPlaneHeight => aimPlaneHeight;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            transform.rotation = IsometricCameraMath.GetFixedIsometricRotation(pitchDegrees, yawDegrees);
        }

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) target = player.transform;
            }

            if (target != null)
            {
                transform.position = target.position + IsometricCameraMath.GetCameraOffset(pitchDegrees, yawDegrees, cameraDistance);
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            transform.rotation = IsometricCameraMath.GetFixedIsometricRotation(pitchDegrees, yawDegrees);
            Vector3 desiredPosition = target.position + IsometricCameraMath.GetCameraOffset(pitchDegrees, yawDegrees, cameraDistance);

            if (cam != null)
            {
                Ray mouseRay = cam.ScreenPointToRay(GameInput.GetPointerScreenPosition());
                if (IsometricCameraMath.TryIntersectHorizontalPlane(mouseRay, target.position.y + aimPlaneHeight, out Vector3 aimWorld))
                {
                    Vector3 aimOffset = IsometricCameraMath.CalculateAimPeekOffset(
                        target.position,
                        aimWorld,
                        aimPeekMultiplier,
                        maxPeekDistance);
                    desiredPosition += aimOffset;
                }
            }

            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, 1f / Mathf.Max(0.1f, smoothSpeed));
        }
    }
}
