using System.Xml;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Writes the ONE store meta-data into the generated gradle project's AndroidManifest.xml.
    /// </summary>
    /// <remarks>
    /// The &lt;queries&gt; the store needs come from the ONE SDK libraries' own manifests through the manifest merger.
    /// Pure XML transformation, covered by EditMode tests. Not thread-safe for the same document.
    /// </remarks>
    public static class AndroidManifestPatcher
    {
        /// <summary>
        /// XML namespace of the <c>android:</c> attributes.
        /// </summary>
        public const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

        /// <summary>
        /// Meta-data that points the ONE store SDK at a test store; written only for Development Builds.
        /// </summary>
        public const string DevOptionName = "onestore:dev_option";

        /// <summary>
        /// Writes the dev_option meta-data into &lt;application&gt; when devOptionValue is non-null or removes it when
        /// null. Returns true when the document changed.
        /// </summary>
        public static bool Patch(XmlDocument doc, string devOptionValue) => SetDevOption(doc, devOptionValue);

        /// <summary>
        /// String form of <see cref="Patch(XmlDocument, string)"/>; returns the patched manifest XML.
        /// </summary>
        public static string Patch(string manifestXml, string devOptionValue)
        {
            var doc = new XmlDocument();
            doc.LoadXml(manifestXml);
            Patch(doc, devOptionValue);
            return doc.OuterXml;
        }

        /// <summary>
        /// Writes the dev_option meta-data, or removes it when <paramref name="devOptionValue"/> is null or empty.
        /// Returns true when the document changed.
        /// </summary>
        public static bool SetDevOption(XmlDocument doc, string devOptionValue)
            => SetMetaData(doc, DevOptionName, devOptionValue);

        /// <summary>
        /// Adds, updates or (on an empty value) removes one meta-data of &lt;application&gt;. Returns true when the
        /// document changed.
        /// </summary>
        public static bool SetMetaData(XmlDocument doc, string name, string value)
        {
            var application = doc.DocumentElement?.SelectSingleNode("application") as XmlElement;
            if (application == null)
            {
                return false;
            }

            var existing = FindMetaData(application, name);
            if (string.IsNullOrEmpty(value))
            {
                if (existing == null)
                {
                    return false;
                }

                application.RemoveChild(existing);
                return true;
            }

            if (existing == null)
            {
                application.AppendChild(CreateAndroidElement(doc, "meta-data", "name", name, "value", value));
                return true;
            }

            if (existing.GetAttribute("value", AndroidNamespace) == value)
            {
                return false;
            }

            existing.SetAttribute("value", AndroidNamespace, value);
            return true;
        }

        /// <summary>
        /// The dev_option meta-data value, or null.
        /// </summary>
        public static string GetDevOption(XmlDocument doc) => GetMetaData(doc, DevOptionName);

        /// <summary>
        /// The value of one meta-data of &lt;application&gt;, or null.
        /// </summary>
        public static string GetMetaData(XmlDocument doc, string name)
        {
            var application = doc.DocumentElement?.SelectSingleNode("application") as XmlElement;
            if (application == null)
            {
                return null;
            }

            var meta = FindMetaData(application, name);
            return meta?.GetAttribute("value", AndroidNamespace);
        }

        /// <summary>
        /// One meta-data directly under &lt;application&gt;, or null. Only direct children count: a meta-data of an
        /// &lt;activity&gt; belongs to that activity, and RemoveChild would throw on it.
        /// </summary>
        static XmlElement FindMetaData(XmlElement application, string name)
        {
            foreach (XmlNode child in application.ChildNodes)
            {
                if (child is XmlElement meta && meta.Name == "meta-data"
                    && meta.GetAttribute("name", AndroidNamespace) == name)
                {
                    return meta;
                }
            }

            return null;
        }

        static XmlElement CreateAndroidElement(XmlDocument doc, string name, params string[] attributePairs)
        {
            var element = doc.CreateElement(name);
            for (var i = 0; i + 1 < attributePairs.Length; i += 2)
            {
                var attribute = doc.CreateAttribute("android", attributePairs[i], AndroidNamespace);
                attribute.Value = attributePairs[i + 1];
                element.Attributes.Append(attribute);
            }

            return element;
        }
    }
}
