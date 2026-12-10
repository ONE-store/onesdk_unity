using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// A single short-lived sprite that fades and drifts: the dust of a landing, the glint of a coin.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Sprites rather than a particle system, because a sprite needs no material of its own and behaves
    /// the same whichever render pipeline the studio opening this project happens to be using.
    /// </para>
    /// <para>
    /// Not thread-safe; ticked by <see cref="EffectDirector"/> on the Unity main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Puff : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] float lifetime = 0.35f;
        [SerializeField] float startScale = 0.35f;
        [SerializeField] float endScale = 0.9f;
        [SerializeField] Vector2 drift = new Vector2(0f, 1.2f);

        SpriteRenderer spriteRenderer;
        Vector2 origin;
        Color baseColor;
        float age;
        float size = 1f;

        void Cache()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
                baseColor = spriteRenderer.color;
            }
        }

        /// <summary>
        /// Starts the effect at <paramref name="position"/>, scaled by <paramref name="scale"/>.
        /// </summary>
        /// <remarks>
        /// The scale is a multiplier on the authored sizes rather than a size of its own, so a prefab
        /// keeps deciding what shape it is and the caller only says how much of it there is. A landing
        /// from a long fall is the same dust, larger.
        /// </remarks>
        public void Begin(Vector2 position, float scale = 1f)
        {
            Cache();
            origin = position;
            age = 0f;
            size = scale;
            transform.position = position;
            transform.localScale = Vector3.one * (startScale * size);
            spriteRenderer.color = baseColor;
        }

        /// <summary>
        /// Advances the effect and reports whether it is still running.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> while the effect is running; <see langword="false"/> once it has faded and can go back to its pool.
        /// </returns>
        public bool Tick(float deltaTime)
        {
            Cache();
            age += deltaTime;

            float progress = Mathf.Clamp01(age / lifetime);
            transform.position = origin + drift * (progress * lifetime);
            transform.localScale = Vector3.one * (Mathf.Lerp(startScale, endScale, progress) * size);

            Color color = baseColor;
            color.a = baseColor.a * (1f - progress);
            spriteRenderer.color = color;

            return progress < 1f;
        }
    }
}
