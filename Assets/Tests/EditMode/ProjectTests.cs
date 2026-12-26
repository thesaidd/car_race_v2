using System.IO;
using GeceHatti.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti.Tests
{
    /// <summary>What the project builder has to leave behind. Run Gece Hattı > Build Project first.</summary>
    public sealed class ProjectTests
    {
        [Test]
        public void ScenesAreInTheBuildList()
        {
            var s = EditorBuildSettings.scenes; Assert.AreEqual(3, s.Length); StringAssert.Contains(GameRoot.Boot, s[0].path); foreach (var x in s) { Assert.IsTrue(x.enabled); Assert.IsTrue(File.Exists(x.path), x.path); }
        }

        [Test]
        public void EveryQualityLevelHasAnHdrpAsset()
        {
            Assert.AreEqual(4, QualitySettings.names.Length); for (int i = 0; i < 4; i++) Assert.IsInstanceOf<HDRenderPipelineAsset>(QualitySettings.GetRenderPipelineAssetAt(i), QualitySettings.names[i]); Assert.IsInstanceOf<HDRenderPipelineAsset>(GraphicsSettings.defaultRenderPipeline); Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace);
        }

        [Test]
        public void SelfCheckPasses() { var items = SelfCheck.Run(); foreach (var i in items) Assert.IsTrue(i.ok, SelfCheck.Report(items)); }

        [Test]
        public void MaterialsUseWorkingShaders()
        {
            foreach (var m in GameAssets.Instance.materials) { Assert.IsNotNull(m); Assert.AreEqual("HDRP/Lit", m.shader.name, m.name); } Assert.IsNotNull(GameAssets.Instance.effectShader); Assert.IsFalse(ShaderUtil.ShaderHasError(GameAssets.Instance.effectShader));
        }
    }
}
