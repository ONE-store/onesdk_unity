using System.Linq;
using UnityEditor;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Project Settings > ONE store > (module): the own page of an enabled module that has settings, e.g. In-App
    /// Purchasing's options and products.
    /// </summary>
    /// <remarks>
    /// Listed only while the module is switched on; the ONE store page asks the window to list the pages again when a
    /// switch changes. Built with UI Toolkit. Not thread-safe; Unity calls it only from the main thread.
    /// </remarks>
    sealed class ModuleSettingsProvider : SettingsProvider
    {
        readonly ISettingsSection _section;

        ModuleSettingsProvider(ISettingsSection section)
            : base(OneStoreSettingsProvider.SettingsPath + "/" + section.Title, SettingsScope.Project, section.Keywords)
        {
            _section = section;
        }

        /// <summary>
        /// One page per enabled module that has an <see cref="ISettingsSection"/>, in the sections' order. Unity calls
        /// this when it builds the Project Settings tree and again after SettingsService.NotifySettingsProviderChanged.
        /// </summary>
        [SettingsProviderGroup]
        public static SettingsProvider[] CreateForEnabledModules()
            => BuildRegistry.EnabledModules(SettingsAssets.FindCore())
                .Where(m => m.Section != null)
                .OrderBy(m => m.Section.Order)
                .Select(m => (SettingsProvider)new ModuleSettingsProvider(m.Section))
                .ToArray();

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            var page = OneStoreUI.CreatePage(_section.Title, _section.Description);
            page.Add(_section.CreateContent());
            rootElement.Add(page);
        }
    }
}
