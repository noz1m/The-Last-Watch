using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor.Tests
{
    /// <summary>Typography rules of the UI design system (UI task 1).</summary>
    public class DesignSystemTests
    {
        [TestCase(11, TypeScale.Caption)]
        [TestCase(12, TypeScale.Caption)]
        [TestCase(13, TypeScale.Body)]
        [TestCase(15, TypeScale.BodyLarge)]
        [TestCase(17, TypeScale.BodyLarge)]
        [TestCase(19, TypeScale.Title)]
        [TestCase(21, TypeScale.Title)]
        [TestCase(26, TypeScale.ScreenTitle)]
        [TestCase(34, TypeScale.Display)]
        [TestCase(70, 72)]
        public void SnapsToNearestStepRoundingTiesUp(int requested, int expected) =>
            Assert.AreEqual(expected, TypeScale.Snap(requested));

        [Test]
        public void LabelUsesScaleAndInter()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                var label = OperationsUi.Label(root.transform, "x", new Rect(0, 0, 100, 20), 15, Color.white);
                Assert.AreEqual(TypeScale.BodyLarge, label.fontSize);
                StringAssert.StartsWith("Inter", label.font.name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void BuiltInBoldBecomesSemiBoldFace()
        {
            var host = new GameObject("text", typeof(RectTransform), typeof(Text));
            try
            {
                var text = host.GetComponent<Text>();
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontStyle = FontStyle.Bold;
                OperationsUi.ApplyDefaultFont(text);
                Assert.AreEqual("Inter-SemiBold", text.font.name);
                Assert.AreEqual(FontStyle.Normal, text.fontStyle);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void FauxBoldOnDesignFontBecomesRealFace()
        {
            var host = new GameObject("text", typeof(RectTransform), typeof(Text));
            try
            {
                var text = host.GetComponent<Text>();
                text.font = OperationsUi.GetFont(FontRole.Mono);
                text.fontStyle = FontStyle.Bold;
                OperationsUi.ApplyDefaultFont(text);
                Assert.AreEqual("JetBrainsMono-Bold", text.font.name);
                Assert.AreEqual(FontStyle.Normal, text.fontStyle);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
