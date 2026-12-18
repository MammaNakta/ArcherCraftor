using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
using ArcherCraftor.Combat;
using ArcherCraftor.Core;
using ArcherCraftor.Crafting;

namespace ArcherCraftor.Player
{
    /// <summary>
    /// 2.5D 아이소메트릭(3D XZ 평면) 플레이어 이동, 대시 무적, 가슴 높이 Aim Plane 조준 및 빌보드 활 파츠 제어기
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement (3D XZ)")]
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float dashSpeed = 16.5f;
        [SerializeField] private float dashDuration = 0.2f;
        [Tooltip("기본 최대 대시 충전 횟수 (아이템/스킬 모디파이어로 확장 가능)")]
        [Range(1, 5)]
        [SerializeField] private int baseMaxDashCharges = DashChargeCore.DefaultBaseMaxCharges;
        [FormerlySerializedAs("dashCooldown")]
        [Tooltip("대시 1회 재충전 시간(초)")]
        [Range(0.2f, 5.0f)]
        [SerializeField] private float dashRechargeDuration = 0.9f;

        [Header("Isometric Aim Plane")]
        [Tooltip("가슴 높이 조준 레이캐스트 평면 및 발사 높이(m)")]
        [Range(0f, 2f)]
        [SerializeField] private float aimPlaneHeight = IsometricCameraMath.DefaultAimPlaneHeight;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float firePointRadius = 0.90f;

        [Header("Enter-the-Gungeon Style Parts")]
        [Tooltip("좌우 반전만 수행하는 몸체 스프라이트")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [Tooltip("마우스 커서를 따라 360도 독립 회전하는 활 피벗")]
        [SerializeField] private Transform bowPivot;
        [Tooltip("조준 상/하 방향에 따라 정렬 순서를 바꿀 활 스프라이트")]
        [SerializeField] private SpriteRenderer bowRenderer;
        [Tooltip("현재 선택된 특수 화살 색상으로 발광하는 등 뒤 화살통 표시기")]
        [SerializeField] private SpriteRenderer quiverGlowRenderer;
        [SerializeField] private int bodyBaseSortingOrder = 10;

        [Header("Character & Bow Visual Sprites")]
        [SerializeField] private Sprite bodyFrontSprite;
        [SerializeField] private Sprite bodyBackSprite;
        [SerializeField] private Sprite bowIdleSprite;
        [SerializeField] private Sprite bowMidDrawSprite;
        [SerializeField] private Sprite bowFullDrawSprite;
        [SerializeField] private Vector3 quiverFrontLocalPos = new Vector3(-0.30f, 0.24f, 0f);
        [SerializeField] private Vector3 quiverBackLocalPos = new Vector3(-0.14f, 0.14f, 0f);
        [SerializeField] private float bowPullbackDistance = 0.08f;
        [SerializeField] private float walkBobAmplitude = 0.045f;
        [SerializeField] private float walkBobFrequency = 11f;

        private static PhysicsMaterial runtimeZeroFrictionMaterial;

        private Rigidbody rb;
        private Health playerHealth;
        private PlayerBow playerBow;
        private Camera mainCamera;
        private TopDownCameraFollow cameraFollow;
        private Vector3 bodyBaseLocalPos;
        private Vector3 bowBaseLocalPos;

        private Vector3 moveDirection3D;
        private Vector3 aimPoint3D;
        private Vector3 aimDirection3D = Vector3.forward;
        private Vector3 dashDirection3D = Vector3.forward;

        private float speedMultiplier = 1.0f;
        private float speedBoostMultiplier = 1.0f;
        private float speedBoostTimer;
        private float dashTimer;
        private DashChargeCore dashCharges;
        private bool isDashing;

        public event Action<DashChargeSnapshot> OnDashChargesChanged;
        public event Action OnDashStarted;

        public Vector2 AimDirection => new Vector2(aimDirection3D.x, aimDirection3D.z);
        public Vector3 AimDirection3D => aimDirection3D;
        public Vector2 AimWorldPosition => new Vector2(aimPoint3D.x, aimPoint3D.z);
        public Vector3 AimWorldPosition3D => aimPoint3D;
        public float AimPlaneHeight => cameraFollow != null ? cameraFollow.AimPlaneHeight : aimPlaneHeight;
        public Vector3 AimOriginWorld => new Vector3(transform.position.x, transform.position.y + AimPlaneHeight, transform.position.z);
        public float AimAngleDegrees => Mathf.Atan2(aimDirection3D.z, aimDirection3D.x) * Mathf.Rad2Deg;
        public bool IsDashing => isDashing;
        public int CurrentDashCharges => EnsureDashChargeCore().CurrentCharges;
        public int MaxDashCharges => EnsureDashChargeCore().MaxCharges;
        public float DashNextChargeProgress => EnsureDashChargeCore().NextChargeProgress;
        public bool IsDashRecharging => EnsureDashChargeCore().IsRecharging;
        public DashChargeSnapshot CurrentDashSnapshot => EnsureDashChargeCore().CreateSnapshot(isDashing);

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            if (TryGetComponent<CapsuleCollider>(out var capsule) && capsule.sharedMaterial == null)
            {
                capsule.sharedMaterial = GetOrCreateZeroFrictionMaterial();
            }

            playerHealth = GetComponent<Health>();
            playerBow = GetComponent<PlayerBow>();
            CacheCameraReferences();
            EnsureDashChargeCore();

            if (bodyRenderer != null)
            {
                bodyBaseLocalPos = bodyRenderer.transform.localPosition;
                if (bodyFrontSprite == null) bodyFrontSprite = bodyRenderer.sprite;

                Transform billboardParent = bodyRenderer.transform.parent;
                if (billboardParent != null && !billboardParent.TryGetComponent<SortingGroup>(out _))
                {
                    var sortingGroup = billboardParent.gameObject.AddComponent<SortingGroup>();
                    sortingGroup.sortingLayerName = "Actors";
                    sortingGroup.sortingOrder = 0;
                }
            }

            if (bowRenderer != null)
            {
                bowBaseLocalPos = bowRenderer.transform.localPosition;
                if (bowIdleSprite == null) bowIdleSprite = bowRenderer.sprite;
            }
        }

        private void Start()
        {
            CacheCameraReferences();

            if (FieldCraftingManager.Instance != null)
            {
                FieldCraftingManager.Instance.OnSelectedArrowChanged += UpdateQuiverGlow;
                UpdateQuiverGlow(FieldCraftingManager.Instance.SelectedSpecialArrow);
            }

            if (playerBow != null)
            {
                playerBow.OnChargeUpdated += HandleChargeUpdated;
            }
            HandleChargeUpdated(0f);
            NotifyDashChargesChanged();
        }

        private void OnDestroy()
        {
            if (FieldCraftingManager.Instance != null)
            {
                FieldCraftingManager.Instance.OnSelectedArrowChanged -= UpdateQuiverGlow;
            }

            if (playerBow != null)
            {
                playerBow.OnChargeUpdated -= HandleChargeUpdated;
            }
        }

        private void Update()
        {
            if (speedBoostTimer > 0f)
            {
                speedBoostTimer -= Time.deltaTime;
                if (speedBoostTimer <= 0f)
                {
                    speedBoostMultiplier = 1.0f;
                }
            }

            HandleInput();
            HandleAimRotation();
        }

        private void FixedUpdate()
        {
            HandleMovement();
        }

        private void CacheCameraReferences()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            if (cameraFollow == null && mainCamera != null)
            {
                cameraFollow = mainCamera.GetComponent<TopDownCameraFollow>();
            }
        }

        private void HandleInput()
        {
            Vector2 moveInput = GameInput.GetMoveInput();
            float yaw = cameraFollow != null ? cameraFollow.YawDegrees : IsometricCameraMath.DefaultYawDegrees;
            moveDirection3D = IsometricCameraMath.ConvertScreenInputToIsometricXZ(moveInput, yaw);

            if (EnsureDashChargeCore().Tick(Time.deltaTime))
            {
                NotifyDashChargesChanged();
            }

            if (GameInput.WasDashPressedThisFrame())
            {
                TryStartDash();
            }
        }

        private void HandleAimRotation()
        {
            if (mainCamera == null) return;

            float planeHeight = transform.position.y + AimPlaneHeight;
            Ray mouseRay = mainCamera.ScreenPointToRay(GameInput.GetPointerScreenPosition());
            if (IsometricCameraMath.TryIntersectHorizontalPlane(mouseRay, planeHeight, out Vector3 worldPoint))
            {
                aimPoint3D = worldPoint;
                Vector3 dir = new Vector3(
                    worldPoint.x - transform.position.x,
                    0f,
                    worldPoint.z - transform.position.z);

                if (dir.sqrMagnitude > 0.0001f)
                {
                    aimDirection3D = dir.normalized;
                }
            }

            if (firePoint != null)
            {
                firePoint.position = new Vector3(transform.position.x, planeHeight, transform.position.z) + aimDirection3D * firePointRadius;
            }

            Transform camTransform = mainCamera.transform;
            Vector3 camRight = camTransform.right;
            Vector3 camUp = camTransform.up;

            if (bowPivot != null)
            {
                float camSpaceX = Vector3.Dot(aimDirection3D, camRight);
                float camSpaceY = Vector3.Dot(aimDirection3D, camUp);
                float localAngle = Mathf.Atan2(camSpaceY, camSpaceX) * Mathf.Rad2Deg;
                bowPivot.localRotation = Quaternion.Euler(0f, 0f, localAngle);
            }

            Vector3 camRightXZ = new Vector3(camRight.x, 0f, camRight.z);
            if (camRightXZ.sqrMagnitude > 0.0001f) camRightXZ.Normalize();
            else camRightXZ = Vector3.right;

            Vector3 camForwardXZ = new Vector3(camTransform.forward.x, 0f, camTransform.forward.z);
            if (camForwardXZ.sqrMagnitude > 0.0001f) camForwardXZ.Normalize();
            else camForwardXZ = Vector3.forward;

            float projRight = Vector3.Dot(aimDirection3D, camRightXZ);
            float projForward = Vector3.Dot(aimDirection3D, camForwardXZ);

            bool aimingUp = projForward > 0.25f;
            bool facingLeft = projRight < -0.05f;

            if (bodyRenderer != null)
            {
                Sprite targetBodySprite = aimingUp && bodyBackSprite != null ? bodyBackSprite : bodyFrontSprite;
                if (targetBodySprite != null && bodyRenderer.sprite != targetBodySprite)
                {
                    bodyRenderer.sprite = targetBodySprite;
                }

                bodyRenderer.flipX = facingLeft;
                bodyRenderer.sortingOrder = bodyBaseSortingOrder;

                if (moveDirection3D.sqrMagnitude > 0.01f && !isDashing)
                {
                    float bob = Mathf.Abs(Mathf.Sin(Time.time * walkBobFrequency)) * walkBobAmplitude;
                    bodyRenderer.transform.localPosition = new Vector3(bodyBaseLocalPos.x, bodyBaseLocalPos.y + bob, bodyBaseLocalPos.z);
                }
                else
                {
                    bodyRenderer.transform.localPosition = bodyBaseLocalPos;
                }
            }

            if (quiverGlowRenderer != null)
            {
                Vector3 baseQuiverPos = aimingUp ? quiverBackLocalPos : quiverFrontLocalPos;
                float mirroredX = facingLeft ? -baseQuiverPos.x : baseQuiverPos.x;
                quiverGlowRenderer.transform.localPosition = new Vector3(mirroredX, baseQuiverPos.y, baseQuiverPos.z);
                quiverGlowRenderer.sortingOrder = aimingUp ? bodyBaseSortingOrder + 1 : bodyBaseSortingOrder - 1;
            }

            if (bowRenderer != null)
            {
                // 카메라 기준 위쪽(뒤쪽) 조준 시 몸체 뒤로, 아래쪽(앞쪽) 조준 시 몸체 앞으로 정렬
                bowRenderer.sortingOrder = aimingUp ? bodyBaseSortingOrder - 1 : bodyBaseSortingOrder + 1;
                bowRenderer.flipY = projRight < 0f;
            }
        }

        private void HandleChargeUpdated(float chargeRatio)
        {
            if (bowRenderer == null) return;

            float clamped = Mathf.Clamp01(chargeRatio);
            Sprite targetBowSprite = bowIdleSprite;
            if (clamped >= 0.7f && bowFullDrawSprite != null)
            {
                targetBowSprite = bowFullDrawSprite;
            }
            else if (clamped >= 0.15f && bowMidDrawSprite != null)
            {
                targetBowSprite = bowMidDrawSprite;
            }

            if (targetBowSprite != null && bowRenderer.sprite != targetBowSprite)
            {
                bowRenderer.sprite = targetBowSprite;
            }

            bowRenderer.transform.localPosition = new Vector3(
                bowBaseLocalPos.x - bowPullbackDistance * clamped,
                bowBaseLocalPos.y,
                bowBaseLocalPos.z);
        }

        private void HandleMovement()
        {
            Vector3 horizontalVelocity;
            if (isDashing)
            {
                horizontalVelocity = dashDirection3D * dashSpeed;
                dashTimer -= Time.fixedDeltaTime;
                if (dashTimer <= 0f)
                {
                    EndDash();
                }
            }
            else
            {
                horizontalVelocity = moveDirection3D * (moveSpeed * speedMultiplier * speedBoostMultiplier);
            }

            float verticalVel = 0f;
            if (TerrainElevationRegistry.HasSurfaces)
            {
                Vector3 nextXZ = transform.position + horizontalVelocity * Time.fixedDeltaTime;
                float targetGroundY = TerrainElevationRegistry.SampleGroundHeight(nextXZ);
                verticalVel = TerrainElevationMath.ComputeVerticalTrackingVelocity(transform.position.y, targetGroundY, Time.fixedDeltaTime);
            }

            rb.linearVelocity = new Vector3(horizontalVelocity.x, verticalVel, horizontalVelocity.z);
        }

        public bool TryStartDash()
        {
            if (isDashing || !EnsureDashChargeCore().TryConsumeCharge())
            {
                return false;
            }

            isDashing = true;
            dashTimer = dashDuration;
            dashDirection3D = moveDirection3D.sqrMagnitude > 0.01f ? moveDirection3D : aimDirection3D;

            if (playerHealth != null)
            {
                playerHealth.SetInvulnerable(true);
            }

            OnDashStarted?.Invoke();
            NotifyDashChargesChanged();
            return true;
        }

        private void EndDash()
        {
            isDashing = false;
            if (playerHealth != null)
            {
                playerHealth.SetInvulnerable(false);
            }

            NotifyDashChargesChanged();
        }

        /// <summary>
        /// 아이템·스킬·버프 출처로 대시 최대 충전 횟수 보너스 또는 재충전 시간 배율을 등록/갱신합니다.
        /// </summary>
        public bool SetDashChargeModifier(
            string sourceId,
            DashChargeModifierCategory category,
            int bonusMaxCharges,
            float rechargeTimeMultiplier = 1f,
            bool grantAddedChargesImmediately = false)
        {
            bool applied = EnsureDashChargeCore().SetModifier(
                sourceId,
                category,
                bonusMaxCharges,
                rechargeTimeMultiplier,
                grantAddedChargesImmediately);

            if (applied)
            {
                NotifyDashChargesChanged();
            }

            return applied;
        }

        public bool RemoveDashChargeModifier(string sourceId)
        {
            bool removed = EnsureDashChargeCore().RemoveModifier(sourceId);
            if (removed)
            {
                NotifyDashChargesChanged();
            }
            return removed;
        }

        public int ClearDashChargeModifiers(DashChargeModifierCategory category)
        {
            int removedCount = EnsureDashChargeCore().ClearModifiersByCategory(category);
            if (removedCount > 0)
            {
                NotifyDashChargesChanged();
            }
            return removedCount;
        }

        public void RefillDashCharges(int amount)
        {
            EnsureDashChargeCore().RefillCharges(amount);
            NotifyDashChargesChanged();
        }

        public void RefillAllDashCharges()
        {
            EnsureDashChargeCore().RefillAll();
            NotifyDashChargesChanged();
        }

        private static PhysicsMaterial GetOrCreateZeroFrictionMaterial()
        {
            if (runtimeZeroFrictionMaterial == null)
            {
                runtimeZeroFrictionMaterial = new PhysicsMaterial("Runtime_ZeroFriction")
                {
                    dynamicFriction = 0f,
                    staticFriction = 0f,
                    bounciness = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum,
                    bounceCombine = PhysicsMaterialCombine.Minimum
                };
            }
            return runtimeZeroFrictionMaterial;
        }

        private DashChargeCore EnsureDashChargeCore()
        {
            if (dashCharges == null)
            {
                dashCharges = new DashChargeCore(baseMaxDashCharges, dashRechargeDuration);
            }
            return dashCharges;
        }

        private void NotifyDashChargesChanged()
        {
            OnDashChargesChanged?.Invoke(EnsureDashChargeCore().CreateSnapshot(isDashing));
        }

        private void UpdateQuiverGlow(ArrowType specialArrow)
        {
            if (quiverGlowRenderer != null)
            {
                quiverGlowRenderer.color = ArrowVisualProfile.GetArrowColor(specialArrow);
            }
        }

        /// <summary>
        /// 활 차징 등에 따른 이동 속도 배율 제어
        /// </summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            speedMultiplier = Mathf.Clamp(multiplier, 0.1f, 1.5f);
        }

        /// <summary>
        /// 신속 영약 등 소모품으로 일정 시간 이동속도 배율 증가
        /// </summary>
        public void ApplySpeedBoost(float multiplier, float duration)
        {
            speedBoostMultiplier = Mathf.Max(speedBoostMultiplier, Mathf.Clamp(multiplier, 1.0f, 2.5f));
            speedBoostTimer = Mathf.Max(speedBoostTimer, duration);
        }
    }
}
