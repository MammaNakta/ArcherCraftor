using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcherCraftor.Core
{
    /// <summary>
    /// Unity Input System 기반의 중앙 Zero-GC 입력 허브.
    /// Gameplay InputActionMap을 1회만 생성·캐싱하며 매 프레임 힙 할당 없이 입력 상태를 제공합니다.
    /// </summary>
    public static class GameInput
    {
        public const int ConsumableSlotCount = 5;

        private static readonly string[] ConsumableActionNames =
        {
            "ConsumableSlot1",
            "ConsumableSlot2",
            "ConsumableSlot3",
            "ConsumableSlot4",
            "ConsumableSlot5"
        };

        private static readonly string[] ConsumableBindingPaths =
        {
            "<Keyboard>/1",
            "<Keyboard>/2",
            "<Keyboard>/3",
            "<Keyboard>/4",
            "<Keyboard>/5"
        };

        private static InputActionMap gameplayMap;
        private static InputAction moveAction;
        private static InputAction dashAction;
        private static InputAction pointerPositionAction;
        private static InputAction primaryFireAction;
        private static InputAction specialFireAction;
        private static InputAction craftSingleAction;
        private static InputAction craftMaxAction;
        private static InputAction cycleArrowScrollAction;
        private static InputAction restartAction;
        private static InputAction[] consumableSlotActions;

        public static InputActionMap GameplayMap
        {
            get
            {
                EnsureInitialized();
                return gameplayMap;
            }
        }

        public static bool IsInitialized => gameplayMap != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainState()
        {
            Dispose();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeBeforeSceneLoad()
        {
            EnsureInitialized();
        }

        /// <summary>
        /// Gameplay 액션 맵과 모든 InputAction이 초기화 및 활성화되어 있는지 보장합니다.
        /// </summary>
        public static void EnsureInitialized()
        {
            if (gameplayMap != null)
            {
                if (!gameplayMap.enabled)
                {
                    gameplayMap.Enable();
                }
                return;
            }

            gameplayMap = new InputActionMap("Gameplay");

            moveAction = gameplayMap.AddAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            dashAction = gameplayMap.AddAction("Dash", InputActionType.Button, "<Keyboard>/space");
            pointerPositionAction = gameplayMap.AddAction("PointerPosition", InputActionType.Value, "<Pointer>/position");

            primaryFireAction = gameplayMap.AddAction("PrimaryFire", InputActionType.Button, "<Mouse>/leftButton");
            specialFireAction = gameplayMap.AddAction("SpecialFire", InputActionType.Button, "<Mouse>/rightButton");
            craftSingleAction = gameplayMap.AddAction("CraftSingle", InputActionType.Button, "<Mouse>/middleButton");

            craftMaxAction = gameplayMap.AddAction("CraftMax", InputActionType.Button);
            craftMaxAction.AddBinding("<Keyboard>/q");
            craftMaxAction.AddBinding("<Keyboard>/e");

            cycleArrowScrollAction = gameplayMap.AddAction("CycleArrowScroll", InputActionType.Value, "<Mouse>/scroll");
            restartAction = gameplayMap.AddAction("Restart", InputActionType.Button, "<Keyboard>/r");

            consumableSlotActions = new InputAction[ConsumableSlotCount];
            for (int i = 0; i < ConsumableSlotCount; i++)
            {
                consumableSlotActions[i] = gameplayMap.AddAction(
                    ConsumableActionNames[i],
                    InputActionType.Button,
                    ConsumableBindingPaths[i]);
            }

            gameplayMap.Enable();
        }

        public static Vector2 GetMoveInput()
        {
            EnsureInitialized();
            return moveAction.ReadValue<Vector2>();
        }

        public static bool WasDashPressedThisFrame()
        {
            EnsureInitialized();
            return dashAction.WasPressedThisFrame();
        }

        public static Vector2 GetPointerScreenPosition()
        {
            EnsureInitialized();
            if (Mouse.current != null)
            {
                return Mouse.current.position.ReadValue();
            }
            return pointerPositionAction.ReadValue<Vector2>();
        }

        public static float GetScrollY()
        {
            EnsureInitialized();
            return cycleArrowScrollAction.ReadValue<Vector2>().y;
        }

        public static bool WasPrimaryFirePressedThisFrame()
        {
            EnsureInitialized();
            return primaryFireAction.WasPressedThisFrame();
        }

        public static bool IsPrimaryFirePressed()
        {
            EnsureInitialized();
            return primaryFireAction.IsPressed();
        }

        public static bool WasPrimaryFireReleasedThisFrame()
        {
            EnsureInitialized();
            return primaryFireAction.WasReleasedThisFrame();
        }

        public static bool WasSpecialFirePressedThisFrame()
        {
            EnsureInitialized();
            return specialFireAction.WasPressedThisFrame();
        }

        public static bool IsSpecialFirePressed()
        {
            EnsureInitialized();
            return specialFireAction.IsPressed();
        }

        public static bool WasSpecialFireReleasedThisFrame()
        {
            EnsureInitialized();
            return specialFireAction.WasReleasedThisFrame();
        }

        public static bool WasCraftMaxPressedThisFrame()
        {
            EnsureInitialized();
            return craftMaxAction.WasPressedThisFrame();
        }

        public static bool WasCraftSinglePressedThisFrame()
        {
            EnsureInitialized();
            return craftSingleAction.WasPressedThisFrame();
        }

        public static bool WasConsumableSlotPressedThisFrame(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= ConsumableSlotCount)
            {
                return false;
            }

            EnsureInitialized();
            return consumableSlotActions[slotIndex].WasPressedThisFrame();
        }

        public static bool WasRestartPressedThisFrame()
        {
            EnsureInitialized();
            return restartAction.WasPressedThisFrame();
        }

        /// <summary>
        /// 생성된 InputActionMap을 비활성화하고 리소스를 해제합니다.
        /// </summary>
        public static void Dispose()
        {
            if (gameplayMap != null)
            {
                gameplayMap.Disable();
                gameplayMap.Dispose();
                gameplayMap = null;
            }

            moveAction = null;
            dashAction = null;
            pointerPositionAction = null;
            primaryFireAction = null;
            specialFireAction = null;
            craftSingleAction = null;
            craftMaxAction = null;
            cycleArrowScrollAction = null;
            restartAction = null;
            consumableSlotActions = null;
        }
    }
}
