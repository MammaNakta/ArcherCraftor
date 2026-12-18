using NUnit.Framework;
using UnityEngine;
using ArcherCraftor.Tests.Harness;
using ArcherCraftor.Vision;

namespace ArcherCraftor.Tests.EditMode
{
    [TestFixture]
    public class OcclusionFadeTargetTests
    {
        private static readonly int OcclusionFadeId = Shader.PropertyToID("_OcclusionFade");

        [TearDown]
        public void TearDown()
        {
            TestHarnessHelper.Cleanup();
        }

        [Test]
        public void SetFade_UpdatesSpriteRendererPropertyBlockAndClampsAlpha()
        {
            GameObject root = TestHarnessHelper.CreateTestObject("Test_PropRoot");
            var sr = root.AddComponent<SpriteRenderer>();
            var fadeTarget = root.AddComponent<OcclusionFadeTarget>();

            fadeTarget.SetFade(0.28f);
            Assert.AreEqual(0.28f, fadeTarget.CurrentAlpha, 0.001f);

            var block = new MaterialPropertyBlock();
            sr.GetPropertyBlock(block);
            Assert.AreEqual(0.28f, block.GetFloat(OcclusionFadeId), 0.001f);

            fadeTarget.SetFade(-1f);
            Assert.AreEqual(0f, fadeTarget.CurrentAlpha, 0.001f);

            fadeTarget.SetFade(2f);
            Assert.AreEqual(1f, fadeTarget.CurrentAlpha, 0.001f);
        }

        [Test]
        public void ExplicitTargetRenderers_ExcludesShadowDiscFromFade()
        {
            GameObject root = TestHarnessHelper.CreateTestObject("Test_TreeProp");
            GameObject shadowObj = TestHarnessHelper.CreateTestObject("ShadowDisc");
            shadowObj.transform.SetParent(root.transform, false);
            var shadowSr = shadowObj.AddComponent<SpriteRenderer>();

            GameObject propObj = TestHarnessHelper.CreateTestObject("PropSprite");
            propObj.transform.SetParent(root.transform, false);
            var propSr = propObj.AddComponent<SpriteRenderer>();

            var fadeTarget = root.AddComponent<OcclusionFadeTarget>();
            fadeTarget.SetTargetRenderers(propSr);

            fadeTarget.SetFade(0.30f);

            var propBlock = new MaterialPropertyBlock();
            propSr.GetPropertyBlock(propBlock);
            Assert.AreEqual(0.30f, propBlock.GetFloat(OcclusionFadeId), 0.001f);

            var shadowBlock = new MaterialPropertyBlock();
            shadowSr.GetPropertyBlock(shadowBlock);
            Assert.IsTrue(shadowBlock.isEmpty, "ShadowDisc에는 _OcclusionFade PropertyBlock이 덮어쓰이지 않아야 합니다.");
        }
    }
}
