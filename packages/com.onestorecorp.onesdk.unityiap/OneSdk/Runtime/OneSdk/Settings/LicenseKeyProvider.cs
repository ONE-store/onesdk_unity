using System;
using System.Reflection;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// Resolves the license key from the generated OneStoreTangle class.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Project Settings > ONE store writes the class to Assets/OneStore/Generated/OneStoreTangle.cs. It lives in the
    /// game's assembly, which this package cannot reference at compile time, so it is located by name at runtime.
    /// The generated class carries [Preserve] so IL2CPP stripping keeps it.
    /// </para>
    /// <para>
    /// Not thread-safe: the cached key is kept in static fields without a lock.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public static class LicenseKeyProvider
    {
        /// <summary>
        /// Namespace of the generated class.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string TangleNamespace = "OneStore.Generated";

        /// <summary>
        /// Name of the generated class.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string TangleClassName = "OneStoreTangle";

        /// <summary>
        /// Full name of the generated class, as it is looked up at runtime.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string TangleTypeName = TangleNamespace + "." + TangleClassName;

        /// <summary>
        /// Public static method of the generated class that returns the key.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string TangleKeyMethod = "Key";

        static string _cached;
        static bool _resolved;

        /// <summary>
        /// Returns the license key, looking the generated class up on the first call only.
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
                _cached = Resolve();
                _resolved = true;
            }

            return _cached;
        }

        /// <summary>
        /// Forgets the cached key so the next <see cref="Load"/> looks the class up again.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Reset()
        {
            _resolved = false;
            _cached = null;
        }

        /// <summary>
        /// Finds the OneStoreTangle type in the loaded assemblies.
        /// </summary>
        /// <returns>
        /// the first match, or <see langword="null"/> when no loaded assembly has it
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static Type FindTangleType()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type;
                try
                {
                    type = assembly.GetType(TangleTypeName, false);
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
        /// Reads the key once for <see cref="Load"/>; a failure is logged and treated as no key, so startup goes on.
        /// </summary>
        static string Resolve()
        {
            try
            {
                return ReadKey(FindTangleType());
            }
            catch (Exception e)
            {
                OneStoreLogger.Warning("Failed to read the license key from {0}: {1}", TangleTypeName, e.Message);
                return null;
            }
        }
    }
}
