using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Frames the run: follows the character horizontally, holds a fixed height, and keeps the same
    /// amount of the world on screen whatever shape the device is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The framing is described in terms of what the game needs - how much of the world is visible, where
    /// the character sits, where the ground sits - rather than in raw camera units. A fixed offset in units
    /// pushed the character off the side of the screen entirely on a 20:9 handset.
    /// </para>
    /// <para>
    /// The height is what the framing is measured from, not the width. In landscape the height is the
    /// binding constraint: a double jump reaches 6.4 units and the character is 1.92 tall, so 8.32 units
    /// of world above the ground have to be on screen or the top of the jump cannot be read. The width
    /// then falls out of the device's shape, and it is always generous - 20 units on 16:9, nearly 27 on
    /// 21:9. Holding the width instead, which is what this did while the game was portrait, collapses the
    /// view to under four units tall the moment the screen is turned.
    /// </para>
    /// <para>
    /// A width floor still exists, for a screen close to square. On a 4:3 tablet the height alone would
    /// leave only 15 units of track visible, and every number in the level - gap widths, obstacle spacing,
    /// how much warning a hazard gives - is judged against the narrowest view the game may be played on.
    /// </para>
    /// <para>
    /// The camera deliberately ignores vertical motion. A camera that chases a jump makes the jump itself
    /// hard to read, because the ground stops being a fixed reference on screen.
    /// </para>
    /// <para>
    /// The shake draws from a generator of its own rather than the global one. It used to share it with
    /// the chunk streamer, and because a shake is measured in real seconds it ran for however many frames
    /// the machine happened to fit into them - so the number of draws it took varied, every draw after it
    /// shifted, and the level the streamer built came out different. A run on a fixed seed stopped being
    /// the same run, which is the one thing the automated play tests rely on. Nothing cosmetic should be
    /// able to change the level.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;

        [Tooltip("How much of the world is visible up the screen, in world units. This has to clear the " +
                 "top of a double jump, which is 8.32 units above the ground once the character's own " +
                 "height is counted.")]
        [SerializeField, Min(2f)] float visibleHeight = 11.5f;

        [Tooltip("The least track the game will show across the screen, in world units. Only a screen " +
                 "close to square ever needs it; everything wider than 16:10 already shows more.")]
        [SerializeField, Min(2f)] float minVisibleWidth = 18f;

        [Tooltip("Where the character sits across the screen, from the left edge. Landscape shows far " +
                 "more of what is ahead, so the character sits further left than it did in portrait.")]
        [SerializeField, Range(0.1f, 0.5f)] float characterScreenFraction = 0.28f;

        [Tooltip("Where the ground sits up the screen, from the bottom.")]
        [SerializeField, Range(0.1f, 0.6f)] float groundScreenFraction = 0.2f;

        [Tooltip("World height of the ground the framing is measured against.")]
        [SerializeField] float groundHeight;

        [Tooltip("Seconds the camera needs to close most of the gap to the target. Zero locks it to the target.")]
        [SerializeField, Min(0f)] float smoothTime = 0.12f;

        /// <summary>
        /// World height the framing asks for, before the width floor is considered.
        /// </summary>
        public float VisibleHeight => visibleHeight;

        /// <summary>
        /// Least world width the framing guarantees, whatever the shape of the screen.
        /// </summary>
        public float MinVisibleWidth => minVisibleWidth;

        /// <summary>
        /// Where the character sits across the screen, from the left edge.
        /// </summary>
        public float CharacterScreenFraction => characterScreenFraction;

        /// <summary>
        /// Where the ground sits up the screen, from the bottom.
        /// </summary>
        public float GroundScreenFraction => groundScreenFraction;

        /// <summary>
        /// Height of the ground the framing is measured against.
        /// </summary>
        public float GroundHeight => groundHeight;

        // Its own, so that a shake can never move the sequence the level is drawn from.
        readonly System.Random shakeRandom = new System.Random(8471);

        Camera view;
        float horizontalVelocity;
        float shakeStrength;
        float shakeRemaining;
        float shakeDuration;

        float appliedAspect;
        float horizontalOffset;
        float fixedHeight;

        void Awake()
        {
            view = GetComponent<Camera>();
            ApplyFraming();
        }

        void LateUpdate()
        {
            // LateUpdate is used so the camera reads the interpolated transform of the body after physics
            // has been applied for this frame.
            ApplyFraming();

            if (target == null)
            {
                return;
            }

            Vector3 position = transform.position;
            float desiredX = target.position.x + horizontalOffset;

            position.x = smoothTime > 0f
                ? Mathf.SmoothDamp(position.x, desiredX, ref horizontalVelocity, smoothTime)
                : desiredX;
            position.y = fixedHeight;

            transform.position = position + (Vector3)CurrentShake();
        }

        /// <summary>
        /// Places the camera at its target position immediately, with no easing.
        /// </summary>
        public void SnapToTarget()
        {
            ApplyFraming();

            if (target == null)
            {
                return;
            }

            horizontalVelocity = 0f;
            Vector3 position = transform.position;
            position.x = target.position.x + horizontalOffset;
            position.y = fixedHeight;
            transform.position = position;
        }

        /// <summary>
        /// Knocks the camera about for a moment, to give an impact some weight.
        /// </summary>
        /// <param name="strength">largest offset at the start of the shake, in world units</param>
        /// <param name="duration">how long the shake fades out over, in unscaled seconds</param>
        public void Shake(float strength, float duration)
        {
            shakeStrength = strength;
            shakeDuration = Mathf.Max(0.01f, duration);
            shakeRemaining = shakeDuration;
        }

        void ApplyFraming()
        {
            float aspect = view.aspect;
            if (Mathf.Approximately(aspect, appliedAspect) || aspect <= 0f)
            {
                return;
            }

            appliedAspect = aspect;

            // Height first, because a jump that leaves the top of the screen cannot be read. The width
            // floor only takes over on a screen close to square, where the height alone would show too
            // little of what is coming.
            view.orthographicSize = Mathf.Max(visibleHeight * 0.5f, minVisibleWidth * 0.5f / aspect);

            // Putting the character a little over a quarter of the way in leaves the rest of the screen
            // as the warning the player reads the level from.
            float halfWidth = view.orthographicSize * aspect;
            horizontalOffset = halfWidth * (1f - 2f * characterScreenFraction);
            fixedHeight = groundHeight + view.orthographicSize * (1f - 2f * groundScreenFraction);
        }

        /// <summary>
        /// Returns a number between minus one and one, from the camera's own generator.
        /// </summary>
        float Offset() => (float)(shakeRandom.NextDouble() * 2.0 - 1.0);

        Vector2 CurrentShake()
        {
            if (shakeRemaining <= 0f)
            {
                return Vector2.zero;
            }

            // Unscaled time, because the shake is played over the brief stop that follows a death and
            // scaled time is not running then.
            shakeRemaining -= Time.unscaledDeltaTime;
            float falloff = Mathf.Clamp01(shakeRemaining / shakeDuration);

            return new Vector2(Offset(), Offset()) * (shakeStrength * falloff);
        }
    }
}
