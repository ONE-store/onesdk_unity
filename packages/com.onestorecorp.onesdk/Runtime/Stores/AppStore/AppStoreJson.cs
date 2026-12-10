using System;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Apple App Store values the iOS bridge sends that the shared <see cref="IosJson"/> does not cover.
    /// </summary>
    /// <remarks>
    /// Compiled for every platform so that tests run it in the editor. Thread-safe; it keeps no state.
    /// </remarks>
    internal static class AppStoreJson
    {
#pragma warning disable 0649 // Filled by JsonUtility.
        [Serializable]
        sealed class StorefrontDto
        {
            public bool known;
            public string countryCode;
            public string storefrontId;
        }
#pragma warning restore 0649

        /// <summary>
        /// The storefront answer; <see langword="null"/> when the App Store does not know it or the JSON cannot be read.
        /// </summary>
        internal static AppStoreStorefront ToStorefront(string json)
        {
            try
            {
                var dto = JsonUtility.FromJson<StorefrontDto>(json);
                return dto == null || !dto.known
                    ? null
                    : new AppStoreStorefront { CountryCode = dto.countryCode ?? "", StorefrontId = dto.storefrontId ?? "" };
            }
            catch (ArgumentException e)
            {
                OneSdkLogger.Warning("[OneSdk] Unreadable iOS storefront: {0}", e.Message);
                return null;
            }
        }
    }
}
