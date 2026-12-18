using NUnit.Framework;
using UnityEngine.InputSystem;
using ArcherCraftor.Core;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class GameInputTests
    {
        [TearDown]
        public void TearDown()
        {
            GameInput.Dispose();
        }

        [Test]
        public void GameplayMap_InitializesWithAllRequiredActionsAndEnabledState()
        {
            InputActionMap map = GameInput.GameplayMap;

            Assert.IsNotNull(map);
            Assert.IsTrue(GameInput.IsInitialized);
            Assert.IsTrue(map.enabled);

            Assert.IsNotNull(map.FindAction("Move"));
            Assert.IsNotNull(map.FindAction("Dash"));
            Assert.IsNotNull(map.FindAction("PointerPosition"));
            Assert.IsNotNull(map.FindAction("PrimaryFire"));
            Assert.IsNotNull(map.FindAction("SpecialFire"));
            Assert.IsNotNull(map.FindAction("CraftSingle"));
            Assert.IsNotNull(map.FindAction("CraftMax"));
            Assert.IsNotNull(map.FindAction("CycleArrowScroll"));
            Assert.IsNotNull(map.FindAction("Restart"));

            for (int i = 1; i <= GameInput.ConsumableSlotCount; i++)
            {
                Assert.IsNotNull(map.FindAction($"ConsumableSlot{i}"), $"ConsumableSlot{i} 액션이 존재해야 합니다.");
            }
        }

        [Test]
        public void WasConsumableSlotPressedThisFrame_OutOfRangeIndex_ReturnsFalseSafely()
        {
            Assert.IsFalse(GameInput.WasConsumableSlotPressedThisFrame(-1));
            Assert.IsFalse(GameInput.WasConsumableSlotPressedThisFrame(GameInput.ConsumableSlotCount));
            Assert.IsFalse(GameInput.WasConsumableSlotPressedThisFrame(99));
        }

        [Test]
        public void Dispose_ClearsInitializedState_AndAllowsCleanReinitialization()
        {
            Assert.IsNotNull(GameInput.GameplayMap);
            Assert.IsTrue(GameInput.IsInitialized);

            GameInput.Dispose();
            Assert.IsFalse(GameInput.IsInitialized);

            InputActionMap reinitialized = GameInput.GameplayMap;
            Assert.IsNotNull(reinitialized);
            Assert.IsTrue(GameInput.IsInitialized);
            Assert.IsTrue(reinitialized.enabled);
        }
    }
}
