using System;
using UnityEngine;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// Writes the plugin's log to the Unity console, each line prefixed with <c>ONE SDK: </c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Warnings, errors and <see cref="Log(string, object[])"/> lines are always written.
    /// <see cref="Debug(string, object[])"/> and <see cref="Verbose(string, object[])"/> lines are written only after
    /// <see cref="SetDebugLogEnabled"/> with <see langword="true"/>.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public static class OneStoreLogger
    {
        const string TAG = "ONE SDK: ";

        static readonly ILogger _logger = UnityEngine.Debug.unityLogger;

        /// <summary>
        /// Current level as an android.util.Log constant; 4 (INFO) until the debug log is turned on, then 2 (VERBOSE).
        /// </summary>
        static int _logLevel = 4;

        /// <summary>
        /// Whether the debug log is on, so <see cref="Debug(string, object[])"/> and
        /// <see cref="Verbose(string, object[])"/> lines are written.
        /// </summary>
        /// <value>
        /// <see langword="true"/> after <see cref="SetDebugLogEnabled"/> with <see langword="true"/>
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static bool IsDebugEnabled => _logLevel <= 3;

        /// <summary>
        /// Writes raw request and response bodies, such as product and purchase JSON, when the debug log is on.
        /// </summary>
        /// <param name="format">composite format string, as for <see cref="string.Format(string, object[])"/></param>
        /// <param name="args">values for the format items</param>
        /// <remarks>
        /// <para>
        /// Written without a stack trace. Nothing is written unless <see cref="SetDebugLogEnabled"/> turned the debug
        /// log on.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static void Verbose(string format, params object[] args)
        {
            if (_logLevel <= 2)
            {
                LogWithoutStackTrace(format, args);
            }
        }

        /// <summary>
        /// Writes a line of the SDK's flow when the debug log is on.
        /// </summary>
        /// <param name="format">composite format string, as for <see cref="string.Format(string, object[])"/></param>
        /// <param name="args">values for the format items</param>
        /// <remarks>
        /// <para>
        /// The flow is each request, which way it went (run now, queued behind a connection, retried) and how it
        /// ended, so that a developer can follow a purchase through the SDK. Written without a stack trace. Nothing
        /// is written unless <see cref="SetDebugLogEnabled"/> turned the debug log on.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static void Debug(string format, params object[] args)
        {
            if (IsDebugEnabled)
            {
                LogWithoutStackTrace(format, args);
            }
        }

        /// <summary>
        /// Writes a line without a stack trace, because a flow log is read as a sequence and a stack trace under every
        /// line (Player Settings > Stack Trace, Log) would triple it. Warnings and errors keep theirs.
        /// </summary>
        static void LogWithoutStackTrace(string format, object[] args)
        {
            if (_logger.logEnabled && _logger.IsLogTypeAllowed(LogType.Log))
            {
                UnityEngine.Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, TAG + format, args);
            }
        }

        /// <summary>
        /// Writes an informational line, whether or not the debug log is on.
        /// </summary>
        /// <param name="format">composite format string, as for <see cref="string.Format(string, object[])"/></param>
        /// <param name="args">values for the format items</param>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Log(string format, params object[] args)
        {
            if (_logLevel <= 4)
            {
                _logger.LogFormat(LogType.Log, TAG + format, args);
            }
        }

        /// <summary>
        /// Writes a warning, whether or not the debug log is on.
        /// </summary>
        /// <param name="format">composite format string, as for <see cref="string.Format(string, object[])"/></param>
        /// <param name="args">values for the format items</param>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Warning(string format, params object[] args)
        {
            _logger.LogFormat(LogType.Warning, TAG + format, args);
        }

        /// <summary>
        /// Writes an error, whether or not the debug log is on.
        /// </summary>
        /// <param name="format">composite format string, as for <see cref="string.Format(string, object[])"/></param>
        /// <param name="args">values for the format items</param>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Error(string format, params object[] args)
        {
            _logger.LogFormat(LogType.Error, TAG + format, args);
        }

        /// <summary>
        /// Writes an exception with its stack trace, whether or not the debug log is on. The line has no
        /// <c>ONE SDK: </c> prefix.
        /// </summary>
        /// <param name="exception">the exception to write</param>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Exception(Exception exception)
        {
            _logger.LogException(exception);
        }

        /// <summary>
        /// Sets the library log level and switches ONE SDK's debug log to match (Java <c>OneSdk.setDebugLog</c>, which
        /// also switches the logs of the ONE store SDKs it wraps).
        /// </summary>
        /// <param name="level">android.util.Log constant. 4 (INFO) is the default; 2 (VERBOSE) logs everything</param>
        /// <remarks>
        /// Private because the library distinguishes only two levels, verbose and the default; an int that accepts
        /// every android.util.Log constant would promise a precision it does not have.
        /// </remarks>
        static void SetLogLevel(int level)
        {
            _logLevel = level;
#if UNITY_ANDROID
            if (Application.platform == RuntimePlatform.Android)
            {
                using (var oneSdk = new AndroidJavaClass(CommonConstants.OneSdk))
                {
                    oneSdk.CallStatic(CommonConstants.OneSdkSetDebugLogMethod, level <= 3);
                }
            }
#endif
        }

        /// <summary>
        /// Turns detailed logging on or off, on both the C# and the Java side of JNI.
        /// </summary>
        /// <param name="enabled"><see langword="true"/> to write the debug log; off by default</param>
        /// <remarks>
        /// <para>
        /// Call it before the first SDK call: registration and connection are where a missing license key, a store
        /// that will not bind or an empty product list show up, and a level raised afterwards misses exactly those.
        /// ONE SDK itself starts before the first scene; turned on later, it writes its init summary again, so nothing
        /// of the Java side is lost.
        /// </para>
        /// <para>
        /// Detailed logging traces every SDK step with a tag per area, such as [Register], [Connection], [Products],
        /// [Purchases], [Purchase], [Finish], [Entitlement], [Recovery] and [OneSdk]; warnings and errors are written
        /// either way. The Java side is switched only on an Android player.
        /// </para>
        /// <para>
        /// <b>Turn it off before shipping.</b> Detailed logging prints request and response bodies.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static void SetDebugLogEnabled(bool enabled)
        {
            SetLogLevel(enabled ? 2 : 4);
        }
    }
}
