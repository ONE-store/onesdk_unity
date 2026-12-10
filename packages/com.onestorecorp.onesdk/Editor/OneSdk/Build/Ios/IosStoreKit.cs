using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// The StoreKit configuration file (<c>.storekit</c>) of <see cref="OneSdkSettings.StoreKitConfiguration"/>: which
    /// paths the settings page accepts, how the iOS simulator build names it in the Unity-iPhone scheme, and how it is
    /// checked against the Product Catalog.
    /// </summary>
    /// <remarks>
    /// Compiled for every build target, so that the settings page and the tests use it; only
    /// <see cref="IosXcodePostprocessor"/> writes Xcode files. Thread-safe; it keeps no state.
    /// </remarks>
    internal static class IosStoreKit
    {
        /// <summary>
        /// File extension of a StoreKit configuration file, without the dot.
        /// </summary>
        internal const string Extension = "storekit";

        /// <summary>
        /// The Unity-iPhone scheme inside the Xcode project folder Unity writes.
        /// </summary>
        internal static readonly string SchemePath = Path.Combine("Unity-iPhone.xcodeproj", "xcshareddata", "xcschemes", "Unity-iPhone.xcscheme");

        static readonly Regex ExistingReference = new Regex("<StoreKitConfigurationFileReference\\s+identifier\\s*=\\s*\"([^\"]*)\"");

        /// <summary>
        /// The path of <paramref name="file"/> relative to <paramref name="projectRoot"/>, as the settings asset keeps it.
        /// </summary>
        /// <param name="projectRoot">the folder that holds Assets</param>
        /// <param name="file">the chosen file, absolute or relative to the working folder</param>
        /// <returns>
        /// the relative path with forward slashes, or <see langword="null"/> when the file is not a <c>.storekit</c> file
        /// inside the project folder
        /// </returns>
        internal static string ProjectPath(string projectRoot, string file)
        {
            if (string.IsNullOrWhiteSpace(projectRoot) || string.IsNullOrWhiteSpace(file))
            {
                return null;
            }

            var root = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var full = Path.GetFullPath(file);
            var inside = full.StartsWith(root, StringComparison.Ordinal);
            var storeKit = string.Equals(Path.GetExtension(full), "." + Extension, StringComparison.OrdinalIgnoreCase);
            return inside && storeKit ? full.Substring(root.Length).Replace(Path.DirectorySeparatorChar, '/') : null;
        }

        /// <summary>
        /// <paramref name="scheme"/> with <paramref name="fileName"/> as the StoreKit configuration of its launch action,
        /// the way Xcode's scheme editor records it. The path is relative to the workspace inside the xcodeproj folder,
        /// hence two levels up; with one level Xcode silently runs against the App Store sandbox.
        /// </summary>
        /// <param name="scheme">the scheme XML</param>
        /// <param name="fileName">the file name next to the Xcode project</param>
        /// <returns>
        /// the changed scheme; the same text when it already names the file; <see langword="null"/> when the scheme has
        /// no launch action
        /// </returns>
        internal static string WithConfiguration(string scheme, string fileName)
        {
            var identifier = "../../" + fileName;
            var existing = ExistingReference.Match(scheme);
            if (existing.Success)
            {
                var value = existing.Groups[1];
                return scheme.Substring(0, value.Index) + identifier + scheme.Substring(value.Index + value.Length);
            }

            var end = scheme.IndexOf("</LaunchAction>", StringComparison.Ordinal);
            if (end < 0)
            {
                return null;
            }

            var lineStart = scheme.LastIndexOf('\n', end) + 1;
            var reference = "      <StoreKitConfigurationFileReference\n" +
                            "         identifier = \"" + identifier + "\">\n" +
                            "      </StoreKitConfigurationFileReference>\n";
            return scheme.Insert(lineStart, reference);
        }

        /// <summary>
        /// The product ids of a StoreKit configuration file and the type Xcode gives each: Consumable, NonConsumable,
        /// RecurringSubscription or NonRenewingSubscription.
        /// </summary>
        /// <param name="json">the file's text</param>
        /// <returns>
        /// product id to type, from the products, the subscription groups and the non-renewing subscriptions
        /// </returns>
        /// <exception cref="FormatException">The text is not a StoreKit configuration file.</exception>
        internal static Dictionary<string, string> Products(string json)
        {
            FileJson file;
            try
            {
                file = JsonUtility.FromJson<FileJson>(json);
            }
            catch (ArgumentException e)
            {
                throw new FormatException(e.Message, e);
            }

            if (file == null || file.version == null || file.version.major <= 0)
            {
                throw new FormatException("it has no StoreKit configuration version");
            }

            var products = new Dictionary<string, string>(StringComparer.Ordinal);
            void Add(List<ProductJson> list)
            {
                foreach (var product in list ?? new List<ProductJson>())
                {
                    if (!string.IsNullOrWhiteSpace(product?.productID))
                    {
                        products[product.productID.Trim()] = product.type ?? string.Empty;
                    }
                }
            }

            Add(file.products);
            Add(file.nonRenewingSubscriptions);
            foreach (var group in file.subscriptionGroups ?? new List<GroupJson>())
            {
                Add(group?.subscriptions);
            }

            return products;
        }

        /// <summary>
        /// Checks the file of <see cref="OneSdkSettings.StoreKitConfiguration"/> against the Product Catalog: an error when
        /// the file is missing or unreadable, a warning for each Apple App Store product the file lacks or types
        /// differently. Monthly products are left out, because the Apple App Store does not sell them.
        /// </summary>
        /// <param name="projectRoot">the folder that holds Assets</param>
        /// <param name="path">the setting's value; blank means no file and no findings</param>
        /// <param name="catalog">the Product Catalog's products, or null when there is no catalog</param>
        /// <returns>
        /// The findings; empty when the file matches or no file is set.
        /// </returns>
        internal static List<BuildValidator.Finding> Check(string projectRoot, string path, IReadOnlyList<OneSdkProduct> catalog)
        {
            var findings = new List<BuildValidator.Finding>();
            if (string.IsNullOrWhiteSpace(path))
            {
                return findings;
            }

            var full = Path.Combine(projectRoot, path);
            if (!File.Exists(full))
            {
                findings.Add(BuildValidator.Finding.Error(
                    $"The StoreKit configuration {path} does not exist. Choose it again, or clear it, on Project Settings > ONE store > In-App Purchasing."));
                return findings;
            }

            Dictionary<string, string> products;
            try
            {
                products = Products(File.ReadAllText(full));
            }
            catch (FormatException e)
            {
                findings.Add(BuildValidator.Finding.Error(
                    $"The StoreKit configuration {path} cannot be read ({e.Message}). Save it again from Xcode."));
                return findings;
            }

            foreach (var product in catalog ?? new List<OneSdkProduct>())
            {
                if (product == null || !product.IsSoldIn(ProductStore.AppleAppStore))
                {
                    continue;
                }

                var id = product.StoreIdFor(ProductStore.AppleAppStore);
                var expected = TypeOf(product.kind);
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                if (!products.TryGetValue(id, out var type))
                {
                    findings.Add(BuildValidator.Finding.Warning(
                        $"{id} is in the Product Catalog but not in the StoreKit configuration {path}, so the simulator does not find it."));
                }
                else if (type != expected)
                {
                    findings.Add(BuildValidator.Finding.Warning(
                        $"{id} is {product.kind} in the Product Catalog but {type} in the StoreKit configuration {path}. Make them the same kind."));
                }
            }

            return findings;
        }

        /// <summary>
        /// The StoreKit configuration type of a catalog kind.
        /// </summary>
        static string TypeOf(ProductKind kind)
        {
            switch (kind)
            {
                case ProductKind.Consumable:
                    return "Consumable";
                case ProductKind.NonConsumable:
                    return "NonConsumable";
                default:
                    return "RecurringSubscription";
            }
        }

        [Serializable]
        sealed class FileJson
        {
            public List<ProductJson> products;
            public List<ProductJson> nonRenewingSubscriptions;
            public List<GroupJson> subscriptionGroups;
            public VersionJson version;
        }

        [Serializable]
        sealed class VersionJson
        {
            public int major;
        }

        [Serializable]
        sealed class GroupJson
        {
            public List<ProductJson> subscriptions;
        }

        [Serializable]
        sealed class ProductJson
        {
            public string productID;
            public string type;
        }
    }
}
