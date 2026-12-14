using NUnit.Framework;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap.Editor.Tests
{
    public class LocalizationTests
    {
        [TestCase("", SystemLanguage.Russian, "ru")]
        [TestCase("", SystemLanguage.German, "en")]
        [TestCase("en", SystemLanguage.Russian, "en")]
        [TestCase("ru", SystemLanguage.English, "ru")]
        public void SelectsLanguage(string saved, SystemLanguage system, string expected) =>
            Assert.AreEqual(expected, LocalizationManager.InitialLanguage(saved, system));
    }
}
