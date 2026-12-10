using System;
using System.Collections.Generic;
using System.Linq;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// The languages a product description can be written in, for the language drop-downs of the Product Catalog window
    /// and for reading Unity IAP's <c>IAPProductCatalog.json</c>.
    /// </summary>
    /// <remarks>
    /// The same languages, codes and order as Unity IAP's <c>TranslationLocale</c>, so a Unity IAP catalog imports
    /// without loss: Unity writes the language as its index in that list. Pure data; covered by EditMode tests.
    /// </remarks>
    static class ProductLocales
    {
        /// <summary>
        /// One language: its code as saved in the catalog, its English name, and whether Google Play Console accepts
        /// it.
        /// </summary>
        internal readonly struct Locale
        {
            public readonly string Code;
            public readonly string Name;
            public readonly bool OnGooglePlay;

            public Locale(string code, string name, bool onGooglePlay)
            {
                Code = code;
                Name = name;
                OnGooglePlay = onGooglePlay;
            }

            /// <summary>
            /// The name shown in drop-downs, with the code so that languages of the same name can be told apart.
            /// </summary>
            public string DisplayName => Name + " · " + Code;
        }

        /// <summary>
        /// Code of the default language of a new product.
        /// </summary>
        public const string DefaultCode = "en-US";

        /// <summary>
        /// Every language, in Unity IAP's <c>TranslationLocale</c> order.
        /// </summary>
        internal static readonly IReadOnlyList<Locale> All = new[]
        {
            new Locale("af-ZA", "Afrikaans", true),
            new Locale("sq-SQ", "Albanian", true),
            new Locale("am-ET", "Amharic", true),
            new Locale("ar-AE", "Arabic", true),
            new Locale("hy-AM", "Armenian", true),
            new Locale("az-AZ", "Azerbaijani", true),
            new Locale("bn-BD", "Bangla", true),
            new Locale("eu-ES", "Basque", true),
            new Locale("be-BY", "Belarusian", true),
            new Locale("bg-BG", "Bulgarian", true),
            new Locale("my-MM", "Burmese", true),
            new Locale("ca-CA", "Catalan", true),
            new Locale("zh-HK", "Chinese (Hong Kong)", true),
            new Locale("zh-CN", "Chinese (Simplified)", true),
            new Locale("zh-TW", "Chinese (Traditional)", true),
            new Locale("hr-HR", "Croatian", true),
            new Locale("cs-CZ", "Czech", true),
            new Locale("da-DK", "Danish", true),
            new Locale("nl-NL", "Dutch", true),
            new Locale("en-AU", "English (Australia)", true),
            new Locale("en-CA", "English (Canada)", true),
            new Locale("en-US", "English (United States)", true),
            new Locale("en-GB", "English (United Kingdom)", true),
            new Locale("en-IN", "English", true),
            new Locale("en-SG", "English", true),
            new Locale("en-ZA", "English", true),
            new Locale("et-EE", "Estonian", true),
            new Locale("fil-FIL", "Filipino", true),
            new Locale("fi-FI", "Finnish", true),
            new Locale("fr-CA", "French (Canada)", true),
            new Locale("fr-FR", "French (France)", true),
            new Locale("gl-ES", "Galician", true),
            new Locale("ka-GE", "Georgian", true),
            new Locale("de-DE", "German", true),
            new Locale("el-GR", "Greek", true),
            new Locale("gu-IN", "Gujarati", true),
            new Locale("iw-IL", "Hebrew", true),
            new Locale("hi-IN", "Hindi", true),
            new Locale("hu-HU", "Hungarian", true),
            new Locale("is-IS", "Icelandic", true),
            new Locale("id-ID", "Indonesian", true),
            new Locale("it-IT", "Italian", true),
            new Locale("ja-JP", "Japanese", true),
            new Locale("kn-IN", "Kannada", true),
            new Locale("kk-KZ", "Kazakh", true),
            new Locale("km-KH", "Khmer", true),
            new Locale("ko-KR", "Korean", true),
            new Locale("ky-KG", "Kyrgyz", true),
            new Locale("lo-LA", "Lao", true),
            new Locale("lv-LV", "Latvian", true),
            new Locale("lt-LT", "Lithuanian", true),
            new Locale("mk-MK", "Macedonian", true),
            new Locale("ms-MY", "Malay (Malaysia)", true),
            new Locale("ms-MS", "Malay", true),
            new Locale("ml-IN", "Malayalam", true),
            new Locale("mr-IN", "Marathi", true),
            new Locale("mn-MN", "Mongolian", true),
            new Locale("ne-NP", "Nepali", true),
            new Locale("no-NO", "Norwegian", true),
            new Locale("fa-FA", "Persian", true),
            new Locale("fa-AE", "Persian", true),
            new Locale("fa-AF", "Persian", true),
            new Locale("fa-IR", "Persian", true),
            new Locale("pl-PL", "Polish", true),
            new Locale("pt-BR", "Portuguese (Brazil)", true),
            new Locale("pt-PT", "Portuguese (Portugal)", true),
            new Locale("pa-IN", "Punjabi", true),
            new Locale("ro-RO", "Romanian", true),
            new Locale("rm-CH", "Romansh", true),
            new Locale("ru-RU", "Russian", true),
            new Locale("sr-RS", "Serbian", true),
            new Locale("si-LK", "Sinhala", true),
            new Locale("sk-SK", "Slovak", true),
            new Locale("sl-SI", "Slovenian", true),
            new Locale("es-419", "Spanish (Latin America)", true),
            new Locale("es-ES", "Spanish (Spain)", true),
            new Locale("es-MX", "Spanish (Mexico)", false),
            new Locale("es-US", "Spanish (United States)", true),
            new Locale("sw-KE", "Swahili", true),
            new Locale("sv-SE", "Swedish", true),
            new Locale("ta-IN", "Tamil", true),
            new Locale("te-IN", "Telugu", true),
            new Locale("th-TH", "Thai", true),
            new Locale("tr-TR", "Turkish", true),
            new Locale("uk-UA", "Ukrainian", true),
            new Locale("ur-UZ", "Urdu", true),
            new Locale("vi-VN", "Vietnamese", true),
            new Locale("zu-ZA", "Zulu", true),
        };

        /// <summary>
        /// The code of Unity IAP's <c>TranslationLocale</c> value <paramref name="index"/>, or <see langword="null"/>
        /// when the index is outside the list.
        /// </summary>
        internal static string FromUnityIndex(int index) => index >= 0 && index < All.Count ? All[index].Code : null;

        /// <summary>
        /// The language whose code is <paramref name="code"/>, ignoring case and <c>_</c> for <c>-</c>; a code that is
        /// not in the list is kept as it is, so a hand-written code still shows.
        /// </summary>
        internal static Locale Find(string code)
        {
            var wanted = OneSdkProduct.Normalize(code);
            foreach (var locale in All)
            {
                if (OneSdkProduct.Normalize(locale.Code) == wanted)
                {
                    return locale;
                }
            }

            return new Locale(code ?? string.Empty, code ?? string.Empty, false);
        }

        /// <summary>
        /// The first language of the list that <paramref name="used"/> does not have yet, like Unity IAP's
        /// <c>NextAvailableLocale</c>; <see langword="null"/> when every language is used.
        /// </summary>
        internal static string NextUnused(IEnumerable<string> used)
        {
            var taken = new HashSet<string>((used ?? Enumerable.Empty<string>()).Select(OneSdkProduct.Normalize), StringComparer.Ordinal);
            foreach (var locale in All)
            {
                if (!taken.Contains(OneSdkProduct.Normalize(locale.Code)))
                {
                    return locale.Code;
                }
            }

            return null;
        }
    }
}
