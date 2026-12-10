namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// The Java calls behind <see cref="OneSdk"/>. Android talks to com.onestorecorp.onesdk.OneSdk over JNI; the editor
    /// and other platforms get a no-op, and tests a fake.
    /// </summary>
    internal interface INativeOneSdk
    {
        /// <summary>
        /// OneSdk.initialize(context) with the application context.
        /// </summary>
        void Initialize();
    }

    /// <summary>
    /// Editor and players other than Android and iOS: there is no ONE SDK to start.
    /// </summary>
    internal sealed class NoopNativeOneSdk : INativeOneSdk
    {
        public void Initialize() { }
    }
}
