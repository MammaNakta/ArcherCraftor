using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ArcherCraftor.Combat;
using ArcherCraftor.Crafting;
using ArcherCraftor.Player;
using ArcherCraftor.UI;

namespace ArcherCraftor.Tests.PlayMode
{
    public class HudLivePlayModeTests
    {
        private IEnumerator LoadPrototypeScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("PrototypeSandbox", LoadSceneMode.Single);
            Assert.IsNotNull(load, "PrototypeSandbox 씬을 로드할 수 있어야 합니다 (Build Settings 등록 확인).");
            while (!load.isDone)
            {
                yield return null;
            }
            yield return null; // Awake/Start 완료 대기
        }

        [UnityTest]
        public IEnumerator HealthBar_DamageTrailAndHealingPotion_UpdatesLiveUI()
        {
            yield return LoadPrototypeScene();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Assert.IsNotNull(player);
            Health playerHealth = player.GetComponent<Health>();
            Assert.IsNotNull(playerHealth);

            GameObject canvas = GameObject.Find("InGame_Canvas");
            Assert.IsNotNull(canvas);

            Image hpFill = canvas.transform.Find("HealthBarRoot/HealthFrame/HealthTrack/HealthFill").GetComponent<Image>();
            Image hpTrail = canvas.transform.Find("HealthBarRoot/HealthFrame/HealthTrack/HealthTrail").GetComponent<Image>();
            Text hpText = canvas.transform.Find("HealthBarRoot/HealthFrame/HealthTrack/HealthText").GetComponent<Text>();
            Text slot1Count = canvas.transform.Find("ConsumableBarRoot/ConsumableSlot_1/Count").GetComponent<Text>();
            Text toastText = canvas.transform.Find("ActionToast/ToastText").GetComponent<Text>();
            CanvasGroup toastGroup = canvas.transform.Find("ActionToast").GetComponent<CanvasGroup>();

            playerHealth.SetInvulnerable(false);
            playerHealth.TakeDamage(40f, Vector3.zero, Vector3.up);

            float expectedDamageRatio = playerHealth.CurrentHealth / playerHealth.MaxHealth;
            Assert.AreEqual(expectedDamageRatio, hpFill.fillAmount, 0.01f);
            Assert.Greater(hpTrail.fillAmount, hpFill.fillAmount, "피격 직후 적색 잔상 바가 체력 바보다 길게 남아야 함");

            float trailBeforeWait = hpTrail.fillAmount;
            yield return new WaitForSeconds(0.45f);
            Assert.Less(hpTrail.fillAmount, trailBeforeWait, "대기 시간 이후 적색 잔상 바가 서서히 줄어들어야 함");

            // 적 탄막 개입 방지를 위해 무적 전환 후 치유 물약 사용
            playerHealth.SetInvulnerable(true);
            float hpBeforePotion = playerHealth.CurrentHealth;
            bool used = ConsumableQuickBarManager.Instance.TryUseSlot(0);

            Assert.IsTrue(used);
            Assert.AreEqual(Mathf.Min(playerHealth.MaxHealth, hpBeforePotion + 25f), playerHealth.CurrentHealth, 0.01f);
            Assert.AreEqual("2", slot1Count.text);
            Assert.Greater(toastGroup.alpha, 0.5f);
            StringAssert.Contains("치유 물약", toastText.text);
            StringAssert.Contains("HP", hpText.text);
        }

        [UnityTest]
        public IEnumerator ConsumableSlots_2To5_EffectsAndEmptyGuard_WorkLive()
        {
            yield return LoadPrototypeScene();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Health playerHealth = player.GetComponent<Health>();
            GameObject canvas = GameObject.Find("InGame_Canvas");

            Text slot2Count = canvas.transform.Find("ConsumableBarRoot/ConsumableSlot_2/Count").GetComponent<Text>();
            Text slot3Count = canvas.transform.Find("ConsumableBarRoot/ConsumableSlot_3/Count").GetComponent<Text>();
            Text slot4Count = canvas.transform.Find("ConsumableBarRoot/ConsumableSlot_4/Count").GetComponent<Text>();
            Text toastText = canvas.transform.Find("ActionToast/ToastText").GetComponent<Text>();

            // [2] 정화 해독제
            playerHealth.ApplyVulnerability(1.5f, 10f);
            Assert.AreEqual(1.5f, playerHealth.VulnerabilityMultiplier, 0.001f);
            Assert.IsTrue(ConsumableQuickBarManager.Instance.TryUseSlot(1));
            Assert.AreEqual(1.0f, playerHealth.VulnerabilityMultiplier, 0.001f);
            Assert.AreEqual("1", slot2Count.text);

            // [3] 신속 영약 (1개 사용 후 소진)
            Assert.IsTrue(ConsumableQuickBarManager.Instance.TryUseSlot(2));
            Assert.AreEqual("0", slot3Count.text);
            Assert.IsFalse(ConsumableQuickBarManager.Instance.TryUseSlot(2));

            // [4] 집중 연고
            Assert.IsTrue(ConsumableQuickBarManager.Instance.TryUseSlot(3));
            Assert.AreEqual("1", slot4Count.text);

            // [5] 빈 슬롯
            Assert.IsFalse(ConsumableQuickBarManager.Instance.TryUseSlot(4));
            StringAssert.Contains("빈 슬롯", toastText.text);
        }

        [UnityTest]
        public IEnumerator DualQuiver_WheelCycle_QuickCraftBadgeAndAutoCraft_WorkLive()
        {
            yield return LoadPrototypeScene();

            GameObject canvas = GameObject.Find("InGame_Canvas");
            Text specialLabel = canvas.transform.Find("DualQuiverRoot/DualQuiverBody/SpecialCard/SpecialLabel").GetComponent<Text>();
            GameObject quickCraftBadge = canvas.transform.Find("DualQuiverRoot/DualQuiverBody/SpecialCard/SpecialSlotWell/QuickCraftBadge").gameObject;

            var crafting = FieldCraftingManager.Instance;
            Assert.IsNotNull(crafting);

            // Impact -> Blast (화염)
            crafting.CycleSpecialArrow(1);
            Assert.AreEqual(ArrowType.Blast, crafting.SelectedSpecialArrow);
            Assert.AreEqual("화염 (2/10)", specialLabel.text);
            Assert.IsFalse(quickCraftBadge.activeSelf);

            // 2발 모두 소비 -> 0/10 & 즉석 배지 표시
            Assert.IsTrue(crafting.TryConsumeSelectedForFire(out ArrowType fired1, out bool auto1));
            Assert.IsFalse(auto1);
            Assert.IsTrue(crafting.TryConsumeSelectedForFire(out ArrowType fired2, out bool auto2));
            Assert.IsFalse(auto2);

            Assert.AreEqual("화염 (0/10)", specialLabel.text);
            Assert.IsTrue(quickCraftBadge.activeSelf, "탄약 0발 + 재료 보유 시 즉석 배지가 표시되어야 함");

            // 0/10 상태에서 발사 -> 자동 즉석 제작 발동 (FlameBerry 2 -> 1)
            int resBefore = crafting.GetResourceCount(ResourceType.FlameBerry);
            Assert.IsTrue(crafting.TryConsumeSelectedForFire(out ArrowType fired3, out bool auto3));
            Assert.AreEqual(ArrowType.Blast, fired3);
            Assert.IsTrue(auto3);
            Assert.AreEqual(resBefore - 1, crafting.GetResourceCount(ResourceType.FlameBerry));

            // Q키 일괄 제작 -> 화살 1발 충전, 즉석 배지 숨김
            int crafted = crafting.CraftMaxSelected();
            Assert.AreEqual(1, crafted);
            Assert.AreEqual(1, crafting.GetArrowCount(ArrowType.Blast));
            Assert.AreEqual("화염 (1/10)", specialLabel.text);
            Assert.IsFalse(quickCraftBadge.activeSelf);
        }

        [UnityTest]
        public IEnumerator HudButtons_OnClick_DriveConsumablesAndWheelSelection()
        {
            yield return LoadPrototypeScene();

            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
            Assert.IsNotNull(eventSystem, "PrototypeSandbox 씬에 EventSystem이 존재해야 합니다.");
            Assert.IsNotNull(eventSystem.GetComponent<InputSystemUIInputModule>(), "EventSystem은 InputSystemUIInputModule을 사용해야 합니다.");
            Assert.IsNull(eventSystem.GetComponent<StandaloneInputModule>(), "레거시 StandaloneInputModule이 남아 있으면 안 됩니다.");

            GameObject canvas = GameObject.Find("InGame_Canvas");
            Button slot1Btn = canvas.transform.Find("ConsumableBarRoot/ConsumableSlot_1").GetComponent<Button>();
            Text slot1Count = canvas.transform.Find("ConsumableBarRoot/ConsumableSlot_1/Count").GetComponent<Text>();
            Button frostWheelBtn = canvas.transform.Find("DualQuiverRoot/DualQuiverBody/WheelRail/ElementIcons/WheelElem_2").GetComponent<Button>();
            Text specialLabel = canvas.transform.Find("DualQuiverRoot/DualQuiverBody/SpecialCard/SpecialLabel").GetComponent<Text>();

            slot1Btn.onClick.Invoke();
            yield return null;
            Assert.AreEqual("2", slot1Count.text);

            frostWheelBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(ArrowType.Frost, FieldCraftingManager.Instance.SelectedSpecialArrow);
            Assert.AreEqual("서리 (2/10)", specialLabel.text);
        }

        [UnityTest]
        public IEnumerator DashHud_TwoDefaultCharges_RechargeAndModifierExpansion_WorkLive()
        {
            yield return LoadPrototypeScene();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Assert.IsNotNull(player);
            PlayerController controller = player.GetComponent<PlayerController>();
            Assert.IsNotNull(controller);

            GameObject canvas = GameObject.Find("InGame_Canvas");
            Assert.IsNotNull(canvas);

            Transform dashRoot = canvas.transform.Find("DashStatusRoot");
            Assert.IsNotNull(dashRoot, "우하단 대시 HUD(DashStatusRoot)가 씬에 존재해야 합니다.");

            Text dashCountText = dashRoot.Find("DashFrame/DashCountText").GetComponent<Text>();
            Image dashCooldownOverlay = dashRoot.Find("DashFrame/DashSlotWell/DashCooldownOverlay").GetComponent<Image>();
            GameObject pip0 = dashRoot.Find("DashFrame/DashChargePips/DashChargePip_0").gameObject;
            GameObject pip1 = dashRoot.Find("DashFrame/DashChargePips/DashChargePip_1").gameObject;
            GameObject pip2 = dashRoot.Find("DashFrame/DashChargePips/DashChargePip_2").gameObject;
            GameObject pip3 = dashRoot.Find("DashFrame/DashChargePips/DashChargePip_3").gameObject;

            Assert.AreEqual(2, controller.MaxDashCharges);
            Assert.AreEqual(2, controller.CurrentDashCharges);
            Assert.AreEqual("대시 2/2", dashCountText.text);
            Assert.IsTrue(pip0.activeSelf);
            Assert.IsTrue(pip1.activeSelf);
            Assert.IsFalse(pip2.activeSelf);
            Assert.IsFalse(pip3.activeSelf);

            // 1차 대시 소비 (1/2)
            Assert.IsTrue(controller.TryStartDash());
            Assert.AreEqual(1, controller.CurrentDashCharges);
            Assert.AreEqual("대시 1/2", dashCountText.text);

            yield return new WaitForSeconds(0.25f);

            // 2차 대시 소비 (0/2) + 재충전 오버레이 표시 + 3차 즉시 대시 차단
            Assert.IsTrue(controller.TryStartDash());
            Assert.AreEqual(0, controller.CurrentDashCharges);
            Assert.AreEqual("대시 0/2", dashCountText.text);
            Assert.Greater(dashCooldownOverlay.fillAmount, 0f);
            Assert.IsFalse(controller.TryStartDash(), "대시 중이거나 충전 횟수가 0이면 추가 대시가 불가능해야 함");

            yield return new WaitForSeconds(0.25f);

            // 아이템(+1) 및 스킬(+1, 재충전 20% 단축) 모디파이어 적용 -> 최대 4회 확장
            Assert.IsTrue(controller.SetDashChargeModifier("item_gale_boots", DashChargeModifierCategory.Item, 1, 1.0f));
            Assert.IsTrue(controller.SetDashChargeModifier("skill_wind_step", DashChargeModifierCategory.Skill, 1, 0.8f));
            Assert.AreEqual(4, controller.MaxDashCharges);
            Assert.IsTrue(pip2.activeSelf);
            Assert.IsTrue(pip3.activeSelf);
            StringAssert.EndsWith("/4", dashCountText.text);

            // 1.0초 대기 후 최소 1회 이상 재충전 확인
            yield return new WaitForSeconds(1.0f);
            Assert.GreaterOrEqual(controller.CurrentDashCharges, 1);

            // 모디파이어 해제 시 기본 최대치 2회로 원복
            controller.RemoveDashChargeModifier("item_gale_boots");
            controller.RemoveDashChargeModifier("skill_wind_step");
            Assert.AreEqual(2, controller.MaxDashCharges);
            Assert.IsFalse(pip2.activeSelf);
            Assert.IsFalse(pip3.activeSelf);
            StringAssert.EndsWith("/2", dashCountText.text);
        }
    }
}
