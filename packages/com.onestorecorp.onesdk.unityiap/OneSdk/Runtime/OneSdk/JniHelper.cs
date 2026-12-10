#if UNITY_ANDROID
using System;
using UnityEngine;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// Looks up Android objects that ONE SDK calls need over JNI. Android players only.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every method returns a new <see cref="AndroidJavaObject"/>; dispose it (for example with <c>using</c>) when
    /// done.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public static class JniHelper
    {
        /// <summary>
        /// Returns the Activity that hosts the Unity player.
        /// </summary>
        /// <returns>
        /// <c>UnityPlayer.currentActivity</c>; dispose it when done
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static AndroidJavaObject GetUnityAndroidActivity()
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                return unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            }
        }

        /// <summary>
        /// Returns the application context of the Unity player's Activity.
        /// </summary>
        /// <returns>
        /// the application <c>Context</c>; dispose it when done
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static AndroidJavaObject GetApplicationContext()
        {
            using (var activity = GetUnityAndroidActivity())
            {
                return activity.Call<AndroidJavaObject>("getApplicationContext");
            }
        }

        /// <summary>
        /// Returns a store's own extension of Java <c>OneSdk.purchase</c> (<c>storeExtensions(Class)</c>), for example
        /// ONE store's <c>com.onestorecorp.onesdk.purchase.api.onestore.OneStoreExtensions</c>.
        /// </summary>
        /// <param name="extensionsClass">full name of the Java extension interface, one that implements <c>StoreExtensions</c></param>
        /// <returns>
        /// the extension object, to dispose when done, or <see langword="null"/> when this build's store is another one
        /// or ONE SDK has not started
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static AndroidJavaObject GetStoreExtensions(string extensionsClass)
        {
            // An AndroidJavaClass is passed as the java.lang.Class object; Class.forName over JNI would search the
            // system class loader, which does not see the app's classes.
            using (var oneSdk = new AndroidJavaClass(CommonConstants.OneSdk))
            using (var purchase = oneSdk.GetStatic<AndroidJavaObject>("purchase"))
            using (var type = new AndroidJavaClass(extensionsClass))
            {
                return purchase.Call<AndroidJavaObject>("storeExtensions", type);
            }
        }

        /// <summary>
        /// Creates a Java <c>ArrayList</c> of strings.
        /// </summary>
        /// <param name="inputs">the strings to add, in order</param>
        /// <returns>
        /// a new <c>java.util.ArrayList</c>; dispose it when done
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static AndroidJavaObject CreateJavaArrayList(params string[] inputs)
        {
            var javaList = new AndroidJavaObject("java.util.ArrayList");
            foreach (var input in inputs)
            {
                javaList.Call<bool>("add", input);
            }

            return javaList;
        }

        /// <summary>
        /// Calls a void Java method named by its JNI signature, then clears any Java exception it threw, so that the
        /// exception is not left pending to abort the process at the next JNI call.
        /// </summary>
        /// <param name="target">the Java object whose method is called</param>
        /// <param name="method">the Java method name</param>
        /// <param name="signature">the JNI method signature, for example <c>(Landroid/app/Activity;)V</c></param>
        /// <param name="args">the arguments; a null object reference is <see cref="IntPtr.Zero"/></param>
        internal static void CallVoidBySignature(AndroidJavaObject target, string method, string signature, params jvalue[] args)
        {
            var methodId = AndroidJNIHelper.GetMethodID(target.GetRawClass(), method, signature, false);
            AndroidJNI.CallVoidMethod(target.GetRawObject(), methodId, args);
            var exception = AndroidJNI.ExceptionOccurred();
            if (exception != IntPtr.Zero)
            {
                AndroidJNI.ExceptionDescribe();   // stack trace to logcat
                AndroidJNI.ExceptionClear();
                AndroidJNI.DeleteLocalRef(exception);
                OneStoreLogger.Warning("[OneSdk] Java {0} threw an exception; see logcat for the stack trace.", method);
            }
        }
    }
}
#endif
