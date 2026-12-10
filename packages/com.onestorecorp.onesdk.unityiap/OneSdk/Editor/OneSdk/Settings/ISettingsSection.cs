using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// A module's own page under Project Settings > ONE store, listed while the module is enabled.
    /// </summary>
    /// <remarks>
    /// Modules provide one through <see cref="ModuleDescriptor.Section"/> when registering with
    /// <see cref="BuildRegistry"/>; a module without settings has none. <see cref="ModuleSettingsProvider"/> turns each
    /// into a page. Called only from the Unity main thread.
    /// </remarks>
    public interface ISettingsSection
    {
        /// <summary>
        /// Page name under ONE store in the Project Settings tree.
        /// </summary>
        string Title { get; }

        /// <summary>
        /// What the page is for, shown under its title. Required.
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Sort key of the page among the module pages; lower comes first.
        /// </summary>
        int Order { get; }

        /// <summary>
        /// Search keywords of the page.
        /// </summary>
        string[] Keywords { get; }

        /// <summary>
        /// Builds the page body with <see cref="OneStoreUI"/> parts. Called each time the page is opened.
        /// </summary>
        /// <remarks>
        /// The caller puts the result in the shared page frame (<see cref="OneStoreUI.CreatePage"/>) with
        /// <see cref="Title"/> and <see cref="Description"/>, so return only the sections.
        /// </remarks>
        VisualElement CreateContent();
    }
}
