using UnityEngine;

namespace ArcherCraftor.Core
{
    /// <summary>
    /// 고정 아이소메트릭 카메라 기울기(Pitch/Yaw)에 맞춰 바닥 그림자의 회전·타원 비율·위치 오프셋을 자동 정렬하는 컴포넌트
    /// </summary>
    [ExecuteAlways]
    public class IsometricGroundShadow : MonoBehaviour
    {
        [Header("Shadow Geometry")]
        [SerializeField] private float shadowWidth = 1.1f;
        [Range(0.15f, 1.2f)]
        [SerializeField] private float screenHeightRatio = 0.44f;
        [SerializeField] private float castOffsetRight = 0.06f;
        [SerializeField] private float castOffsetBack = 0.08f;
        [SerializeField] private float groundY = 0.015f;

        private Camera cachedCamera;
        private float lastPitch = float.NaN;
        private float lastYaw = float.NaN;
        private float lastWidth = float.NaN;
        private float lastRatio = float.NaN;
        private float lastOffsetRight = float.NaN;
        private float lastOffsetBack = float.NaN;
        private float lastGroundY = float.NaN;

        public void Configure(float width, float screenRatio, float offsetRight, float offsetBack, float yOffset = 0.015f)
        {
            shadowWidth = Mathf.Max(0.05f, width);
            screenHeightRatio = Mathf.Clamp(screenRatio, 0.15f, 1.2f);
            castOffsetRight = offsetRight;
            castOffsetBack = offsetBack;
            groundY = yOffset;
            ApplyShadowTransform(force: true);
        }

        private void Awake()
        {
            cachedCamera = Camera.main;
            ApplyShadowTransform(force: true);
        }

        private void OnEnable()
        {
            cachedCamera = Camera.main;
            ApplyShadowTransform(force: true);
        }

        private void Start()
        {
            if (cachedCamera == null)
            {
                cachedCamera = Camera.main;
            }
            ApplyShadowTransform(force: true);
        }

        private void OnValidate()
        {
            ApplyShadowTransform(force: true);
        }

        private void LateUpdate()
        {
            ApplyShadowTransform(force: false);
        }

        private void ApplyShadowTransform(bool force)
        {
            float pitch = IsometricCameraMath.DefaultPitchDegrees;
            float yaw = IsometricCameraMath.DefaultYawDegrees;

            if (cachedCamera != null)
            {
                IsometricCameraMath.ExtractCameraPitchYaw(cachedCamera.transform.forward, out pitch, out yaw);
            }

            if (!force &&
                Mathf.Approximately(pitch, lastPitch) &&
                Mathf.Approximately(yaw, lastYaw) &&
                Mathf.Approximately(shadowWidth, lastWidth) &&
                Mathf.Approximately(screenHeightRatio, lastRatio) &&
                Mathf.Approximately(castOffsetRight, lastOffsetRight) &&
                Mathf.Approximately(castOffsetBack, lastOffsetBack) &&
                Mathf.Approximately(groundY, lastGroundY))
            {
                return;
            }

            lastPitch = pitch;
            lastYaw = yaw;
            lastWidth = shadowWidth;
            lastRatio = screenHeightRatio;
            lastOffsetRight = castOffsetRight;
            lastOffsetBack = castOffsetBack;
            lastGroundY = groundY;

            transform.localRotation = IsometricCameraMath.GetGroundShadowRotation(yaw);
            transform.localScale = IsometricCameraMath.CalculateGroundShadowScale(shadowWidth, screenHeightRatio, pitch);
            transform.localPosition = IsometricCameraMath.CalculateGroundShadowLocalPosition(groundY, castOffsetRight, castOffsetBack, yaw);
        }
    }
}
