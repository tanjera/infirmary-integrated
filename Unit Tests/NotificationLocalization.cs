using System;

using II.Localization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tests {

    [TestClass]
    public class NotificationLocalization {

        [TestMethod]
        public void UpdateNotificationKeysExistForEverySupportedLanguage () {
            string [] keys = { "UPGRADE:UpdateTitle", "UPGRADE:Mute" };

            foreach (Language.Languages language in Enum.GetValues<Language.Languages> ()) {
                foreach (string key in keys) {
                    bool found = Language.GetDictionary (language).TryGetValue (key, out string? value);
                    Assert.IsTrue (found, $"{language} is missing {key}.");
                    Assert.IsFalse (string.IsNullOrWhiteSpace (value), $"{language} has an empty value for {key}.");
                }
            }
        }
    }
}