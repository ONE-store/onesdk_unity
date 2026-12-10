using System;
using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The pending requests of the iOS bridge. The bridge answers every request through one C callback with the request
    /// id and the result JSON; id <see cref="PurchasesUpdatedId"/> carries the purchases-updated listener and id
    /// <see cref="PromotedPurchaseId"/> the promoted purchase listener instead.
    /// </summary>
    /// <remarks>
    /// Kept apart from the DllImport calls so that it runs in the editor and in tests. Thread-safe.
    /// </remarks>
    internal sealed class IosCallbacks
    {
        /// <summary>
        /// The id of the purchases-updated listener, which may answer any number of times.
        /// </summary>
        internal const long PurchasesUpdatedId = 0;

        /// <summary>
        /// The id of the Apple App Store promoted purchase listener, which may answer any number of times. Request ids
        /// count up from 1, so it never collides with one.
        /// </summary>
        internal const long PromotedPurchaseId = -1;

        readonly object _gate = new object();
        readonly Dictionary<long, Action<string>> _pending = new Dictionary<long, Action<string>>();
        long _nextId = PurchasesUpdatedId;
        Action<string> _purchasesUpdated;
        Action<string> _promotedPurchase;

        /// <summary>
        /// Keeps <paramref name="callback"/> until its answer arrives and returns the id to send with the request.
        /// </summary>
        internal long Register(Action<string> callback)
        {
            lock (_gate)
            {
                var id = ++_nextId;
                _pending[id] = callback;
                return id;
            }
        }

        /// <summary>
        /// Sets what receives every answer with <see cref="PurchasesUpdatedId"/>.
        /// </summary>
        internal void SetPurchasesUpdated(Action<string> listener)
        {
            lock (_gate)
            {
                _purchasesUpdated = listener;
            }
        }

        /// <summary>
        /// Sets the promoted purchase listener; <see langword="null"/> drops promoted purchases.
        /// </summary>
        internal void SetPromotedPurchase(Action<string> listener)
        {
            lock (_gate)
            {
                _promotedPurchase = listener;
            }
        }

        /// <summary>
        /// Hands an answer to its request, which is then forgotten, so a second answer with the same id is dropped. An
        /// unknown id is dropped too.
        /// </summary>
        /// <returns>whether something received the answer</returns>
        internal bool Dispatch(long requestId, string json)
        {
            Action<string> callback;
            lock (_gate)
            {
                if (requestId == PurchasesUpdatedId)
                {
                    callback = _purchasesUpdated;
                }
                else if (requestId == PromotedPurchaseId)
                {
                    callback = _promotedPurchase;
                }
                else if (_pending.TryGetValue(requestId, out callback))
                {
                    _pending.Remove(requestId);
                }
            }

            if (callback == null)
            {
                OneSdkLogger.Warning("[OneSdk] Dropped an iOS answer with no request waiting (id {0}).", requestId);
                return false;
            }

            callback(json);
            return true;
        }

        /// <summary>
        /// How many requests are still waiting for their answer.
        /// </summary>
        internal int PendingCount
        {
            get
            {
                lock (_gate)
                {
                    return _pending.Count;
                }
            }
        }
    }
}
