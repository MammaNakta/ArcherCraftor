using System;
using UnityEngine;
using ArcherCraftor.Combat;
using ArcherCraftor.Core;
using ArcherCraftor.Crafting;

namespace ArcherCraftor.Player
{
    /// <summary>
    /// 듀얼 퀴버(좌클릭 기본 무한 화살 / 우클릭 특수 즉석 제작 화살 / 휠 탄종 전환) 활 발사 컨트롤러
    /// </summary>
    public class PlayerBow : MonoBehaviour
    {
        [Header("Prefabs & Spawn")]
        [SerializeField] private GameObject arrowPrefab;
        [SerializeField] private Transform firePoint;

        [Header("Charging Settings (차징 & 속사)")]
        [Tooltip("완충까지 걸리는 시간(초)")]
        [Range(0.2f, 3.0f)]
        [SerializeField] private float maxChargeTime = 1.0f;
        [Tooltip("이 시간 이하로 클릭 후 떼면 즉발 퀵샷 판정")]
        [SerializeField] private float quickShotThreshold = 0.2f;
        [Tooltip("차징 중 이동속도 배율")]
        [SerializeField] private float chargingMoveSpeedMultiplier = 0.55f;

        [Header("Fire Rate & Range")]
        [SerializeField] private float fireCooldown = 0.25f;
        [SerializeField] private float minAimRange = 7f;
        [SerializeField] private float maxAimRange = 22f;

        [Header("Arrow Specs")]
        [SerializeField] private float baseSpeed = 26f;
        [SerializeField] private float baseDamage = 35f;

        private PlayerController playerController;
        private float currentCharge;
        private float chargeTimer;
        private float cooldownTimer;
        private float chargeSpeedBoostMultiplier = 1.0f;
        private float chargeSpeedBoostTimer;
        private bool isCharging;
        private bool chargingSpecial;

        public event Action<float> OnChargeUpdated; // 0.0 ~ 1.0
        public event Action OnFired;
        public event Action<bool> OnArrowFired; // true = special arrow (R), false = standard (L)

        public float CurrentChargeRatio => currentCharge;
        public bool IsCharging => isCharging;
        public bool IsChargingSpecial => chargingSpecial;
        public float MinAimRange => minAimRange;
        public float MaxAimRange => maxAimRange;

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
            if (firePoint == null) firePoint = transform;
        }

        private void Update()
        {
            cooldownTimer -= Time.deltaTime;
            if (chargeSpeedBoostTimer > 0f)
            {
                chargeSpeedBoostTimer -= Time.deltaTime;
                if (chargeSpeedBoostTimer <= 0f)
                {
                    chargeSpeedBoostMultiplier = 1.0f;
                }
            }

            HandleCraftingAndScrollInput();
            HandleBowInput();
        }

        private void HandleCraftingAndScrollInput()
        {
            var crafting = FieldCraftingManager.Instance;
            if (crafting == null) return;

            float scroll = GameInput.GetScrollY();
            if (Mathf.Abs(scroll) > 0.01f)
            {
                // 휠 위로(scroll > 0) = UI 세로 레일 위쪽(index - 1), 아래로(scroll < 0) = 아래쪽(index + 1)
                crafting.CycleSpecialArrow(scroll > 0f ? -1 : 1);
            }

            if (GameInput.WasCraftMaxPressedThisFrame())
            {
                crafting.CraftMaxSelected();
            }

            if (GameInput.WasCraftSinglePressedThisFrame())
            {
                crafting.TryCraftSelectedSingle();
            }
        }

        private void HandleBowInput()
        {
            // 차징 시작 (좌클릭 = 기본 화살, 우클릭 = 특수 화살)
            if (!isCharging && cooldownTimer <= 0f)
            {
                if (GameInput.WasPrimaryFirePressedThisFrame())
                {
                    BeginCharge(isSpecial: false);
                }
                else if (GameInput.WasSpecialFirePressedThisFrame())
                {
                    if (CanStartSpecialCharge())
                    {
                        BeginCharge(isSpecial: true);
                    }
                }
            }

            if (!isCharging) return;

            bool isHeld = chargingSpecial ? GameInput.IsSpecialFirePressed() : GameInput.IsPrimaryFirePressed();
            bool wasReleased = chargingSpecial ? GameInput.WasSpecialFireReleasedThisFrame() : GameInput.WasPrimaryFireReleasedThisFrame();

            if (isHeld)
            {
                chargeTimer += Time.deltaTime * chargeSpeedBoostMultiplier;
                currentCharge = chargeTimer <= quickShotThreshold * 0.5f
                    ? 0f
                    : Mathf.Clamp01((chargeTimer - quickShotThreshold * 0.5f) / Mathf.Max(0.1f, maxChargeTime - quickShotThreshold * 0.5f));
                OnChargeUpdated?.Invoke(currentCharge);
            }

            if (wasReleased)
            {
                FireBow();
            }
        }

        private bool CanStartSpecialCharge()
        {
            var crafting = FieldCraftingManager.Instance;
            if (crafting == null) return false;

            ArrowType selected = crafting.SelectedSpecialArrow;
            if (crafting.GetArrowCount(selected) > 0) return true;

            if (FieldCraftingCore.RecipeTable.TryGetValue(selected, out ResourceType req))
            {
                return crafting.GetResourceCount(req) > 0;
            }
            return false;
        }

        private void BeginCharge(bool isSpecial)
        {
            isCharging = true;
            chargingSpecial = isSpecial;
            chargeTimer = 0f;
            currentCharge = 0f;
            playerController.SetSpeedMultiplier(chargingMoveSpeedMultiplier);
            OnChargeUpdated?.Invoke(0f);
        }

        private void FireBow()
        {
            bool wasSpecial = chargingSpecial;
            float releasedCharge = chargeTimer <= quickShotThreshold ? 0f : currentCharge;

            isCharging = false;
            chargingSpecial = false;
            playerController.SetSpeedMultiplier(1.0f);
            cooldownTimer = fireCooldown;

            ArrowType arrowTypeToFire = ArrowType.Standard;
            if (wasSpecial)
            {
                var crafting = FieldCraftingManager.Instance;
                if (crafting == null || !crafting.TryConsumeSelectedForFire(out arrowTypeToFire, out _))
                {
                    currentCharge = 0f;
                    OnChargeUpdated?.Invoke(0f);
                    return;
                }
            }

            Vector3 aimDirection3D = playerController.AimDirection3D;
            if (aimDirection3D.sqrMagnitude < 0.001f)
            {
                aimDirection3D = Vector3.forward;
            }

            Vector3 shootDirection3D = AimChargeMath.ApplyRandomSpreadXZ(aimDirection3D, releasedCharge);
            float aimHeight = playerController.AimOriginWorld.y;

            Vector3 spawnPosition = firePoint != null
                ? firePoint.position
                : playerController.AimOriginWorld + shootDirection3D * 0.6f;
            spawnPosition.y = aimHeight;

            if (arrowPrefab != null)
            {
                Quaternion rot = Quaternion.LookRotation(shootDirection3D, Vector3.up);
                GameObject arrowObj = Instantiate(arrowPrefab, spawnPosition, rot);
                if (arrowObj.TryGetComponent<ArrowProjectile>(out var arrow))
                {
                    arrow.Initialize(
                        shootDirection3D,
                        releasedCharge,
                        baseSpeed,
                        baseDamage,
                        basePierce: 1,
                        type: arrowTypeToFire,
                        minRange: minAimRange,
                        maxAimRange: maxAimRange);
                }
            }

            OnFired?.Invoke();
            OnArrowFired?.Invoke(wasSpecial);
            currentCharge = 0f;
            OnChargeUpdated?.Invoke(0f);
        }

        /// <summary>
        /// 집중 연고 등 소모품으로 일정 시간 차징 속도 배율 증가
        /// </summary>
        public void ApplyChargeSpeedBoost(float multiplier, float duration)
        {
            chargeSpeedBoostMultiplier = Mathf.Max(chargeSpeedBoostMultiplier, Mathf.Clamp(multiplier, 1.0f, 3.0f));
            chargeSpeedBoostTimer = Mathf.Max(chargeSpeedBoostTimer, duration);
        }

        public void CancelCharge()
        {
            if (isCharging)
            {
                isCharging = false;
                chargingSpecial = false;
                currentCharge = 0f;
                playerController.SetSpeedMultiplier(1.0f);
                OnChargeUpdated?.Invoke(0f);
            }
        }
    }
}
