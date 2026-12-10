using UnityEngine;

namespace Sample.Game.Core
{
    /// <summary>
    /// Plays the game's sound effects and holds the volume the player chose.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The game has six sounds and no music, so one audio source playing one-shots is enough. There is no
    /// music slider because there is no music: a control with nothing behind it is worse than no control.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class GameAudio : MonoBehaviour
    {
        /// <summary>
        /// The sound effects the game plays, one clip each.
        /// </summary>
        public enum Effect
        {
            Jump,
            AirJump,
            Coin,
            Land,
            GameOver,
            ButtonPress
        }

        [SerializeField] AudioSource source;

        [Tooltip("Used for effects that are retuned, so the rest are never bent along with them.")]
        [SerializeField] AudioSource pitchedSource;

        [Header("Clips")]
        [SerializeField] AudioClip jump;
        [SerializeField] AudioClip airJump;
        [SerializeField] AudioClip coin;
        [SerializeField] AudioClip land;
        [SerializeField] AudioClip gameOver;
        [SerializeField] AudioClip buttonPress;

        float volume;
        bool muted;

        /// <summary>
        /// Volume the player chose, ignoring the mute switch.
        /// </summary>
        public float Volume => volume;

        /// <summary>
        /// Whether the player switched all effects off.
        /// </summary>
        public bool Muted => muted;

        void Awake()
        {
            volume = GameSave.EffectVolume;
            muted = GameSave.Muted;
            Apply();
        }

        /// <summary>
        /// Sets the effect volume, clamped to 0..1, and saves it.
        /// </summary>
        public void SetVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            GameSave.EffectVolume = volume;
            Apply();
        }

        /// <summary>
        /// Switches all effects off or on and saves the choice; the volume is kept for when they come back.
        /// </summary>
        public void SetMuted(bool value)
        {
            muted = value;
            GameSave.Muted = muted;
            Apply();
        }

        /// <summary>
        /// Plays an effect at its recorded pitch.
        /// </summary>
        public void Play(Effect effect)
        {
            Play(effect, 1f);
        }

        /// <summary>
        /// Plays an effect at <paramref name="pitch"/> times its recorded pitch.
        /// </summary>
        /// <remarks>
        /// Anything retuned goes to a second source. A one-shot keeps reading its source's pitch for as
        /// long as it is sounding, so raising the shared source for a coin would bend whatever else was
        /// playing at the time - and putting the pitch straight back would flatten the coin halfway
        /// through its own ring.
        /// </remarks>
        public void Play(Effect effect, float pitch)
        {
            AudioClip clip = ClipFor(effect);
            if (clip == null || muted || volume <= 0f)
            {
                return;
            }

            // A one-shot rather than source.Play, so a coin picked up during a jump does not cut the
            // jump's own sound off.
            if (Mathf.Approximately(pitch, 1f))
            {
                source.PlayOneShot(clip, volume);
                return;
            }

            pitchedSource.pitch = pitch;
            pitchedSource.PlayOneShot(clip, volume);
        }

        AudioClip ClipFor(Effect effect)
        {
            switch (effect)
            {
                case Effect.Jump: return jump;
                case Effect.AirJump: return airJump;
                case Effect.Coin: return coin;
                case Effect.Land: return land;
                case Effect.GameOver: return gameOver;
                case Effect.ButtonPress: return buttonPress;
                default: return null;
            }
        }

        void Apply()
        {
            source.volume = muted ? 0f : volume;
            pitchedSource.volume = source.volume;
        }
    }
}
