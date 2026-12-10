using System;
using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// What an iOS build needs from the project, kept free of the Xcode API so that it is testable without the iOS
    /// Build Support module: the Swift package product to link and the checks made before the build.
    /// </summary>
    internal static class IosBuildRules
    {
        /// <summary>
        /// The lowest iOS version onesdk-ios runs on.
        /// </summary>
        internal static readonly Version MinimumIos = new Version(15, 0);

        /// <summary>
        /// The Swift package product with the purchase module; it brings the entry point and the core with it.
        /// </summary>
        internal const string PurchaseProduct = "OneSDKPurchase";

        /// <summary>
        /// The Swift package product without the purchase module: the entry point and the core, so that
        /// <c>OneSdk.Purchase</c> answers ModuleNotInstalled as on Android.
        /// </summary>
        internal const string BaseProduct = "OneSDK";

        /// <summary>
        /// The product to link for the project's In-App Purchasing switch.
        /// </summary>
        internal static string Product(bool inAppPurchasing) => inAppPurchasing ? PurchaseProduct : BaseProduct;

        /// <summary>
        /// The minimum iOS version Unity builds for when Player Settings leave it empty, by editor version.
        /// </summary>
        /// <param name="unityVersion">for example <c>6000.5.2f1</c> or <c>2022.3.62f3</c></param>
        internal static Version BuiltInMinimumIos(string unityVersion)
        {
            var parts = (unityVersion ?? "").Split('.');
            int.TryParse(parts.Length > 0 ? parts[0] : "", out var major);
            int.TryParse(parts.Length > 1 ? parts[1] : "", out var minor);
            if (major > 6000 || (major == 6000 && minor >= 4))
            {
                return new Version(15, 0);
            }

            return major >= 6000 || Compare(unityVersion, "2022.3.72f1") >= 0 ? new Version(13, 0) : new Version(12, 0);
        }

        /// <summary>
        /// The first editor of each release stream whose Xcode project adopts the UIScene life cycle, which apps built
        /// with the iOS 27 SDK need to launch on iOS 27 (Unity's announcement 「Update your editor to receive UIScene
        /// lifecycle support」). A stream that is not listed has no such version.
        /// </summary>
        static readonly (string stream, string first)[] UiSceneEditors =
        {
            ("2022.3", "2022.3.72f1"),
            ("6000.0", "6000.0.68f1"),
            ("6000.3", "6000.3.8f1"),
            ("6000.4", "6000.4.0b8"),
            ("6000.5", "6000.5.0a3"),
        };

        /// <summary>
        /// The editor version to update to for an iOS build, or <see langword="null"/> when <paramref name="unityVersion"/>
        /// already generates the UIScene life cycle.
        /// </summary>
        internal static string UiSceneUpdate(string unityVersion)
        {
            var parts = (unityVersion ?? "").Split('.');
            int.TryParse(parts.Length > 0 ? parts[0] : "", out var major);
            int.TryParse(parts.Length > 1 ? parts[1] : "", out var minor);
            if (major > 6000 || (major == 6000 && minor > 5))
            {
                return null;
            }

            var stream = major + "." + minor;
            foreach (var (listed, first) in UiSceneEditors)
            {
                if (listed == stream)
                {
                    return Compare(unityVersion, first) >= 0 ? null : first;
                }
            }

            // 6000.1 and 6000.2 never got it; 6000.3 LTS is the nearest stream that did.
            return major == 6000 ? "6000.3.8f1" : "2022.3.72f1";
        }

        /// <summary>
        /// Orders two Unity versions such as 6000.4.0b8 and 6000.4.2f1: the numbers, then alpha before beta before final
        /// and patch releases, then the build number.
        /// </summary>
        internal static int Compare(string a, string b)
        {
            var x = Parse(a);
            var y = Parse(b);
            for (var i = 0; i < x.Length; i++)
            {
                if (x[i] != y[i])
                {
                    return x[i].CompareTo(y[i]);
                }
            }

            return 0;
        }

        static int[] Parse(string version)
        {
            var result = new int[5];
            var parts = (version ?? "").Split('.');
            for (var i = 0; i < 2 && i < parts.Length; i++)
            {
                int.TryParse(parts[i], out result[i]);
            }

            var last = parts.Length > 2 ? parts[2] : "";
            var letter = last.IndexOfAny(new[] { 'a', 'b', 'f', 'p', 'x' });
            int.TryParse(letter < 0 ? last : last.Substring(0, letter), out result[2]);
            if (letter >= 0)
            {
                var kind = last[letter];
                result[3] = kind == 'a' || kind == 'x' ? 0 : kind == 'b' ? 1 : 2;
                int.TryParse(last.Substring(letter + 1), out result[4]);
            }
            else
            {
                result[3] = 2;
            }

            return result;
        }

        /// <summary>
        /// The minimum iOS version the build targets: Player Settings' value, or Unity's built-in one when it is empty
        /// or unreadable.
        /// </summary>
        internal static Version TargetIos(string targetOSVersionString, string unityVersion)
            => Version.TryParse((targetOSVersionString ?? "").Trim(), out var set) ? set : BuiltInMinimumIos(unityVersion);

        /// <summary>
        /// The problems that stop an iOS build, in the words the build failure shows; empty when there are none.
        /// </summary>
        /// <param name="targetOSVersionString">PlayerSettings.iOS.targetOSVersionString</param>
        /// <param name="unityVersion">Application.unityVersion</param>
        /// <param name="xcodeProjectType">
        /// Player Settings' Xcode project type (0 Objective-C, otherwise Swift), or <see langword="null"/> in editors
        /// without the setting
        /// </param>
        internal static List<string> Problems(string targetOSVersionString, string unityVersion, int? xcodeProjectType)
        {
            var problems = new List<string>();
            var update = UiSceneUpdate(unityVersion);
            if (update != null)
            {
                problems.Add($"Unity {unityVersion} generates an Xcode project without the UIScene life cycle, so an app built with Xcode 27, which ONE SDK needs, is refused at launch on iOS 27. Update the editor to {update} or later and build again.");
            }

            var target = TargetIos(targetOSVersionString, unityVersion);
            if (target < MinimumIos)
            {
                problems.Add($"ONE SDK needs iOS {MinimumIos.Major}.{MinimumIos.Minor} or later, but Player Settings > iOS > Other Settings > Target minimum iOS Version is {target.Major}.{target.Minor}. Raise it there and build again.");
            }

            if (xcodeProjectType.HasValue && xcodeProjectType.Value != 0)
            {
                problems.Add("ONE SDK supports only the Objective-C Xcode project. Switch Player Settings > iOS > Xcode Project Type back to Objective-C and build again.");
            }

            return problems;
        }
    }
}
