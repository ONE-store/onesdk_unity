#if ONESDK_PRODUCT_CONFLICT
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Editor
{
    /// <summary>
    /// Tells the developer that ONE SDK and ONE SDK for Unity IAP are installed in the same project, and stops builds.
    /// </summary>
    /// <remarks>
    /// Every other assembly of both packages carries the <c>!ONESDK_PRODUCT_CONFLICT</c> constraint, so both products
    /// are switched off together. This assembly has no constraint and references nothing, so it is the only one left to
    /// explain why. The ONE SDK package has the same check with the same text.
    /// </remarks>
    [InitializeOnLoad]
    internal sealed class ProductConflictCheck : IPreprocessBuildWithReport
    {
        internal const string Message =
            "ONE SDK (com.onestorecorp.onesdk) and ONE SDK for Unity IAP (com.onestorecorp.onesdk.unityiap) can't be " +
            "installed in the same project. Both are switched off until you remove one of them in Package Manager.";

        // Shared with the ONE SDK package's check so one editor session shows one dialog.
        const string DialogShownKey = "OneStoreCorp.Sdk.ProductConflict.DialogShown";

        static ProductConflictCheck()
        {
            Debug.LogError(Message);
            if (Application.isBatchMode || SessionState.GetBool(DialogShownKey, false)) return;

            SessionState.SetBool(DialogShownKey, true);
            EditorApplication.delayCall += () => EditorUtility.DisplayDialog("ONE SDK", Message, "OK");
        }

        public int callbackOrder => int.MinValue;

        // Without either product the build would come out with no ONE store library, so it must not go ahead.
        public void OnPreprocessBuild(BuildReport report) => throw new BuildFailedException(Message);
    }
}
#endif
