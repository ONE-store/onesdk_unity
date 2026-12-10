#if UNITY_ANDROID
using UnityEngine;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// JNI calls to com.onestorecorp.onesdk.OneSdk.
    /// </summary>
    internal sealed class AndroidNativeOneSdk : INativeOneSdk
    {
        /// <summary>
        /// Java class of ONE SDK's entry point.
        /// </summary>
        public const string JavaClass = "com.onestorecorp.onesdk.OneSdk";
        /// <summary>
        /// Static method that starts ONE SDK with the application context.
        /// </summary>
        public const string InitializeMethod = "initialize";

        public void Initialize()
        {
            using (var context = JniHelper.GetApplicationContext())
            using (var oneSdk = new AndroidJavaClass(JavaClass))
            {
                oneSdk.CallStatic(InitializeMethod, context);
            }
        }
    }
}
#endif
