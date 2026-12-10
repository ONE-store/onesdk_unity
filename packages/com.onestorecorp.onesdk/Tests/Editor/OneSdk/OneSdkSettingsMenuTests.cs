using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;
using UnityEditor;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneSdkSettingsMenuTests
    {
        Action<string> _open;

        [SetUp]
        public void SaveTheOpener() => _open = OneSdkSettingsProvider.OpenSettings;

        [TearDown]
        public void TearDown() => OneSdkSettingsProvider.OpenSettings = _open;

        static MenuItem MenuOf(MethodInfo method) => method.GetCustomAttributes<MenuItem>().Single(m => !m.validate);

        [Test]
        public void TheSettingsMenuIsRegisteredOnce()
        {
            var methods = TypeCache.GetMethodsWithAttribute<MenuItem>()
                .Where(m => m.GetCustomAttributes<MenuItem>().Any(a => !a.validate && a.menuItem == OneSdkSettingsProvider.MenuPath))
                .ToList();

            Assert.AreEqual(1, methods.Count, "one menu item at " + OneSdkSettingsProvider.MenuPath);
            Assert.AreEqual(typeof(OneSdkSettingsProvider), methods[0].DeclaringType);
            Assert.AreEqual(nameof(OneSdkSettingsProvider.Open), methods[0].Name);
        }

        [Test]
        public void TheMenuOpensTheSettingsPage()
        {
            var opened = new List<string>();
            OneSdkSettingsProvider.OpenSettings = opened.Add;

            OneSdkSettingsProvider.Open();

            CollectionAssert.AreEqual(new[] { OneSdkSettingsProvider.SettingsPath }, opened);
            Assert.AreEqual(OneSdkSettingsProvider.SettingsPath, OneSdkSettingsProvider.Create().settingsPath);
        }

        [Test]
        public void TheSettingsMenuSitsLastBelowASeparator()
        {
            var settings = MenuOf(typeof(OneSdkSettingsProvider).GetMethod(nameof(OneSdkSettingsProvider.Open)));
            var windows = new[]
            {
                MenuOf(typeof(ProductCatalogWindow).GetMethod(nameof(ProductCatalogWindow.Open))),
                MenuOf(typeof(EditorStoreWindow).GetMethod(nameof(EditorStoreWindow.Open))),
            };

            Assert.AreEqual(OneSdkSettingsProvider.MenuPriority, settings.priority);
            foreach (var window in windows)
            {
                StringAssert.StartsWith("Window/ONE store/", window.menuItem);
                Assert.Greater(settings.priority, window.priority + 10, window.menuItem + ": Unity draws a separator between items more than 10 apart");
            }
        }
    }
}
