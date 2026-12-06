using System;
using UnityEngine;
using ArcherCraftor.Combat;
using ArcherCraftor.Player;

namespace ArcherCraftor.Crafting
{
    /// <summary>
    /// 하단 1~5번 소모품 퀵슬롯에 장착·사용 가능한 소모품 종류
    /// </summary>
    public enum ConsumableType
    {
        None = 0,
        HealingPotion = 1,        // 치유 물약 (HP 회복)
        PurificationAntidote = 2, // 정화 해독제 (오염 취약 상태이상 해제)
        SwiftnessElixir = 3,      // 신속 영약 (이동속도 일시 증가)
        FocusSalve = 4            // 집중 연고 (차징 속도 일시 증가)
    }

    /// <summary>
    /// 소모품 퀵슬롯 1칸의 상태 데이터
    /// </summary>
    [Serializable]
    public struct ConsumableSlotData
    {
        public ConsumableType itemType;
        public int count;
    }

    /// <summary>
    /// 소모품 종류별 표시 이름 및 시그니처 컬러 매핑
    /// </summary>
    public static class ConsumableVisualProfile
    {
        public static string GetDisplayName(ConsumableType type)
        {
            switch (type)
            {
                case ConsumableType.HealingPotion:        return "치유 물약";
                case ConsumableType.PurificationAntidote: return "정화 해독제";
                case ConsumableType.SwiftnessElixir:      return "신속 영약";
                case ConsumableType.FocusSalve:           return "집중 연고";
                default:                                  return "빈 슬롯";
            }
        }

        public static Color GetTintColor(ConsumableType type)
        {
            switch (type)
            {
                case ConsumableType.HealingPotion:        return new Color(0.95f, 0.28f, 0.28f);
                case ConsumableType.PurificationAntidote: return new Color(0.22f, 0.85f, 0.60f);
                case ConsumableType.SwiftnessElixir:      return new Color(0.25f, 0.76f, 0.98f);
                case ConsumableType.FocusSalve:           return new Color(0.98f, 0.76f, 0.20f);
                default:                                  return new Color(0.45f, 0.50f, 0.56f);
            }
        }
    }

    /// <summary>
    /// Unity 엔진 의존성 없이 EditMode에서 즉시 검증 가능한 순수 5칸 소모품 퀵슬롯 도메인 모델
    /// </summary>
    public class ConsumableQuickBarCore
    {
        public const int SlotCount = 5;

        private readonly ConsumableSlotData[] slots = new ConsumableSlotData[SlotCount];

        public ConsumableSlotData GetSlot(int index)
        {
            if (index < 0 || index >= SlotCount)
            {
                return default;
            }
            return slots[index];
        }

        public void SetSlot(int index, ConsumableType itemType, int count)
        {
            if (index < 0 || index >= SlotCount) return;

            int clampedCount = itemType == ConsumableType.None ? 0 : Mathf.Max(0, count);
            slots[index] = new ConsumableSlotData
            {
                itemType = clampedCount > 0 || itemType == ConsumableType.None ? itemType : itemType,
                count = clampedCount
            };
        }

        public void AddItem(int index, ConsumableType itemType, int amount)
        {
            if (index < 0 || index >= SlotCount || itemType == ConsumableType.None || amount <= 0) return;

            ConsumableSlotData current = slots[index];
            if (current.itemType == itemType)
            {
                current.count += amount;
            }
            else
            {
                current.itemType = itemType;
                current.count = amount;
            }
            slots[index] = current;
        }

        public bool TryUseSlot(int index, out ConsumableType usedType)
        {
            usedType = ConsumableType.None;
            if (index < 0 || index >= SlotCount) return false;

            ConsumableSlotData current = slots[index];
            if (current.itemType == ConsumableType.None || current.count <= 0)
            {
                return false;
            }

            usedType = current.itemType;
            current.count -= 1;
            slots[index] = current;
            return true;
        }
    }

    /// <summary>
    /// 씬 내에서 단축키 1~5번 및 슬롯 클릭으로 소모품을 사용하는 매니저
    /// </summary>
    public class ConsumableQuickBarManager : MonoBehaviour
    {
        public static ConsumableQuickBarManager Instance { get; private set; }

        private static readonly KeyCode[] Hotkeys =
        {
            KeyCode.Alpha1,
            KeyCode.Alpha2,
            KeyCode.Alpha3,
            KeyCode.Alpha4,
            KeyCode.Alpha5
        };

        [Header("Starting Consumables (Slots 1~4, Slot 5 Empty)")]
        [Tooltip("1번 슬롯 시작 치유 물약 수량")]
        [Range(0, 20)]
        [SerializeField] private int healingPotionCount = 3;
        [Tooltip("2번 슬롯 시작 정화 해독제 수량")]
        [Range(0, 20)]
        [SerializeField] private int antidoteCount = 2;
        [Tooltip("3번 슬롯 시작 신속 영약 수량")]
        [Range(0, 20)]
        [SerializeField] private int swiftnessCount = 1;
        [Tooltip("4번 슬롯 시작 집중 연고 수량")]
        [Range(0, 20)]
        [SerializeField] private int focusSalveCount = 2;

        [Header("Consumable Effects")]
        [Tooltip("치유 물약 회복량")]
        [Range(5f, 100f)]
        [SerializeField] private float healAmount = 25f;
        [Tooltip("신속 영약 이동속도 배율")]
        [Range(1.05f, 2.0f)]
        [SerializeField] private float swiftnessMultiplier = 1.25f;
        [Tooltip("신속 영약 지속시간(초)")]
        [Range(1f, 20f)]
        [SerializeField] private float swiftnessDuration = 6f;
        [Tooltip("집중 연고 차징 속도 배율")]
        [Range(1.05f, 2.5f)]
        [SerializeField] private float focusMultiplier = 1.35f;
        [Tooltip("집중 연고 지속시간(초)")]
        [Range(1f, 20f)]
        [SerializeField] private float focusDuration = 6f;

        private ConsumableQuickBarCore core;
        private Health playerHealth;
        private PlayerController playerController;
        private PlayerBow playerBow;

        public event Action<int, ConsumableType, int> OnSlotChanged;
        public event Action<int, ConsumableType> OnSlotUsed;
        public event Action<int, string> OnSlotUseFailed;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            InitializeCore();
        }

        private void Start()
        {
            CachePlayerReferences();
            BroadcastAllSlots();
        }

        private void InitializeCore()
        {
            core = new ConsumableQuickBarCore();
            core.SetSlot(0, ConsumableType.HealingPotion, healingPotionCount);
            core.SetSlot(1, ConsumableType.PurificationAntidote, antidoteCount);
            core.SetSlot(2, ConsumableType.SwiftnessElixir, swiftnessCount);
            core.SetSlot(3, ConsumableType.FocusSalve, focusSalveCount);
            core.SetSlot(4, ConsumableType.None, 0);
        }

        private void CachePlayerReferences()
        {
            if (playerHealth != null) return;

            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null) return;

            playerHealth = playerObj.GetComponent<Health>();
            playerController = playerObj.GetComponent<PlayerController>();
            playerBow = playerObj.GetComponent<PlayerBow>();
        }

        private void BroadcastAllSlots()
        {
            for (int i = 0; i < ConsumableQuickBarCore.SlotCount; i++)
            {
                ConsumableSlotData slot = core.GetSlot(i);
                OnSlotChanged?.Invoke(i, slot.itemType, slot.count);
            }
        }

        public ConsumableSlotData GetSlot(int slotIndex)
        {
            return core != null ? core.GetSlot(slotIndex) : default;
        }

        public void AddItem(int slotIndex, ConsumableType itemType, int amount = 1)
        {
            if (core == null) return;
            core.AddItem(slotIndex, itemType, amount);
            ConsumableSlotData updated = core.GetSlot(slotIndex);
            OnSlotChanged?.Invoke(slotIndex, updated.itemType, updated.count);
        }

        public bool TryUseSlot(int slotIndex)
        {
            if (core == null || slotIndex < 0 || slotIndex >= ConsumableQuickBarCore.SlotCount)
            {
                return false;
            }

            ConsumableSlotData before = core.GetSlot(slotIndex);
            if (before.itemType == ConsumableType.None)
            {
                OnSlotUseFailed?.Invoke(slotIndex, "빈 슬롯입니다");
                return false;
            }

            if (before.count <= 0)
            {
                OnSlotUseFailed?.Invoke(slotIndex, $"{ConsumableVisualProfile.GetDisplayName(before.itemType)} 소진됨");
                return false;
            }

            CachePlayerReferences();

            if (!core.TryUseSlot(slotIndex, out ConsumableType usedType))
            {
                return false;
            }

            ApplyConsumableEffect(usedType);

            ConsumableSlotData after = core.GetSlot(slotIndex);
            OnSlotChanged?.Invoke(slotIndex, after.itemType, after.count);
            OnSlotUsed?.Invoke(slotIndex, usedType);
            return true;
        }

        private void ApplyConsumableEffect(ConsumableType itemType)
        {
            switch (itemType)
            {
                case ConsumableType.HealingPotion:
                    if (playerHealth != null)
                    {
                        playerHealth.Heal(healAmount);
                    }
                    break;
                case ConsumableType.PurificationAntidote:
                    if (playerHealth != null)
                    {
                        playerHealth.ClearVulnerability();
                    }
                    break;
                case ConsumableType.SwiftnessElixir:
                    if (playerController != null)
                    {
                        playerController.ApplySpeedBoost(swiftnessMultiplier, swiftnessDuration);
                    }
                    break;
                case ConsumableType.FocusSalve:
                    if (playerBow != null)
                    {
                        playerBow.ApplyChargeSpeedBoost(focusMultiplier, focusDuration);
                    }
                    break;
            }
        }

        private void Update()
        {
            for (int i = 0; i < Hotkeys.Length; i++)
            {
                if (Input.GetKeyDown(Hotkeys[i]))
                {
                    TryUseSlot(i);
                }
            }
        }
    }
}
