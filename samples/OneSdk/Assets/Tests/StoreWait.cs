using System.Collections;

namespace Sample.Game.Tests
{
    /// <summary>
    /// Waits for ONE SDK's answers in PlayMode tests. <c>OneSdk.Purchase</c> hands every answer to the main thread on
    /// the next frame, the editor store's too, so a chain such as connect -> three product queries -> three purchase
    /// queries takes a frame per call.
    /// </summary>
    public static class StoreWait
    {
        /// <summary>
        /// Frames enough for the longest chain the sample makes: the launch chain above plus a store code, or a
        /// purchase that is confirmed or recovered through a sign-in screen and then re-read.
        /// </summary>
        const int Frames = 20;

        /// <summary>
        /// Yields until the store has answered what was asked before this call.
        /// </summary>
        public static IEnumerator Answers()
        {
            for (int i = 0; i < Frames; i++)
            {
                yield return null;
            }
        }
    }
}
