using System.Collections.Generic;
using UnityEngine;

namespace Sample.Game.Core
{
    /// <summary>
    /// A fixed set of instances of one prefab, handed out and taken back instead of being created and
    /// destroyed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every instance is made when the pool is built, never while the game is running: an Instantiate in
    /// the middle of a run allocates and can cost a frame, which is exactly what the player feels as a
    /// stutter. The pool therefore refuses to grow, and an exhausted pool is a sizing bug to fix rather
    /// than something to paper over at runtime.
    /// </para>
    /// <para>
    /// Not thread-safe; used only from the Unity main thread.
    /// </para>
    /// </remarks>
    public sealed class ComponentPool<T> where T : Component
    {
        readonly T prefab;
        readonly Stack<T> idle;

        /// <summary>
        /// Creates every instance up front, inactive, under <paramref name="parent"/>.
        /// </summary>
        /// <param name="prefab">prefab to copy</param>
        /// <param name="parent">transform the instances live under</param>
        /// <param name="capacity">number of instances; the pool never grows past it</param>
        public ComponentPool(T prefab, Transform parent, int capacity)
        {
            this.prefab = prefab;
            idle = new Stack<T>(capacity);

            for (int i = 0; i < capacity; i++)
            {
                T instance = Object.Instantiate(prefab, parent);
                instance.name = prefab.name;
                instance.gameObject.SetActive(false);
                idle.Push(instance);
            }
        }

        public int IdleCount => idle.Count;

        /// <summary>
        /// Takes an instance out of the pool, or reports that the pool was sized too small.
        /// </summary>
        public bool TryRent(out T instance)
        {
            if (idle.Count == 0)
            {
                Debug.LogError("[Sample] The pool for " + prefab.name + " ran out of instances.");
                instance = null;
                return false;
            }

            instance = idle.Pop();
            instance.gameObject.SetActive(true);
            return true;
        }

        /// <summary>
        /// Deactivates an instance and puts it back for the next rent.
        /// </summary>
        public void Return(T instance)
        {
            instance.gameObject.SetActive(false);
            idle.Push(instance);
        }
    }
}
