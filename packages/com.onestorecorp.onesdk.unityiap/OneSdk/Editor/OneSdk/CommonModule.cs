using UnityEditor;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Registers the always-enabled base module: the ONE SDK BOM and entry point (com.onestorecorp.onesdk:onesdk), plus the
    /// ProGuard rules of the ONE store base and sign-in SDKs (com.gaa.sdk.base, com.gaa.sdk.auth) that ONE SDK wraps.
    /// </summary>
    /// <remarks>
    /// It has no switch, so every Android build carries it; a module with a switch adds its own library on top.
    /// </remarks>
    [InitializeOnLoad]
    static class CommonModule
    {
        static CommonModule()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor
            {
                Id = "common",
                DisplayName = "ONE SDK",
                AndroidPlatforms = new[] { OneSdkArtifacts.Bom },
                AndroidPackages = new[] { OneSdkArtifacts.Core },
                ProguardRulesRelativePath = "Proguard/onestore-common-proguard.txt",
            });
        }
    }
}
