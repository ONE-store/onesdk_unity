using System;
using Sample.Game.Core;
using Sample.Game.Economy;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Owns the life of a run: waiting on the title, running, over, and paused.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The whole game lives in one scene and this is what moves between its states. Restarting resets the
    /// level and the distance in place rather than reloading, which keeps the coins and the record without
    /// having to persist anything across a load.
    /// </para>
    /// <para>
    /// Paused is a flag on top of the running state rather than a state of its own. Besides the screens that
    /// call <see cref="SetPaused"/>, the app going to the background pauses a running game here. Coming back
    /// does not unpause it: the game stays paused until something calls <see cref="SetPaused"/> with
    /// <see langword="false"/>, a new run starts or the title is entered.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class RunSession : MonoBehaviour
    {
        /// <summary>
        /// Where the run is; pausing is tracked separately by <see cref="IsPaused"/>.
        /// </summary>
        public enum State
        {
            Title,
            Running,
            Dead
        }

        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerHazardSensor sensor;
        [SerializeField] RunDirector director;
        [SerializeField] ChunkStreamer streamer;
        [SerializeField] Rigidbody2D body;
        [SerializeField] ReviveSettings reviveSettings;
        [SerializeField] CameraFollow cameraFollow;
        [SerializeField] GameAudio gameAudio;
        [SerializeField] CoinWallet wallet;
        [SerializeField] PlayerVisual visual;
        [SerializeField] CharacterRoster roster;

        readonly Collider2D[] clearBuffer = new Collider2D[16];

        Vector2 startPosition;
        ContactFilter2D clearFilter;

        public State Current { get; private set; } = State.Title;

        public bool IsPaused { get; private set; }

        /// <summary>
        /// Distance of the run that just ended, in whole metres.
        /// </summary>
        public int LastDistanceMetres { get; private set; }

        /// <summary>
        /// Raised when a run ends.
        /// </summary>
        public event Action Died;

        /// <summary>
        /// Raised whenever gameplay becomes live: a new run, a restart or a revive.
        /// </summary>
        public event Action Resumed;

        /// <summary>
        /// Raised when the game returns to the title.
        /// </summary>
        public event Action TitleEntered;

        /// <summary>
        /// Raised when the game is paused or unpaused, with the new state.
        /// </summary>
        public event Action<bool> PauseChanged;

        /// <summary>
        /// Raised whenever a fresh run begins, from the title or from a restart. A revive continues the
        /// same run and does not raise it, which is what keeps the revive count per run.
        /// </summary>
        public event Action RunStarted;

        /// <summary>
        /// Raised when something that would have ended the run did not, because an ability paid.
        /// </summary>
        /// <remarks>
        /// Separate from Died because the run continues, and separate from nothing because a player who
        /// was saved still took the hit - the coin chain ends either way. A shield buys the run, not the
        /// streak.
        /// </remarks>
        public event Action Survived;

        /// <summary>
        /// The character the run is being played with.
        /// </summary>
        public CharacterDefinition Character { get; private set; }

        void Awake()
        {
            startPosition = motor.transform.position;
            clearFilter = new ContactFilter2D { useTriggers = true, useLayerMask = false };

            ApplyChosenCharacter();
        }

        /// <summary>
        /// Puts the chosen character on the runner: its look, and the abilities the motor will ask.
        /// </summary>
        /// <remarks>
        /// Read at the point a run begins rather than held from the last one, so choosing a character on
        /// the title screen takes effect on the next run without anything having to tell the runner.
        /// </remarks>
        public void ApplyChosenCharacter()
        {
            if (roster == null || roster.Count == 0)
            {
                return;
            }

            Character = CharacterProgress.Selected(roster);
            visual.Show(Character);
            motor.UseAbilities(AbilityFactory.CreateAll(Character.Abilities));
        }

        void Start()
        {
            GoToTitle();
        }

        /// <summary>
        /// Begins a run from the title.
        /// </summary>
        public void StartRun()
        {
            if (Current == State.Running)
            {
                return;
            }

            BeginFreshRun();
        }

        /// <summary>
        /// Throws the current run away and begins another.
        /// </summary>
        public void Restart()
        {
            BeginFreshRun();
        }

        /// <summary>
        /// Ends the running run: records the distance and the best, saves, and stops the character.
        /// </summary>
        /// <remarks>
        /// Ignored unless a run is in progress, so a run cannot end twice.
        /// </remarks>
        public void ReportDeath()
        {
            if (Current != State.Running)
            {
                return;
            }

            Current = State.Dead;
            LastDistanceMetres = Mathf.FloorToInt(director.DistanceMetres);

            if (LastDistanceMetres > GameSave.BestDistanceMetres)
            {
                GameSave.BestDistanceMetres = LastDistanceMetres;
            }

            GameSave.Flush();

            motor.enabled = false;
            input.enabled = false;
            body.simulated = false;
            director.enabled = false;

            gameAudio.Play(GameAudio.Effect.GameOver);
            Died?.Invoke();
        }

        /// <summary>
        /// Puts the character back into the same run where it last stood.
        /// </summary>
        public void Revive()
        {
            if (Current != State.Dead)
            {
                return;
            }

            Vector2 revivePoint = SafeFooting(motor.LastGroundedPosition);
            ClearHazardsAround(revivePoint);

            body.simulated = true;
            body.position = revivePoint + Vector2.up * 0.1f;
            body.linearVelocity = Vector2.zero;
            motor.transform.position = revivePoint + Vector2.up * 0.1f;

            Current = State.Running;
            motor.enabled = true;
            input.enabled = true;
            director.enabled = true;

            sensor.GrantInvulnerability(reviveSettings.InvulnerabilitySeconds, true);
            Resumed?.Invoke();
        }

        /// <summary>
        /// Puts the character back on the last ground it stood on after an ability swallowed a fall.
        /// </summary>
        /// <remarks>
        /// A prevented fall leaves the character somewhere under the level with nothing beneath it, so
        /// stopping the death is not enough on its own - it has to be put somewhere it can carry on from.
        /// This is the same place a revive uses, and for the same reason: where it died is thin air.
        /// </remarks>
        public void SurviveFall(float invulnerableSeconds)
        {
            if (Current != State.Running)
            {
                return;
            }

            Vector2 footing = SafeFooting(motor.LastGroundedPosition) + Vector2.up * 0.1f;
            ClearHazardsAround(footing);

            body.position = footing;
            body.linearVelocity = Vector2.zero;
            motor.transform.position = footing;

            sensor.GrantInvulnerability(invulnerableSeconds, true);
            cameraFollow.SnapToTarget();

            Survived?.Invoke();
        }

        /// <summary>
        /// Finds somewhere to put the character back that is not the edge it just ran off.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The last place the character stood is, almost by definition, the lip of the gap it fell into:
        /// that is where being grounded stopped. Putting it back there and handing control over means the
        /// player pays for a revive and is airborne over the same gap before the screen has finished
        /// fading - which is what a revive is supposed to be the opposite of.
        /// </para>
        /// <para>
        /// So the platform under that point is found and the character is stood near its left end, which
        /// gives back the run-up the jump needed in the first place. If nothing is found - a fall from
        /// somewhere with no ground above it at all - the old point is used, because being put back badly
        /// is still better than not being put back.
        /// </para>
        /// </remarks>
        Vector2 SafeFooting(Vector2 from)
        {
            const float step = 0.5f;
            const float lookBack = 44f;

            Vector2 best = from;
            float bestRun = -1f;

            // Walked backwards from where the run ended, taking the nearest place that has real ground
            // ahead of it. Nearest, because a revive that drops the player thirty units back has taken
            // away more than it gave; but not the first place with any ground at all, which is the lip
            // they just ran off.
            for (float back = 0f; back <= lookBack; back += step)
            {
                float x = from.x - back;

                if (!GroundUnder(x, from.y + 1f, out float surface))
                {
                    continue;
                }

                float run = RunAhead(x, surface);
                if (run > bestRun)
                {
                    bestRun = run;
                    best = new Vector2(x, surface);
                }

                if (run >= SafeRunUp)
                {
                    return new Vector2(x, surface);
                }
            }

            return bestRun < 0f ? from : best;
        }

        /// <summary>
        /// How much ground a revive tries to put in front of the player before anything happens.
        /// </summary>
        /// <remarks>
        /// Two platforms and a bit. At the speed a late run moves this is most of a second, which is what
        /// it takes to see where you are and decide - the first version handed back two and a half units,
        /// a fifth of a second, and it read as being dropped straight back into the fall.
        /// </remarks>
        const float SafeRunUp = 8f;

        /// <summary>
        /// Finds the surface under a point, ignoring the character's own body.
        /// </summary>
        bool GroundUnder(float x, float fromY, out float surface)
        {
            const float lookDown = 14f;

            ContactFilter2D solid = new ContactFilter2D { useTriggers = false, useLayerMask = false };
            RaycastHit2D[] hits = new RaycastHit2D[8];

            surface = 0f;
            bool standing = false;

            int found = Physics2D.Raycast(new Vector2(x, fromY), Vector2.down, solid, hits, lookDown);
            for (int i = 0; i < found; i++)
            {
                // The character's own capsule is nearly two units tall and this ray starts above its
                // feet, so it is the first thing hit. Taking it put the character back at the top of its
                // own head, in the air, over the gap it had just fallen into.
                if (hits[i].collider.attachedRigidbody == body)
                {
                    continue;
                }

                if (!standing || hits[i].point.y > surface)
                {
                    surface = hits[i].point.y;
                    standing = true;
                }
            }

            return standing;
        }

        /// <summary>
        /// Measures how far the ground keeps going forward from a point, at the same height.
        /// </summary>
        float RunAhead(float x, float surface)
        {
            const float step = 0.5f;
            const float reach = 12f;
            const float sameLevel = 0.3f;

            for (float ahead = step; ahead <= reach; ahead += step)
            {
                if (!GroundUnder(x + ahead, surface + 1f, out float next)
                    || Mathf.Abs(next - surface) > sameLevel)
                {
                    return ahead - step;
                }
            }

            return reach;
        }

        /// <summary>
        /// Parks the character on the opening chunk and hands the screen back to the title.
        /// </summary>
        public void GoToTitle()
        {
            SetPaused(false);
            Current = State.Title;

            MoveCharacterToStart();
            streamer.ResetLevel(startPosition.x);

            // The distance has to go back to zero here and not only when the next run starts. Everything
            // about where the run is - the place, its palette, its ground, its sky - is derived from the
            // distance, so a title screen left holding the distance of the run that just ended shows the
            // desert behind a character who is about to set off through the meadow.
            director.ResetRun(startPosition.x);

            // The motor keeps running with no forward speed, which leaves the character standing on the
            // ground with its run cycle playing. The director is off so nothing raises the speed again,
            // and input is off so the title cannot be jumped in.
            motor.enabled = true;
            motor.ForwardSpeed = 0f;
            input.enabled = false;
            director.enabled = false;

            TitleEntered?.Invoke();
        }

        /// <summary>
        /// Pauses or unpauses the game by stopping time, and raises <see cref="PauseChanged"/> when the state changes.
        /// </summary>
        public void SetPaused(bool paused)
        {
            if (IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;

            // A paused game has to keep rendering its menu, so only time is stopped.
            Time.timeScale = paused ? 0f : 1f;
            PauseChanged?.Invoke(paused);
        }

        void BeginFreshRun()
        {
            SetPaused(false);

            MoveCharacterToStart();

            // The level is rebuilt before the director restarts, so the first distance reading of the new
            // run is taken with the ground already under the character.
            streamer.ResetLevel(startPosition.x);
            director.enabled = true;
            director.ResetRun(startPosition.x);

            // Whatever was chosen on the title screen takes effect here, and the abilities start the run
            // with nothing spent.
            ApplyChosenCharacter();

            // The balance is kept; only the per-run tally the readout shows starts over.
            wallet.BeginRun();

            Current = State.Running;
            motor.enabled = true;
            input.enabled = true;

            RunStarted?.Invoke();
            Resumed?.Invoke();
        }

        void MoveCharacterToStart()
        {
            body.simulated = true;
            body.position = startPosition;
            body.linearVelocity = Vector2.zero;

            // The transform is set as well so that anything reading it this frame sees the new place, and
            // the camera is snapped rather than left to glide back across the whole level.
            motor.transform.position = startPosition;
            cameraFollow.SnapToTarget();
        }

        void ClearHazardsAround(Vector2 point)
        {
            int count = Physics2D.OverlapCircle(point, reviveSettings.ClearRadius, clearFilter, clearBuffer);
            for (int i = 0; i < count; i++)
            {
                Hazard hazard = clearBuffer[i].GetComponent<Hazard>();
                if (hazard != null)
                {
                    hazard.Clear();
                }
            }
        }

        void OnApplicationPause(bool paused)
        {
            // Losing the app mid-run must not cost the player the run, so the game stops itself.
            if (paused && Current == State.Running)
            {
                SetPaused(true);
            }

            if (paused)
            {
                GameSave.Flush();
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                GameSave.Flush();
            }
        }
    }
}
