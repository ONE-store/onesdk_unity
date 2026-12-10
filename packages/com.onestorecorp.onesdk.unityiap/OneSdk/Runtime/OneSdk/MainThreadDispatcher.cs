using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// Runs work handed over from other threads, such as Java callback threads, on the Unity main thread.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ONE SDK reports results on the Android main thread, which is not the Unity main thread, and Unity IAP does
    /// not move callbacks between threads either. Every callback and event of <see cref="OneSdk"/> is delivered
    /// through this queue.
    /// </para>
    /// <para>
    /// The plugin creates one hidden, persistent instance before the first scene loads; do not add this component
    /// yourself. If game code destroys the instance, a new one is created so callbacks keep arriving.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public class MainThreadDispatcher : MonoBehaviour
    {
        // The two lists are swapped, so locking one of them would mean locking whichever object the field points at
        // at that moment. A dedicated gate keeps producers and the drain excluding each other across a swap.
        static readonly object Gate = new object();

        static MainThreadDispatcher _instance;
        static bool _quitting;
        static volatile bool _queued;
        static List<Action> _backlog = new List<Action>(8);
        static List<Action> _actions = new List<Action>(8);

        /// <summary>
        /// Queues <paramref name="action"/> to run on the Unity main thread.
        /// </summary>
        /// <param name="action">the work to run, or <see langword="null"/> to do nothing</param>
        /// <remarks>
        /// <para>
        /// Thread-safe; call it from any thread. Never runs the action inside this call, even on the main thread:
        /// queued actions run in the order they were queued, during the dispatcher's next <c>Update</c>. An action
        /// queued while the queue is being run waits for the following frame.
        /// </para>
        /// <para>
        /// An exception thrown by an action is logged and does not stop the actions queued behind it.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static void RunOnMainThread(Action action)
        {
            if (action == null)
            {
                return;
            }

            lock (Gate)
            {
                _backlog.Add(action);
                _queued = true;
            }
        }

        /// <summary>
        /// Watches for application quit, so the instance destroyed at quit is not recreated. Also empties the queue:
        /// with Domain Reload off the statics survive into the next play session, and an action queued in the last
        /// frame of the previous one must not run there.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void TrackQuitting()
        {
            _quitting = false;
            lock (Gate)
            {
                _backlog.Clear();
                _actions.Clear();
                _queued = false;
            }

            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        static void OnQuitting() => _quitting = true;

        /// <summary>
        /// Creates the hidden instance that survives scene loads, unless one already exists.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            if (_instance == null)
            {
                _instance = new GameObject("MainThreadDispatcher").AddComponent<MainThreadDispatcher>();
                _instance.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
                DontDestroyOnLoad(_instance.gameObject);
            }
        }

        void Update() => Drain();

        void OnDestroy()
        {
            if (_instance != this || _quitting)
            {
                return;
            }

            // Game code that clears every DontDestroyOnLoad object takes this one too, and after that no Java
            // callback (purchase, license, sign-in) would ever reach the game again.
            _instance = null;
            OneStoreLogger.Debug("[Dispatcher] Destroyed by game code; recreating it so SDK callbacks keep arriving.");
            Initialize();
        }

        /// <summary>
        /// Runs everything queued since the last drain. Each action is isolated: one that throws must neither skip the
        /// actions behind it nor stay in the list, because a leftover action is swapped back in and run a second time,
        /// which would deliver the same purchase callback twice.
        /// </summary>
        internal static void Drain()
        {
            if (!_queued)
            {
                return;
            }

            lock (Gate)
            {
                var tmp = _actions;
                _actions = _backlog;
                _backlog = tmp;
                _queued = false;
            }

            foreach (var action in _actions)
            {
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    OneStoreLogger.Exception(e);
                }
            }

            _actions.Clear();
        }
    }
}
