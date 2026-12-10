namespace Sample.Game.Runner
{
    /// <summary>
    /// What the character is doing at the instant an ability is asked about it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Passed by value rather than handing abilities the motor itself. An ability that could reach into
    /// the motor would be able to change it from anywhere in the step, and the order those changes landed
    /// in would decide what the character did.
    /// </para>
    /// <para>
    /// Immutable, so thread-safe.
    /// </para>
    /// </remarks>
    public readonly struct MotorState
    {
        public readonly bool IsGrounded;
        public readonly bool JumpHeld;
        public readonly float VerticalSpeed;
        public readonly float TimeSinceJumped;

        public MotorState(bool isGrounded, bool jumpHeld, float verticalSpeed, float timeSinceJumped)
        {
            IsGrounded = isGrounded;
            JumpHeld = jumpHeld;
            VerticalSpeed = verticalSpeed;
            TimeSinceJumped = timeSinceJumped;
        }
    }
}
