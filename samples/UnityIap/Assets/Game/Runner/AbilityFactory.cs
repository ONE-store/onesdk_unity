using Sample.Game.Runner.Abilities;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Turns the abilities a character is defined with into the objects that run them.
    /// </summary>
    /// <remarks>
    /// Thread-safe; holds no state.
    /// </remarks>
    public static class AbilityFactory
    {
        /// <summary>
        /// Builds the object that runs one ability, or logs an error and returns <see langword="null"/> when the kind has no implementation yet.
        /// </summary>
        public static IRunnerAbility Create(AbilityKind kind)
        {
            switch (kind)
            {
                case AbilityKind.DoubleJump: return new DoubleJumpAbility();
                case AbilityKind.Glide: return GlideAbility.Full();
                case AbilityKind.ShortGlide: return GlideAbility.Short();
                case AbilityKind.Shield: return new ShieldAbility();
            }

            Debug.LogError("[Sample] " + kind + " has no implementation; the character will run without it.");
            return null;
        }

        /// <summary>
        /// Builds the set a character carries, skipping anything that has no implementation.
        /// </summary>
        public static IRunnerAbility[] CreateAll(AbilityKind[] kinds)
        {
            if (kinds == null || kinds.Length == 0)
            {
                return System.Array.Empty<IRunnerAbility>();
            }

            var built = new System.Collections.Generic.List<IRunnerAbility>(kinds.Length);
            for (int i = 0; i < kinds.Length; i++)
            {
                IRunnerAbility ability = Create(kinds[i]);
                if (ability != null)
                {
                    built.Add(ability);
                }
            }

            return built.ToArray();
        }
    }
}
