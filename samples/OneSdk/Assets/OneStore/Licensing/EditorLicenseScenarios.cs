#if UNITY_EDITOR && !ONESDK_STORE_GOOGLEPLAY
using OneStoreCorp.Sdk.Purchase;

namespace Sample.OneStore.Licensing
{
    /// <summary>
    /// Editor-only picker for how the next license check ends. The answer itself comes from ONE SDK's
    /// <see cref="EditorStore"/>, which stands in for the App License Checker in the editor; this only remembers the
    /// license screen's choice and arms it before each check.
    /// </summary>
    /// <remarks>
    /// An <see cref="EditorStore.Next(EditorScenario, EditorScreen)"/> scenario ends one request, so the choice is armed
    /// again before every check. Not thread-safe; used from the Unity main thread only.
    /// </remarks>
    public static class EditorLicenseScenarios
    {
        readonly struct Choice
        {
            public Choice(string name, EditorScenario? scenario, EditorScreen screen = EditorScreen.Succeed)
            {
                Name = name;
                Scenario = scenario;
                Screen = screen;
            }

            public string Name { get; }
            public EditorScenario? Scenario { get; }
            public EditorScreen Screen { get; }
        }

        static readonly Choice[] Choices =
        {
            new Choice("Licensed", null),
            new Choice("NotLicensed", EditorScenario.NotLicensed),
            new Choice("NeedLogin -> sign in", EditorScenario.NeedLogin, EditorScreen.Succeed),
            new Choice("NeedLogin -> cancel", EditorScenario.NeedLogin, EditorScreen.Cancel),
            new Choice("NeedUpdate", EditorScenario.NeedUpdate),
            new Choice("LicenseFails", EditorScenario.LicenseFails),
        };

        static int _index;

        /// <summary>
        /// The name of the chosen outcome, for the screen's label.
        /// </summary>
        public static string Current => Choices[_index].Name;

        /// <summary>
        /// Moves to the next outcome, wrapping around.
        /// </summary>
        public static void Next() => _index = (_index + 1) % Choices.Length;

        /// <summary>
        /// Makes the next license check end as <see cref="Current"/>.
        /// </summary>
        public static void Arm()
        {
            var choice = Choices[_index];
            if (choice.Scenario is EditorScenario scenario)
            {
                EditorStore.Next(scenario, choice.Screen);
            }
        }
    }
}
#endif
