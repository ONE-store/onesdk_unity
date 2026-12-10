namespace Sample.Game.Runner.Abilities
{
    /// <summary>
    /// One more jump, taken in mid-air.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first thing in the shop, and the reason the plain character does not have it. What it buys is
    /// not distance - every gap on the main route is crossed with one jump - but reach: the coins hung
    /// off the safe line are placed where only a second jump gets to them.
    /// </para>
    /// <para>
    /// Thread-safe; holds no state.
    /// </para>
    /// </remarks>
    public sealed class DoubleJumpAbility : IRunnerAbility
    {
        public void BeginRun()
        {
        }

        public int ExtraAirJumps => 1;

        public float FallGravityScale(MotorState state) => 1f;

        public bool TryPreventDeath() => false;
    }
}
