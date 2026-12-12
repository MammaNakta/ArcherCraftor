using UnityEngine;

namespace ArcherCraftor.Core
{
    /// <summary>
    /// 2.5D 월드 내 2D 스프라이트를 고정 아이소메트릭 카메라 정면으로 정렬하는 경량 빌보드 컴포넌트
    /// </summary>
    [ExecuteAlways]
    public class IsometricBillboard : MonoBehaviour
    {
        private Camera cachedCamera;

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
            transform.rotation = cachedCamera.transform.rotation;
        }
    }
}
