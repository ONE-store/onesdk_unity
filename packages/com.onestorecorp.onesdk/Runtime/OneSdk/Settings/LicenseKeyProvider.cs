using System;
using System.Reflection;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// Resolves the stores' public keys from the generated tangle classes: <c>OneStoreTangle</c> for the ONE store
    /// license key and <c>GooglePlayTangle</c> for the Google Play public key.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The store pages under Project Settings > ONE store write the classes to Assets/OneStore/Generated. They live in
    /// the game's assembly, which this package cannot reference at compile time, so they are located by name at
    /// runtime. Each generated class compiles into the player of its own store's build only, so an APK carries its own
    /// store's key and not the other store's. The generated classes carry [Preserve] so IL2CPP stripping keeps them.
    /// </para>
    /// <para>
    /// Not thread-safe: the cached keys are kept in static fields without a lock.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public static class LicenseKeyProvider
    {
        /// <summary>
        /// Namespace of the generated classes.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string TangleNamespace = "OneStore.Generated";

        /// <summary>
        /// Name of the generated class that holds the ONE store license key.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string OneStoreTangleClassName = "OneStoreTangle";

        /// <summary>
        /// Name of the generated class that holds the Google Play public key.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string GooglePlayTangleClassName = "GooglePlayTangle";

        /// <summary>
        /// Public static method of a generated class that returns its key.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string TangleKeyMethod = "Key";

        static string _cached;
        static bool _resolved;
        static string _cachedGooglePlay;
        static bool _resolvedGooglePlay;

        /// <summary>
        /// Returns the ONE store license key, looking the generated class up on the first call only.
        /// </summary>
        /// <returns>
        /// the key, or <see langword="null"/> when no OneStoreTangle class is compiled in, its key is empty, or it
        /// cannot be read (logged as a warning)
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string Load()
        {
            if (!_resolved)
            {
                _cached = Resolve(OneStoreTangleClassName);
                _resolved = true;
            }

            return _cached;
        }

        /// <summary>
        /// Returns the Google Play public key, looking the generated class up on the first call only.
        /// </summary>
        /// <returns>
        /// the key, or <see langword="null"/> when no GooglePlayTangle class is compiled in, its key is empty, or it
        /// cannot be read (logged as a warning)
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string LoadGooglePlay()
        {
            if (!_resolvedGooglePlay)
            {
                _cachedGooglePlay = Resolve(GooglePlayTangleClassName);
                _resolvedGooglePlay = true;
            }

            return _cachedGooglePlay;
        }

        /// <summary>
        /// Forgets the cached keys so the next <see cref="Load"/> and <see cref="LoadGooglePlay"/> look the classes up
        /// again.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Reset()
        {
            _resolved = false;
            _cached = null;
            _resolvedGooglePlay = false;
            _cachedGooglePlay = null;
        }

        /// <summary>
        /// Finds a generated tangle type in the loaded assemblies.
        /// </summary>
        /// <param name="className">the class name, <see cref="OneStoreTangleClassName"/> or <see cref="GooglePlayTangleClassName"/></param>
        /// <returns>
        /// the first match, or <see langword="null"/> when no loaded assembly has it
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static Type FindTangleType(string className)
        {
            var typeName = TangleNamespace + "." + className;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type;
                try
                {
                    type = assembly.GetType(typeName, false);
                }
                catch (Exception)
                {
                    continue;
                }

                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        /// <summary>
        /// Calls the public static <c>Key()</c> method of a tangle type.
        /// </summary>
        /// <param name="tangleType">the generated type, or <see langword="null"/></param>
        /// <returns>
        /// the key, or <see langword="null"/> when the type is <see langword="null"/>, has no such method returning a
        /// string, or the key is empty or white space
        /// </returns>
        /// <remarks>
        /// <para>
        /// An exception thrown by <c>Key()</c> is passed on, wrapped in a
        /// <see cref="System.Reflection.TargetInvocationException"/>.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static string ReadKey(Type tangleType)
        {
            var method = tangleType?.GetMethod(TangleKeyMethod, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            if (method == null || method.ReturnType != typeof(string))
            {
                return null;
            }

            var key = method.Invoke(null, null) as string;
            return string.IsNullOrWhiteSpace(key) ? null : key;
        }

        /// <summary>
        /// Reads one store's key once; a failure is logged and treated as no key, so startup goes on.
        /// </summary>
        static string Resolve(string className)
        {
            try
            {
                return ReadKey(FindTangleType(className));
            }
            catch (Exception e)
            {
                OneSdkLogger.Warning("Failed to read the key from {0}.{1}: {2}", TangleNamespace, className, e.Message);
                return null;
            }
        }
    }
}
