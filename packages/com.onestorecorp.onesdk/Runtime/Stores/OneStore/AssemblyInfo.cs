using System.Runtime.CompilerServices;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("OneStoreCorp.Sdk.Purchase.OneStore.Tests")]

// Managed code stripping would drop this assembly from a player whose game code never names its types, and with it
// the [RuntimeInitializeOnLoadMethod] that registers the store's extensions with the core.
[assembly: AlwaysLinkAssembly]
