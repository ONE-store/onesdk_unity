using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneSdkTests
    {
        sealed class FakeNative : INativeOneSdk
        {
            public int InitCalls;
            public Exception FailWith;

            public void Initialize()
            {
                InitCalls++;
                if (FailWith != null)
                {
                    throw FailWith;
                }
            }
        }

        FakeNative _native;
        OneStoreSettings _settings;

        [SetUp]
        public void SetUp()
        {
            Reset();
            _native = new FakeNative();
            OneSdk.Native = _native;
            _settings = ScriptableObject.CreateInstance<OneStoreSettings>();
            OneSdk.SettingsSource = () => _settings;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_settings);
            Reset();
        }

        /// <summary>The same reset the player runs at SubsystemRegistration.</summary>
        static void Reset()
            => typeof(OneSdk).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

        [Test]
        public void InitStartsTheJavaSideOnce()
        {
            OneSdk.Initialize();
            OneSdk.Initialize();

            Assert.AreEqual(1, _native.InitCalls);
            Assert.IsTrue(OneSdk.IsInitialized);
        }

        [Test]
        public void AFailedInitIsLoggedAndRetriedByTheNextCall()
        {
            _native.FailWith = new InvalidOperationException("no ONE SDK in this build");
            LogAssert.Expect(LogType.Error, "ONE SDK: [OneSdk] ONE SDK could not be started: no ONE SDK in this build");

            OneSdk.Initialize();
            Assert.IsFalse(OneSdk.IsInitialized);

            _native.FailWith = null;
            OneSdk.Initialize();
            Assert.AreEqual(2, _native.InitCalls);
            Assert.IsTrue(OneSdk.IsInitialized);
        }

        [Test]
        public void AMissingSettingsAssetIsLoggedAfterTheStart()
        {
            OneSdk.SettingsSource = () => null;
            LogAssert.Expect(LogType.Error, "ONE SDK: [OneSdk] OneStoreSettings not found in Resources: purchase was not configured, so every purchase call ends with DeveloperError, and the license check has no key. Open Project Settings > ONE store.");

            OneSdk.Initialize();

            Assert.IsTrue(OneSdk.IsInitialized);
        }

        [Test]
        public void SetDebugLogIsTheLoggerSwitch()
        {
            OneSdk.SetDebugLog(true);
            Assert.IsTrue(OneStoreLogger.IsDebugEnabled);

            OneSdk.SetDebugLog(false);
            Assert.IsFalse(OneStoreLogger.IsDebugEnabled);
        }

        [Test]
        public void TheEditorGetsTheNoOpNativeSide()
        {
            Reset();
            Assert.IsInstanceOf<NoopNativeOneSdk>(OneSdk.Native);
        }
    }
}
