namespace Sample.Game.Runner
{
    /// <summary>
    /// Something a character can do that the plain one cannot.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Three hooks, because everything the lineup asks for changes one of exactly three things: how many
    /// times the character may leave the ground, how fast it falls, and whether a death counts. An
    /// ability that needed a fourth would be a sign that it is really a different game mode.
    /// </para>
    /// <para>
    /// None of them may change how fast the character moves forward or how high a single jump goes. Every
    /// gap in the library is measured against those two numbers, and an ability that moved them would
    /// quietly invalidate the whole level.
    /// </para>
    /// <para>
    /// Implementations are not thread-safe; <see cref="PlayerMotor"/> and the hazard sensor call them on the Unity main thread.
    /// </para>
    /// </remarks>
    public interface IRunnerAbility
    {
        /// <summary>
        /// Clears anything held from the last run. Called when a run starts, not when it resumes.
        /// </summary>
        void BeginRun();

        /// <summary>
        /// Extra jumps allowed after leaving the ground. Added to whatever the tuning allows.
        /// </summary>
        int ExtraAirJumps { get; }

        /// <summary>
        /// Multiplies the gravity pulling the character down. One leaves it alone; under one is a glide.
        /// </summary>
        /// <param name="state">what the character is doing this physics step</param>
        /// <returns>
        /// The gravity scale this ability wants for the step.
        /// </returns>
        float FallGravityScale(MotorState state);

        /// <summary>
        /// Offered a death. Returning true swallows it and spends whatever made that possible.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if the death is prevented.
        /// </returns>
        bool TryPreventDeath();
    }
}
