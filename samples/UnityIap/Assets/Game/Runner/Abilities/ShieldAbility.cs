namespace Sample.Game.Runner.Abilities
{
    /// <summary>
    /// Takes one death per run and gives nothing back afterwards.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Once per run rather than once per life, so that reviving does not hand it back. It covers a fall
    /// as readily as a spike: the two mistakes a runner makes are running into something and running off
    /// something, and an ability that only forgave one of them would be read as broken.
    /// </para>
    /// <para>
    /// Not thread-safe; called on the Unity main thread.
    /// </para>
    /// </remarks>
    public sealed class ShieldAbility : IRunnerAbility
    {
        bool spent;

        /// <summary>
        /// Whether the shield is still there, for the visual that shows it.
        /// </summary>
        public bool Intact => !spent;

        public void BeginRun()
        {
            spent = false;
        }

        public int ExtraAirJumps => 0;

        public float FallGravityScale(MotorState state) => 1f;

        public bool TryPreventDeath()
        {
            if (spent)
            {
                return false;
            }

            spent = true;
            return true;
        }
    }
}
