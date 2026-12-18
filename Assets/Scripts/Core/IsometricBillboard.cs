using UnityEngine;

namespace ArcherCraftor.Core
{
    /// <summary>
    /// 2.5D 월드 내 2D 스프라이트를 고정 아이소메트릭 카메라 정면으로 정렬하는 경량 빌보드 컴포넌트
    /// </summary>
    [ExecuteAlways]
    public class IsometricBillboard : MonoBehaviour
    {
        [Tooltip("카메라 평면 기준 추가 Z축 회전 각도(도)")]
        [SerializeField] private float rollDegrees;

        private Camera cachedCamera;

        public float RollDegrees => rollDegrees;

        public void SetRollAngle(float degrees)
        {
            rollDegrees = degrees;
            if (cachedCamera == null)
            {
                cachedCamera = Camera.main;
            }
            ApplyBillboard();
        }

        private void OnEnable()
        {
            cachedCamera = Camera.main;
            ApplyBillboard();
        }

        private void Awake()
        {
            cachedCamera = Camera.main;
        }

        private void Start()
        {
            if (cachedCamera == null)
            {
                cachedCamera = Camera.main;
            }
            ApplyBillboard();
        }

        private void LateUpdate()
        {
            ApplyBillboard();
        }

        private void ApplyBillboard()
        {
            if (cachedCamera == null) return;
            transform.rotation = Mathf.Abs(rollDegrees) > 0.001f
                ? cachedCamera.transform.rotation * Quaternion.Euler(0f, 0f, rollDegrees)
                : cachedCamera.transform.rotation;
        }
    }
}
