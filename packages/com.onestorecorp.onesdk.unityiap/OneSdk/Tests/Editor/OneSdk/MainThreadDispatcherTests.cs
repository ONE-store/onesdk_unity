using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStoreCorp.Sdk.Tests
{
    /// <summary>
    /// Drain() is exercised directly; in a player it is driven by the dispatcher's Update.
    /// </summary>
    public class MainThreadDispatcherTests
    {
        [SetUp]
        public void SetUp() => MainThreadDispatcher.Drain();   // start from an empty queue

        [Test]
        public void QueuedActionsRunInOrderOnDrain()
        {
            var order = new List<string>();
            MainThreadDispatcher.RunOnMainThread(() => order.Add("first"));
            MainThreadDispatcher.RunOnMainThread(() => order.Add("second"));

            Assert.IsEmpty(order, "nothing may run before the drain");
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "first", "second" }, order);
        }

        [Test]
        public void AThrowingActionNeitherBlocksTheOthersNorRunsTwice()
        {
            var runs = new List<string>();
            MainThreadDispatcher.RunOnMainThread(() => runs.Add("before"));
            MainThreadDispatcher.RunOnMainThread(() => { runs.Add("throwing"); throw new InvalidOperationException("boom"); });
            MainThreadDispatcher.RunOnMainThread(() => runs.Add("after"));

            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            MainThreadDispatcher.Drain();
            CollectionAssert.AreEqual(new[] { "before", "throwing", "after" }, runs);

            // A leftover action would be swapped back in and delivered a second time.
            MainThreadDispatcher.RunOnMainThread(() => runs.Add("next frame"));
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "before", "throwing", "after", "next frame" }, runs);
        }

        [Test]
        public void ActionsQueuedFromOtherThreadsAllArrive()
        {
            const int threads = 8;
            const int perThread = 50;
            var counter = 0;

            var tasks = new Task[threads];
            for (var t = 0; t < threads; t++)
            {
                tasks[t] = Task.Run(() =>
                {
                    for (var i = 0; i < perThread; i++)
                    {
                        MainThreadDispatcher.RunOnMainThread(() => counter++);
                    }
                });
            }

            Task.WaitAll(tasks);
            MainThreadDispatcher.Drain();

            Assert.AreEqual(threads * perThread, counter);
        }

        [Test]
        public void ANewPlaySessionStartsWithAnEmptyQueue()
        {
            var ran = false;
            MainThreadDispatcher.RunOnMainThread(() => ran = true);

            // Runs at the start of every play session, including one entered without a Domain Reload.
            MainThreadDispatcher.TrackQuitting();
            MainThreadDispatcher.Drain();

            Assert.IsFalse(ran, "an action left from the previous play session must not run");
        }

        [Test]
        public void NullActionIsIgnored()
        {
            Assert.DoesNotThrow(() => MainThreadDispatcher.RunOnMainThread(null));
            Assert.DoesNotThrow(MainThreadDispatcher.Drain);
        }
    }
}
