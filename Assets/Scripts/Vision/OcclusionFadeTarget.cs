using UnityEngine;

namespace ArcherCraftor.Vision
{
    /// <summary>
    /// 가림 오브젝트(건물·나무·기둥 등)의 Occlusion Fade 값을 MaterialPropertyBlock으로 제어하는 타깃 컴포넌트
    /// </summary>
    public class OcclusionFadeTarget : MonoBehaviour
    {
        private static readonly int OcclusionFadeId = Shader.PropertyToID("_OcclusionFade");

        [Tooltip("비어 있으면 하위 모든 Renderer를 자동 수집합니다. 지정 시 해당 Renderer(예: ShadowDisc 제외 PropSprite)만 페이드합니다.")]
        [SerializeField] private Renderer[] targetRenderers;

        private MaterialPropertyBlock propertyBlock;
        private float currentAlpha = 1f;

        public float CurrentAlpha => currentAlpha;

        private void Awake()
        {
            CacheRenderers();
            SetFade(1f);
        }

        public void SetTargetRenderers(params Renderer[] renderers)
        {
            targetRenderers = renderers;
        }

        public void SetFade(float alpha)
        {
            CacheRenderers();
            float clamped = Mathf.Clamp01(alpha);
            currentAlpha = clamped;

            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                return;
            }

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Renderer r = targetRenderers[i];
                if (r != null)
                {
                    r.GetPropertyBlock(propertyBlock);
                    propertyBlock.SetFloat(OcclusionFadeId, clamped);
                    r.SetPropertyBlock(propertyBlock);
                }
            }
        }

        private void CacheRenderers()
        {
            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                targetRenderers = GetComponentsInChildren<Renderer>(true);
            }
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }
        }
    }
}
