using UnityEngine;
using UnityEngine.UI;
using ArcherCraftor.Combat;
using ArcherCraftor.Core;
using ArcherCraftor.Crafting;
using ArcherCraftor.Player;

namespace ArcherCraftor.UI
{
    /// <summary>
    /// 좌상단 체력바(보조바 없음), 하단 중앙 1~5번 소모품 퀵슬롯, 우하단 컴팩트 Dual Quiver를 제어하는 인게임 HUD
    /// </summary>
    public class InGameHUD : MonoBehaviour
    {
        private static readonly string[] KoreanFontCandidates =
        {
            "Malgun Gothic",
            "맑은 고딕",
            "Apple SD Gothic Neo",
            "Noto Sans KR",
            "Noto Sans CJK KR",
            "Segoe UI",
            "Arial"
        };

        [Header("Health Bar (Top-Left)")]
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image healthTrailImage;
        [SerializeField] private Text healthText;
        [SerializeField] private Health playerHealth;
        [Tooltip("피격 시 적색 잔상 바가 줄어들기 전 대기 시간(초)")]
        [Range(0f, 1.0f)]
        [SerializeField] private float healthTrailDelay = 0.25f;
        [Tooltip("피격 잔상 바 추적 속도")]
        [Range(1f, 12f)]
        [SerializeField] private float healthTrailLerpSpeed = 4.5f;

        [Header("Consumable Quick-Slots 1~5 (Bottom-Center)")]
        [SerializeField] private Button[] consumableSlotButtons = new Button[ConsumableQuickBarCore.SlotCount];
        [SerializeField] private Image[] consumableSlotIcons = new Image[ConsumableQuickBarCore.SlotCount];
        [SerializeField] private Text[] consumableSlotCounts = new Text[ConsumableQuickBarCore.SlotCount];
        [SerializeField] private Image[] consumableSlotBorders = new Image[ConsumableQuickBarCore.SlotCount];
        [SerializeField] private RectTransform[] consumableSlotRects = new RectTransform[ConsumableQuickBarCore.SlotCount];
        [Tooltip("순서: HealingPotion, PurificationAntidote, SwiftnessElixir, FocusSalve")]
        [SerializeField] private Sprite[] consumableItemSprites = new Sprite[4];
        [SerializeField] private Text toastText;
        [SerializeField] private CanvasGroup toastCanvasGroup;

        [Header("Compact Dual Quiver (Bottom-Right)")]
        [SerializeField] private PlayerBow playerBow;
        [SerializeField] private RectTransform standardCardRect;
        [SerializeField] private RectTransform specialCardRect;
        [SerializeField] private Image specialArrowTipImage;
        [SerializeField] private Image specialArrowAuraImage;
        [SerializeField] private Image specialArrowBorderImage;
        [SerializeField] private Text specialArrowLabelText;
        [SerializeField] private GameObject quickCraftBadgeObject;
        [SerializeField] private Button[] wheelRailButtons = new Button[5];
        [SerializeField] private Image[] wheelRailHighlights = new Image[5];
        [SerializeField] private Image[] wheelRailIcons = new Image[5];

        [Header("Dash Charges (Bottom-Right)")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private RectTransform dashCardRect;
        [SerializeField] private Image dashIconImage;
        [SerializeField] private Image dashAuraImage;
        [SerializeField] private Image dashBorderImage;
        [SerializeField] private Image dashCooldownOverlay;
        [SerializeField] private Text dashCountText;
        [SerializeField] private GameObject[] dashPipContainers = new GameObject[DashChargeCore.MaxAllowedCharges];
        [SerializeField] private Image[] dashPipFills = new Image[DashChargeCore.MaxAllowedCharges];

        [Header("Legacy / Optional Summary")]
        [SerializeField] private Image selectedArrowColorBadge;
        [SerializeField] private Text selectedArrowText;
        [SerializeField] private Text resourceSummaryText;
        [SerializeField] private Text combatStatsText;

        [Header("Panels")]
        [SerializeField] private GameObject guidePanel;
        [SerializeField] private GameObject gameOverPanel;

        private readonly float[] consumablePulseTimers = new float[ConsumableQuickBarCore.SlotCount];
        private float standardPulseTimer;
        private float specialPulseTimer;
        private float dashPulseTimer;
        private int lastDashCurrent = -1;
        private int lastDashMax = -1;
        private bool dashIsRecharging;
        private float targetHealthRatio = 1f;
        private float trailHealthRatio = 1f;
        private float trailDelayTimer;
        private float toastTimer;
        private Font runtimeUiFont;

        private void Awake()
        {
            ApplyKoreanFallbackFont();
        }

        private void Start()
        {
            ResolvePlayerReferences();

            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += UpdateHealthBar;
                UpdateHealthBar(playerHealth.CurrentHealth, playerHealth.MaxHealth);
                trailHealthRatio = targetHealthRatio;
                if (healthTrailImage != null)
                {
                    healthTrailImage.fillAmount = trailHealthRatio;
                }
            }

            if (playerBow != null)
            {
                playerBow.OnArrowFired += OnPlayerArrowFired;
            }

            if (playerController != null)
            {
                playerController.OnDashChargesChanged += OnDashChargesChanged;
                playerController.OnDashStarted += OnDashStarted;
                OnDashChargesChanged(playerController.CurrentDashSnapshot);
            }

            if (FieldCraftingManager.Instance != null)
            {
                FieldCraftingManager.Instance.OnSelectedArrowChanged += OnSelectedArrowChanged;
                FieldCraftingManager.Instance.OnInventoryOrQuiverUpdated += RefreshQuiverAndResources;
                FieldCraftingManager.Instance.OnArrowCrafted += OnArrowCrafted;
                RefreshQuiverAndResources();
            }

            if (ConsumableQuickBarManager.Instance != null)
            {
                ConsumableQuickBarManager.Instance.OnSlotChanged += OnConsumableSlotChanged;
                ConsumableQuickBarManager.Instance.OnSlotUsed += OnConsumableSlotUsed;
                ConsumableQuickBarManager.Instance.OnSlotUseFailed += OnConsumableSlotUseFailed;
                RefreshAllConsumableSlots();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnEnemyKilled += OnStatsChanged;
                GameManager.Instance.OnPlayerDied += ShowGameOver;
                RefreshCombatStats();
            }

            BindButtons();

            if (toastCanvasGroup != null)
            {
                toastCanvasGroup.alpha = 0f;
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateHealthTrail(dt);
            UpdatePulseAnimations(dt);
            UpdateToastFade(dt);
            UpdateDashRechargeVisuals();
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= UpdateHealthBar;
            }

            if (playerBow != null)
            {
                playerBow.OnArrowFired -= OnPlayerArrowFired;
            }

            if (playerController != null)
            {
                playerController.OnDashChargesChanged -= OnDashChargesChanged;
                playerController.OnDashStarted -= OnDashStarted;
            }

            if (FieldCraftingManager.Instance != null)
            {
                FieldCraftingManager.Instance.OnSelectedArrowChanged -= OnSelectedArrowChanged;
                FieldCraftingManager.Instance.OnInventoryOrQuiverUpdated -= RefreshQuiverAndResources;
                FieldCraftingManager.Instance.OnArrowCrafted -= OnArrowCrafted;
            }

            if (ConsumableQuickBarManager.Instance != null)
            {
                ConsumableQuickBarManager.Instance.OnSlotChanged -= OnConsumableSlotChanged;
                ConsumableQuickBarManager.Instance.OnSlotUsed -= OnConsumableSlotUsed;
                ConsumableQuickBarManager.Instance.OnSlotUseFailed -= OnConsumableSlotUseFailed;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnEnemyKilled -= OnStatsChanged;
                GameManager.Instance.OnPlayerDied -= ShowGameOver;
            }

            UnbindButtons();
        }

        private void ApplyKoreanFallbackFont()
        {
            runtimeUiFont = Font.CreateDynamicFontFromOSFont(KoreanFontCandidates, 24);
            if (runtimeUiFont == null) return;

            Text[] allTexts = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i] != null)
                {
                    allTexts[i].font = runtimeUiFont;
                }
            }
        }

        private void ResolvePlayerReferences()
        {
            if (playerHealth != null && playerBow != null && playerController != null) return;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;

            if (playerHealth == null) playerHealth = player.GetComponent<Health>();
            if (playerBow == null) playerBow = player.GetComponent<PlayerBow>();
            if (playerController == null) playerController = player.GetComponent<PlayerController>();
        }

        private void BindButtons()
        {
            for (int i = 0; i < consumableSlotButtons.Length; i++)
            {
                Button btn = consumableSlotButtons[i];
                if (btn == null) continue;
                int slotIndex = i;
                btn.onClick.AddListener(() => OnConsumableSlotClicked(slotIndex));
            }

            for (int i = 0; i < wheelRailButtons.Length; i++)
            {
                Button btn = wheelRailButtons[i];
                if (btn == null) continue;
                int arrowIdx = i;
                btn.onClick.AddListener(() => OnWheelRailClicked(arrowIdx));
            }
        }

        private void UnbindButtons()
        {
            for (int i = 0; i < consumableSlotButtons.Length; i++)
            {
                if (consumableSlotButtons[i] != null)
                {
                    consumableSlotButtons[i].onClick.RemoveAllListeners();
                }
            }

            for (int i = 0; i < wheelRailButtons.Length; i++)
            {
                if (wheelRailButtons[i] != null)
                {
                    wheelRailButtons[i].onClick.RemoveAllListeners();
                }
            }
        }

        private void UpdateHealthBar(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (ratio < targetHealthRatio)
            {
                trailDelayTimer = healthTrailDelay;
            }
            else if (ratio > trailHealthRatio)
            {
                trailHealthRatio = ratio;
            }

            targetHealthRatio = ratio;

            if (healthSlider != null)
            {
                healthSlider.value = ratio;
            }

            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = ratio;
            }

            if (healthText != null)
            {
                healthText.text = $"HP {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
            }
        }

        private void UpdateHealthTrail(float dt)
        {
            if (healthTrailImage == null) return;

            if (trailDelayTimer > 0f)
            {
                trailDelayTimer -= dt;
                return;
            }

            if (trailHealthRatio > targetHealthRatio)
            {
                trailHealthRatio = Mathf.MoveTowards(trailHealthRatio, targetHealthRatio, healthTrailLerpSpeed * dt);
                healthTrailImage.fillAmount = trailHealthRatio;
            }
            else if (trailHealthRatio < targetHealthRatio)
            {
                trailHealthRatio = targetHealthRatio;
                healthTrailImage.fillAmount = trailHealthRatio;
            }
        }

        private void UpdatePulseAnimations(float dt)
        {
            for (int i = 0; i < consumablePulseTimers.Length; i++)
            {
                if (consumablePulseTimers[i] > 0f)
                {
                    consumablePulseTimers[i] = Mathf.Max(0f, consumablePulseTimers[i] - dt);
                    if (i < consumableSlotRects.Length && consumableSlotRects[i] != null)
                    {
                        float s = 1f + 0.10f * (consumablePulseTimers[i] / 0.16f);
                        consumableSlotRects[i].localScale = new Vector3(s, s, 1f);
                    }
                }
                else if (i < consumableSlotRects.Length && consumableSlotRects[i] != null && consumableSlotRects[i].localScale.x != 1f)
                {
                    consumableSlotRects[i].localScale = Vector3.one;
                }
            }

            UpdateCardPulse(standardCardRect, ref standardPulseTimer, dt);
            UpdateCardPulse(specialCardRect, ref specialPulseTimer, dt);
            UpdateCardPulse(dashCardRect, ref dashPulseTimer, dt);
        }

        private void UpdateCardPulse(RectTransform rect, ref float timer, float dt)
        {
            if (rect == null) return;

            if (timer > 0f)
            {
                timer = Mathf.Max(0f, timer - dt);
                float s = 1f - 0.08f * (timer / 0.12f);
                rect.localScale = new Vector3(s, s, 1f);
            }
            else if (rect.localScale.x != 1f)
            {
                rect.localScale = Vector3.one;
            }
        }

        private void UpdateToastFade(float dt)
        {
            if (toastCanvasGroup == null || toastTimer <= 0f) return;

            toastTimer = Mathf.Max(0f, toastTimer - dt);
            toastCanvasGroup.alpha = toastTimer < 0.3f ? toastTimer / 0.3f : 1f;
        }

        private void ShowToast(string message, Color color)
        {
            if (toastText == null || toastCanvasGroup == null) return;

            toastText.text = message;
            toastText.color = color;
            toastCanvasGroup.alpha = 1f;
            toastTimer = 1.25f;
        }

        private void OnConsumableSlotClicked(int slotIndex)
        {
            if (ConsumableQuickBarManager.Instance != null)
            {
                ConsumableQuickBarManager.Instance.TryUseSlot(slotIndex);
            }
        }

        private void RefreshAllConsumableSlots()
        {
            var manager = ConsumableQuickBarManager.Instance;
            if (manager == null) return;

            for (int i = 0; i < ConsumableQuickBarCore.SlotCount; i++)
            {
                ConsumableSlotData slot = manager.GetSlot(i);
                OnConsumableSlotChanged(i, slot.itemType, slot.count);
            }
        }

        private void OnConsumableSlotChanged(int slotIndex, ConsumableType itemType, int count)
        {
            if (slotIndex < 0 || slotIndex >= ConsumableQuickBarCore.SlotCount) return;

            bool hasItem = itemType != ConsumableType.None;
            bool isDepleted = hasItem && count <= 0;

            if (slotIndex < consumableSlotIcons.Length && consumableSlotIcons[slotIndex] != null)
            {
                Image iconImg = consumableSlotIcons[slotIndex];
                Sprite itemSprite = GetConsumableSprite(itemType);
                iconImg.enabled = hasItem && itemSprite != null;
                iconImg.sprite = itemSprite;
                iconImg.color = isDepleted ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            }

            if (slotIndex < consumableSlotCounts.Length && consumableSlotCounts[slotIndex] != null)
            {
                Text countTxt = consumableSlotCounts[slotIndex];
                countTxt.text = hasItem ? count.ToString() : string.Empty;
                countTxt.color = isDepleted ? new Color(1f, 0.45f, 0.45f, 0.9f) : Color.white;
            }

            if (slotIndex < consumableSlotBorders.Length && consumableSlotBorders[slotIndex] != null)
            {
                Color tint = ConsumableVisualProfile.GetTintColor(itemType);
                tint.a = hasItem && !isDepleted ? 0.55f : 0.15f;
                consumableSlotBorders[slotIndex].color = tint;
            }
        }

        private void OnConsumableSlotUsed(int slotIndex, ConsumableType usedType)
        {
            if (slotIndex >= 0 && slotIndex < consumablePulseTimers.Length)
            {
                consumablePulseTimers[slotIndex] = 0.16f;
            }

            string effectLabel;
            switch (usedType)
            {
                case ConsumableType.HealingPotion:        effectLabel = "HP 회복"; break;
                case ConsumableType.PurificationAntidote: effectLabel = "오염 정화"; break;
                case ConsumableType.SwiftnessElixir:      effectLabel = "이동속도 증가"; break;
                case ConsumableType.FocusSalve:           effectLabel = "차징속도 증가"; break;
                default:                                  effectLabel = "사용"; break;
            }

            ShowToast($"[{slotIndex + 1}] {ConsumableVisualProfile.GetDisplayName(usedType)} — {effectLabel}", ConsumableVisualProfile.GetTintColor(usedType));
        }

        private void OnConsumableSlotUseFailed(int slotIndex, string reason)
        {
            ShowToast($"[{slotIndex + 1}] {reason}", new Color(0.95f, 0.55f, 0.45f));
        }

        private Sprite GetConsumableSprite(ConsumableType itemType)
        {
            int idx = (int)itemType - 1;
            if (idx < 0 || consumableItemSprites == null || idx >= consumableItemSprites.Length)
            {
                return null;
            }
            return consumableItemSprites[idx];
        }

        private void OnWheelRailClicked(int arrowIndex)
        {
            if (FieldCraftingManager.Instance == null) return;
            if (arrowIndex < 0 || arrowIndex >= FieldCraftingCore.SpecialArrowOrder.Length) return;

            FieldCraftingManager.Instance.SelectSpecialArrow(FieldCraftingCore.SpecialArrowOrder[arrowIndex]);
        }

        private void OnPlayerArrowFired(bool wasSpecial)
        {
            if (wasSpecial)
            {
                specialPulseTimer = 0.12f;
            }
            else
            {
                standardPulseTimer = 0.12f;
            }
        }

        private void OnArrowCrafted(ArrowType arrowType, int craftedCount)
        {
            ShowToast($"{ArrowVisualProfile.GetShortName(arrowType)} 화살 +{craftedCount}발 즉석 제작", ArrowVisualProfile.GetArrowColor(arrowType));
        }

        private void OnSelectedArrowChanged(ArrowType _)
        {
            RefreshQuiverAndResources();
        }

        private void RefreshQuiverAndResources()
        {
            var crafting = FieldCraftingManager.Instance;
            if (crafting == null) return;

            ArrowType selected = crafting.SelectedSpecialArrow;
            int arrowCount = crafting.GetArrowCount(selected);
            Color elemColor = ArrowVisualProfile.GetArrowColor(selected);

            if (specialArrowTipImage != null)
            {
                specialArrowTipImage.color = Color.Lerp(elemColor, Color.white, 0.18f);
            }

            if (specialArrowAuraImage != null)
            {
                Color aura = elemColor;
                aura.a = 0.38f;
                specialArrowAuraImage.color = aura;
            }

            if (specialArrowBorderImage != null)
            {
                Color border = elemColor;
                border.a = 0.90f;
                specialArrowBorderImage.color = border;
            }

            if (specialArrowLabelText != null)
            {
                specialArrowLabelText.text = $"{ArrowVisualProfile.GetShortName(selected)} ({arrowCount}/{crafting.MaxArrowsPerSlot})";
            }

            if (quickCraftBadgeObject != null)
            {
                bool canAutoCraft = arrowCount == 0
                    && FieldCraftingCore.RecipeTable.TryGetValue(selected, out ResourceType reqRes)
                    && crafting.GetResourceCount(reqRes) > 0;
                quickCraftBadgeObject.SetActive(canAutoCraft);
            }

            RefreshWheelRail(selected);

            if (selectedArrowColorBadge != null)
            {
                selectedArrowColorBadge.color = elemColor;
            }

            if (selectedArrowText != null)
            {
                selectedArrowText.text = $"[우클릭] {ArrowVisualProfile.GetDisplayName(selected)} : {arrowCount} / {crafting.MaxArrowsPerSlot}발";
            }

            if (resourceSummaryText != null)
            {
                resourceSummaryText.text =
                    $"재료 | 충격석:{crafting.GetResourceCount(ResourceType.FlintStone)}  " +
                    $"화염열매:{crafting.GetResourceCount(ResourceType.FlameBerry)}  " +
                    $"서리버섯:{crafting.GetResourceCount(ResourceType.FrostMushroom)}  " +
                    $"정전기:{crafting.GetResourceCount(ResourceType.SparkCrystal)}  " +
                    $"독낭:{crafting.GetResourceCount(ResourceType.ToxicSac)}";
            }
        }

        private void RefreshWheelRail(ArrowType selected)
        {
            ArrowType[] order = FieldCraftingCore.SpecialArrowOrder;
            for (int i = 0; i < order.Length; i++)
            {
                bool isSelected = order[i] == selected;
                Color elemColor = ArrowVisualProfile.GetArrowColor(order[i]);

                if (i < wheelRailHighlights.Length && wheelRailHighlights[i] != null)
                {
                    Color bg = isSelected ? elemColor : new Color(0.08f, 0.08f, 0.08f, 0.45f);
                    if (isSelected) bg.a = 0.85f;
                    wheelRailHighlights[i].color = bg;
                }

                if (i < wheelRailIcons.Length && wheelRailIcons[i] != null)
                {
                    Color iconCol = elemColor;
                    iconCol.a = isSelected ? 1.0f : 0.55f;
                    wheelRailIcons[i].color = iconCol;
                }
            }
        }

        private void OnDashStarted()
        {
            dashPulseTimer = 0.14f;
        }

        private void OnDashChargesChanged(DashChargeSnapshot snapshot)
        {
            if (lastDashMax > 0 && snapshot.maxCharges > lastDashMax)
            {
                dashPulseTimer = 0.14f;
            }

            dashIsRecharging = snapshot.currentCharges < snapshot.maxCharges;

            if (dashCountText != null && (snapshot.currentCharges != lastDashCurrent || snapshot.maxCharges != lastDashMax))
            {
                dashCountText.text = $"대시 {snapshot.currentCharges}/{snapshot.maxCharges}";
                lastDashCurrent = snapshot.currentCharges;
                lastDashMax = snapshot.maxCharges;
            }

            if (dashPipContainers != null)
            {
                for (int i = 0; i < dashPipContainers.Length; i++)
                {
                    if (dashPipContainers[i] != null)
                    {
                        dashPipContainers[i].SetActive(i < snapshot.maxCharges);
                    }
                }
            }

            bool hasCharge = snapshot.currentCharges > 0;
            if (dashIconImage != null)
            {
                dashIconImage.color = snapshot.isDashing
                    ? new Color(0.85f, 1.0f, 1.0f, 1f)
                    : (hasCharge ? Color.white : new Color(0.65f, 0.72f, 0.78f, 0.55f));
            }

            if (dashAuraImage != null)
            {
                dashAuraImage.color = snapshot.isDashing
                    ? new Color(0.45f, 0.98f, 0.96f, 0.52f)
                    : (hasCharge ? new Color(0.26f, 0.90f, 0.86f, 0.34f) : new Color(0.26f, 0.90f, 0.86f, 0.08f));
            }

            if (dashBorderImage != null)
            {
                dashBorderImage.color = snapshot.isDashing
                    ? new Color(0.60f, 1.0f, 0.98f, 1f)
                    : (hasCharge ? new Color(0.26f, 0.90f, 0.86f, 0.90f) : new Color(0.35f, 0.45f, 0.52f, 0.45f));
            }

            ApplyDashProgressVisuals(snapshot.currentCharges, snapshot.maxCharges, snapshot.nextChargeProgress);
        }

        private void UpdateDashRechargeVisuals()
        {
            if (playerController == null || !dashIsRecharging) return;

            ApplyDashProgressVisuals(
                playerController.CurrentDashCharges,
                playerController.MaxDashCharges,
                playerController.DashNextChargeProgress);
        }

        private void ApplyDashProgressVisuals(int current, int max, float nextProgress)
        {
            if (dashCooldownOverlay != null)
            {
                dashCooldownOverlay.fillAmount = current > 0 ? 0f : Mathf.Clamp01(1f - nextProgress);
            }

            if (dashPipFills == null) return;

            for (int i = 0; i < dashPipFills.Length; i++)
            {
                Image fillImg = dashPipFills[i];
                if (i >= max || fillImg == null) continue;

                if (i < current)
                {
                    fillImg.fillAmount = 1f;
                    fillImg.color = new Color(0.26f, 0.92f, 0.86f, 1f);
                }
                else if (i == current)
                {
                    fillImg.fillAmount = Mathf.Clamp01(nextProgress);
                    fillImg.color = new Color(0.28f, 0.68f, 0.96f, 0.90f);
                }
                else
                {
                    fillImg.fillAmount = 0f;
                }
            }
        }

        private void OnStatsChanged(int _)
        {
            RefreshCombatStats();
        }

        private void RefreshCombatStats()
        {
            if (combatStatsText == null || GameManager.Instance == null) return;
            combatStatsText.text = $"적 처치: {GameManager.Instance.EnemiesDefeatedCount}";
        }

        private void ShowGameOver()
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }
        }
    }
}
