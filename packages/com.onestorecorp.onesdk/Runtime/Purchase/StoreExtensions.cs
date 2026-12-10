using System;
using System.Collections.Generic;
#if UNITY_ANDROID
using UnityEngine;
#endif

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Marks a store's own functions, the C# side of Java <c>StoreExtensions</c>. Get one with
    /// <see cref="OneSdkPurchase.GetExtensions{T}"/>.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public interface IStoreExtensions
    {
    }

    /// <summary>
    /// Marks a store's own options for one purchase, the C# side of Java <c>StorePurchaseOptions</c>. Set one on
    /// <see cref="PurchaseParams.StoreOptions"/>.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public interface IStorePurchaseOptions
    {
    }

#if UNITY_ANDROID
    /// <summary>
    /// Store options that build their own Java <c>StorePurchaseOptions</c>, so the core passes them on without knowing
    /// the store.
    /// </summary>
    internal interface IJavaStoreOptions
    {
        /// <summary>
        /// Builds the Java options; the caller disposes the reference.
        /// </summary>
        AndroidJavaObject ToJava();
    }
#endif

    /// <summary>
    /// Store options that the iOS bridge passes to onesdk-ios as JSON, so the core passes them on without knowing the
    /// store.
    /// </summary>
    internal interface IIosStoreOptions
    {
        /// <summary>
        /// The options as the bridge reads them.
        /// </summary>
        string ToIosJson();
    }

    /// <summary>
    /// Which store assemblies have a set of extensions to hand out; the core knows no store type by itself. A store
    /// assembly left out of the build registers nothing, so its extensions are <see langword="null"/>.
    /// </summary>
    internal static class StoreExtensionsRegistry
    {
        static readonly Dictionary<Type, Func<IStoreExtensions>> Factories = new Dictionary<Type, Func<IStoreExtensions>>();

        /// <summary>
        /// Registers how to make <typeparamref name="T"/>. The factory returns <see langword="null"/> when this build's
        /// store is not the one <typeparamref name="T"/> belongs to.
        /// </summary>
        internal static void Register<T>(Func<T> factory) where T : class, IStoreExtensions
        {
            lock (Factories)
            {
                Factories[typeof(T)] = factory;
            }
        }

        internal static T Get<T>() where T : class, IStoreExtensions
        {
            Func<IStoreExtensions> factory;
            lock (Factories)
            {
                if (!Factories.TryGetValue(typeof(T), out factory))
                {
                    return null;
                }
            }

            return factory() as T;
        }
    }
}
