using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine.Purchasing;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Editor
{
    /// <summary>
    /// Reads and writes the Unity IAP Catalog (Assets/Resources/IAPProductCatalog.json) and resolves the ONE store ID of
    /// its items.
    /// </summary>
    /// <remarks>
    /// The Unity catalog keys store-specific IDs by a free-form store name, so a "OneStore" entry is resolved by
    /// CatalogProvider and Codeless IAP without code changes. Unity's IAP Catalog window does not show a OneStore column;
    /// ONE store Overrides on the In-App Purchasing page edits it. Not thread-safe; called only from the Unity main thread.
    /// </remarks>
    internal static class CatalogSync
    {
        /// <summary>
        /// The ONE store product ID of a catalog item, falling back to the common ID.
        /// </summary>
        public static string ResolveOneStoreId(ProductCatalogItem item)
        {
            var storeId = item.GetStoreID(OneStorePurchasing.StoreName);
            return string.IsNullOrWhiteSpace(storeId) ? item.id?.Trim() : storeId.Trim();
        }

        // ---------------------------------------------------------------- File IO (editor only)

        /// <summary>
        /// Reads the Unity IAP Catalog without logging. A missing file is an empty catalog.
        /// </summary>
        /// <param name="error">why the file could not be read, or null</param>
        /// <returns>
        /// The catalog; empty when the file does not exist; null when the file exists but cannot be parsed (a merge
        /// conflict left in it, a format this version does not read).
        /// </returns>
        public static ProductCatalog ReadUnityCatalog(out string error)
        {
            error = null;
            if (!File.Exists(ProductCatalog.kCatalogPath))
            {
                return new ProductCatalog();
            }

            try
            {
                var parsed = ProductCatalog.Deserialize(File.ReadAllText(ProductCatalog.kCatalogPath));
                if (parsed != null)
                {
                    return parsed;
                }

                error = "it is not a valid catalog";
            }
            catch (Exception e)
            {
                error = e.Message;
            }

            return null;
        }

        /// <summary>
        /// Reads the Unity IAP Catalog before changing it. A file that cannot be parsed returns false and logs why: read
        /// as empty, saving would overwrite it and drop every product and store ID in it.
        /// </summary>
        public static bool TryLoadUnityCatalog(out ProductCatalog catalog)
        {
            catalog = ReadUnityCatalog(out var error);
            if (catalog != null)
            {
                return true;
            }

            catalog = new ProductCatalog();
            UnityEngine.Debug.LogError($"[ONE SDK] Could not read {ProductCatalog.kCatalogPath} ({error}). Nothing was changed; fix the file and try again.");
            return false;
        }

        /// <summary>
        /// Whether the Unity IAP Catalog file exists.
        /// </summary>
        public static bool UnityCatalogExists() => File.Exists(ProductCatalog.kCatalogPath);

        /// <summary>
        /// Writes the catalog file and imports it so the IAP Catalog window and CatalogProvider see the change.
        /// </summary>
        public static void SaveUnityCatalog(ProductCatalog catalog)
        {
            var directory = Path.GetDirectoryName(ProductCatalog.kCatalogPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(ProductCatalog.kCatalogPath, ProductCatalog.Serialize(catalog));
            AssetDatabase.ImportAsset(ProductCatalog.kCatalogPath);
        }
    }
}
