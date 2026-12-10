using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Holds which place the run is in and hands out what that place changes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// One owner, read by several. The alternative - each of the background, the streamer, the motor and
    /// the run director working out the current place for itself - means four answers that agree only as
    /// long as nobody edits one of them, and the frame where they disagree is the frame a place changes.
    /// </para>
    /// <para>
    /// The boundary with its neighbours is worth stating, because there are now three directors.
    /// <see cref="RunDirector"/> owns distance and speed. This owns which place that distance is in and what
    /// the air there is like. <see cref="BackgroundDirector"/> owns what any of that looks like.
    /// </para>
    /// <para>
    /// The answer is worked out when it is first asked for in a frame, not in Update. Four components
    /// read it and Unity does not promise what order they run in, so an Update here means some of them
    /// get this frame's place and the rest get last frame's - for one frame, every time the run crosses
    /// into somewhere new. That frame is the one where the level is drawn from one place and painted
    /// from another.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class StageDirector : MonoBehaviour
    {
        [SerializeField] RunDirector run;
        [SerializeField] StageCycle cycle;

        /// <summary>
        /// The order of places, for anything that has to know them all in advance.
        /// </summary>
        public StageCycle Cycle => cycle;

        StageDefinition from;
        StageDefinition to;
        float blend;
        StageEnvironment air;
        int sampledFrame = -1;

        /// <summary>
        /// The place the run is in, or the one it is leaving during a handover.
        /// </summary>
        public StageDefinition From
        {
            get { Freshen(); return from; }
        }

        /// <summary>
        /// The place the run is heading into.
        /// </summary>
        public StageDefinition To
        {
            get { Freshen(); return to; }
        }

        /// <summary>
        /// Zero for most of a place, climbing to one as it hands over.
        /// </summary>
        public float Blend
        {
            get { Freshen(); return blend; }
        }

        /// <summary>
        /// The place whose ground, chunks and speed are in force. Discrete rather than blended: a chunk
        /// is made of one material and drawn from one catalog, so a half-and-half answer means nothing.
        /// </summary>
        public StageDefinition Current => Blend < 0.5f ? From : To;

        /// <summary>
        /// The air right now, blended across a handover.
        /// </summary>
        public StageEnvironment Air
        {
            get { Freshen(); return air; }
        }

        void Awake()
        {
            // So that nothing which reads this during its own Awake sees an empty stage.
            Sample();
        }

        /// <summary>
        /// Works the place out once per frame, whoever asks first.
        /// </summary>
        void Freshen()
        {
            if (sampledFrame == Time.frameCount)
            {
                return;
            }

            Sample();
        }

        void Sample()
        {
            if (cycle == null || cycle.Count == 0)
            {
                return;
            }

            sampledFrame = Time.frameCount;

            cycle.Evaluate(run.DistanceMetres, out StageDefinition leaving, out StageDefinition arriving,
                out float handover);

            from = leaving;
            to = arriving;
            blend = handover;
            air = StageEnvironment.Blend(leaving.Environment, arriving.Environment, handover);
        }
    }
}
