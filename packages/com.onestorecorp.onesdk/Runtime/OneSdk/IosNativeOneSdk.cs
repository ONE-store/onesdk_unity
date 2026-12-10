#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// The onesdk-ios calls behind <see cref="OneSdk"/>, through the Swift bridge in Plugins/iOS/OneSdkBridge.swift.
    /// </summary>
    internal sealed class IosNativeOneSdk : INativeOneSdk
    {
        [DllImport("__Internal")]
        static extern void oneSdk_configure();

        [DllImport("__Internal")]
        static extern void oneSdk_setDebugLog(int enabled);

        /// <summary>
        /// onesdk-ios <c>OneSdk.configure()</c>, which starts the core and the modules in the build.
        /// </summary>
        public void Initialize() => oneSdk_configure();

        /// <summary>
        /// onesdk-ios <c>OneSdk.setDebugLog</c>; it applies at once, also before <see cref="Initialize"/>.
        /// </summary>
        internal static void SetDebugLog(bool enabled) => oneSdk_setDebugLog(enabled ? 1 : 0);
    }
}
#endif
