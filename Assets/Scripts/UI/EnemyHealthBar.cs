using UnityEngine;
using ArcherCraftor.Combat;
using ArcherCraftor.Core;

namespace ArcherCraftor.UI
{
    /// <summary>
    /// 몬스터 머리 위에 고정 아이소메트릭 카메라 정면으로 표시되는 Zero-GC 월드 체력바
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHealthBar : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("연동할 Health 컴포넌트 (비워 두면 같은 오브젝트에서 자동 탐색)")]
        [SerializeField] private Health targetHealth;

        [Header("Layout & Size")]
        [Tooltip("몬스터 기준 체력바 세로 오프셋(m)")]
        [Range(0.5f, 4.0f)]
        [SerializeField] private float verticalOffset = 1.75f;
        [Tooltip("체력바 전체 너비(m)")]
        [Range(0.4f, 3.0f)]
        [SerializeField] private float barWidth = 1.25f;
        [Tooltip("체력바 높이(m)")]
        [Range(0.05f, 0.4f)]
        [SerializeField] private float barHeight = 0.16f;
        [Tooltip("외곽선 두께(m)")]
        [Range(0.01f, 0.12f)]
        [SerializeField] private float borderThickness = 0.04f;
        [Tooltip("체력이 가득 찼을 때 숨길지 여부")]
        [SerializeField] private bool hideWhenFull;

        [Header("Colors & Trail")]
        [SerializeField] private Color borderColor = new Color(0.08f, 0.09f, 0.11f, 0.92f);
        [SerializeField] private Color backgroundColor = new Color(0.18f, 0.19f, 0.22f, 0.88f);
        [SerializeField] private Color fillColor = new Color(0.90f, 0.22f, 0.22f, 1f);
        [SerializeField] private Color trailColor = new Color(1.0f, 0.78f, 0.28f, 0.95f);
        [Tooltip("피격 시 잔상 바가 줄어들기 전 대기 시간(초)")]
        [Range(0f, 1.0f)]
        [SerializeField] private float trailDelay = 0.22f;
        [Tooltip("피격 잔상 바 추적 속도")]
        [Range(0.5f, 10f)]
        [SerializeField] private float trailSpeed = 2.4f;

        [Header("Sorting")]
        [SerializeField] private string sortingLayerName = "Effects";
        [SerializeField] private int baseSortingOrder = 20;

        private static Texture2D sharedWhiteTexture;
        private static Sprite sharedWhiteSprite;

        private GameObject barRoot;
        private Transform fillTransform;
        private Transform trailTransform;
        private float currentRatio = 1f;
        private float trailRatio = 1f;
        private float trailDelayTimer;
        private bool isSubscribed;

        public float DisplayedFillRatio => currentRatio;
        public float DisplayedTrailRatio => trailRatio;
        public bool IsBarVisible => barRoot != null && barRoot.activeSelf;

        private void Awake()
        {
            if (targetHealth == null)
            {
                targetHealth = GetComponent<Health>();
            }

            BuildVisualHierarchy();
        }

        private void OnEnable()
        {
            if (targetHealth == null)
            {
                targetHealth = GetComponent<Health>();
            }

            if (targetHealth != null && !isSubscribed)
            {
                targetHealth.OnHealthChanged += HandleHealthChanged;
                targetHealth.OnDied += HandleDied;
                isSubscribed = true;
            }
        }

        private void Start()
        {
            if (targetHealth != null)
            {
                SyncInitialState();
            }
        }

        private void OnDisable()
        {
            if (targetHealth != null && isSubscribed)
            {
                targetHealth.OnHealthChanged -= HandleHealthChanged;
                targetHealth.OnDied -= HandleDied;
                isSubscribed = false;
            }
        }

        private void Update()
        {
            if (trailRatio <= currentRatio || trailTransform == null)
            {
                return;
            }

            EnemyHealthBarMath.StepDamageTrail(
                currentRatio,
                ref trailRatio,
                ref trailDelayTimer,
                trailSpeed,
                Time.deltaTime);
            ApplyBarTransform(trailTransform, trailRatio, 0.001f);
        }

        private void BuildVisualHierarchy()
        {
            if (barRoot != null)
            {
                return;
            }

            Sprite whiteSprite = GetSharedWhiteSprite();
            Transform visualBillboard = transform.Find("VisualBillboard");

            barRoot = new GameObject("HealthBarRoot");
            if (visualBillboard != null)
            {
                barRoot.transform.SetParent(visualBillboard, false);
            }
            else
            {
                barRoot.transform.SetParent(transform, false);
                barRoot.AddComponent<IsometricBillboard>();
            }
            barRoot.transform.localPosition = new Vector3(0f, verticalOffset, 0f);

            Transform border = CreateBarLayer("Border", whiteSprite, borderColor, baseSortingOrder);
            border.localPosition = new Vector3(0f, 0f, 0.003f);
            border.localScale = new Vector3(barWidth + borderThickness * 2f, barHeight + borderThickness * 2f, 1f);

            Transform bg = CreateBarLayer("Background", whiteSprite, backgroundColor, baseSortingOrder + 1);
            bg.localPosition = new Vector3(0f, 0f, 0.002f);
            bg.localScale = new Vector3(barWidth, barHeight, 1f);

            trailTransform = CreateBarLayer("Trail", whiteSprite, trailColor, baseSortingOrder + 2);
            fillTransform = CreateBarLayer("Fill", whiteSprite, fillColor, baseSortingOrder + 3);

            ApplyBarTransform(trailTransform, trailRatio, 0.001f);
            ApplyBarTransform(fillTransform, currentRatio, 0f);
        }

        private Transform CreateBarLayer(string layerName, Sprite sprite, Color color, int sortingOrder)
        {
            GameObject layerObj = new GameObject(layerName);
            layerObj.transform.SetParent(barRoot.transform, false);

            SpriteRenderer sr = layerObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;

            return layerObj.transform;
        }

        private void SyncInitialState()
        {
            float initialRatio = EnemyHealthBarMath.CalculateHealthRatio(
                targetHealth.CurrentHealth,
                targetHealth.MaxHealth);
            currentRatio = initialRatio;
            trailRatio = initialRatio;
            trailDelayTimer = 0f;

            ApplyBarTransform(fillTransform, currentRatio, 0f);
            ApplyBarTransform(trailTransform, trailRatio, 0.001f);
            UpdateVisibility();
        }

        private void HandleHealthChanged(float current, float max)
        {
            float newRatio = EnemyHealthBarMath.CalculateHealthRatio(current, max);
            if (newRatio < currentRatio)
            {
                trailDelayTimer = trailDelay;
            }
            else if (newRatio > trailRatio)
            {
                trailRatio = newRatio;
                trailDelayTimer = 0f;
            }

            currentRatio = newRatio;
            ApplyBarTransform(fillTransform, currentRatio, 0f);
            ApplyBarTransform(trailTransform, trailRatio, 0.001f);
            UpdateVisibility();
        }

        private void HandleDied()
        {
            currentRatio = 0f;
            ApplyBarTransform(fillTransform, 0f, 0f);
            if (barRoot != null)
            {
                barRoot.SetActive(false);
            }
        }

        private void UpdateVisibility()
        {
            if (barRoot == null) return;

            bool shouldShow = currentRatio > 0f && (!hideWhenFull || currentRatio < 0.999f);
            if (barRoot.activeSelf != shouldShow)
            {
                barRoot.SetActive(shouldShow);
            }
        }

        private void ApplyBarTransform(Transform barTransform, float ratio, float localZ)
        {
            if (barTransform == null) return;

            EnemyHealthBarMath.CalculateLeftAlignedBarTransform(
                ratio,
                barWidth,
                barHeight,
                localZ,
                out Vector3 localPos,
                out Vector3 localScale);
            barTransform.localPosition = localPos;
            barTransform.localScale = localScale;
        }

        private static Sprite GetSharedWhiteSprite()
        {
            if (sharedWhiteSprite == null)
            {
                sharedWhiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    name = "EnemyHealthBar_White1x1",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                sharedWhiteTexture.SetPixel(0, 0, Color.white);
                sharedWhiteTexture.Apply();

                sharedWhiteSprite = Sprite.Create(
                    sharedWhiteTexture,
                    new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f),
                    1f);
                sharedWhiteSprite.hideFlags = HideFlags.HideAndDontSave;
            }

            return sharedWhiteSprite;
        }
    }
}
