using System.Collections.Generic;
using Sample.Game.Core;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Plays the small visual effects: dust when the character lands, a glint when a coin is taken.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </remarks>
    public sealed class EffectDirector : MonoBehaviour
    {
        [SerializeField] Puff dustPrefab;
        [SerializeField] Puff sparklePrefab;
        [SerializeField] Puff ringPrefab;
        [SerializeField] Puff burstPrefab;
        [Tooltip("How many of each effect can be on the screen at once.")]
        [SerializeField, Min(1)] int instancesPerEffect = 12;

        [Tooltip("Glints need far more: a chain pays three a coin and coins come nine a second.")]
        [SerializeField, Min(1)] int sparkleInstances = 64;

        readonly List<Puff> live = new List<Puff>(32);
        readonly List<ComponentPool<Puff>> owners = new List<ComponentPool<Puff>>(32);

        ComponentPool<Puff> dust;
        ComponentPool<Puff> sparkle;
        ComponentPool<Puff> ring;
        ComponentPool<Puff> burst;

        void Awake()
        {
            Transform parent = new GameObject("Effect Pool").transform;
            parent.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            dust = new ComponentPool<Puff>(dustPrefab, parent, instancesPerEffect);
            sparkle = new ComponentPool<Puff>(sparklePrefab, parent, sparkleInstances);

            // Fewer of each: a ring is one double jump and a burst is one shield, and neither can be
            // asked for twice in the time it takes to finish.
            ring = new ComponentPool<Puff>(ringPrefab, parent, 4);
            burst = new ComponentPool<Puff>(burstPrefab, parent, 4);
        }

        /// <summary>
        /// Raises dust at <paramref name="position"/>, larger for a larger <paramref name="scale"/>.
        /// </summary>
        public void PlayDust(Vector2 position, float scale = 1f)
        {
            Spawn(dust, position, scale);
        }

        /// <summary>
        /// Plays one coin glint.
        /// </summary>
        public void PlaySparkle(Vector2 position)
        {
            Spawn(sparkle, position);
        }

        /// <summary>
        /// Plays the ring a second jump leaves behind in the air.
        /// </summary>
        public void PlayRing(Vector2 position)
        {
            Spawn(ring, position);
        }

        /// <summary>
        /// Plays the flare of something that should have ended the run and did not.
        /// </summary>
        public void PlayBurst(Vector2 position)
        {
            Spawn(burst, position);
        }

        void Spawn(ComponentPool<Puff> pool, Vector2 position, float scale = 1f)
        {
            // A missing instance means every one is already on screen, which for a puff is a fine reason to
            // skip it rather than to grow the pool mid-run.
            if (!pool.TryRent(out Puff puff))
            {
                return;
            }

            puff.Begin(position, scale);
            live.Add(puff);
            owners.Add(pool);
        }

        void Update()
        {
            // Walked backwards so that finishing an effect does not disturb the ones not yet ticked.
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (live[i].Tick(Time.deltaTime))
                {
                    continue;
                }

                owners[i].Return(live[i]);
                live.RemoveAt(i);
                owners.RemoveAt(i);
            }
        }
    }
}
