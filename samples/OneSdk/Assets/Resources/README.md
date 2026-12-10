# `Assets/Resources/` — files loaded by name

*English · [한국어](README.ko.md) — the two say the same thing. Change one and change the other in the same commit.*

Every file here is loaded at runtime by name through `Resources.Load`, which is why these files do not live next to
the code that uses them in `Assets/OneStore/`. The two ONE SDK assets are created by its settings pages, whose paths
are **hard-coded inside the tools**; move one and the tool will recreate it here anyway.

All of them are committed.

| File | What creates it | Path fixed by |
|---|---|---|
| `OneSdkSettings.asset` | Project Settings > ONE store, on first open. Module switches and the Test Store option | `SettingsAssets.ResourcesFolder` and `OneSdkSettings.DefaultResourceName` |
| `OneSdkProducts.asset` | Window > ONE store > Product Catalog. The product ids and kinds `QueryProductDetails` is called with, with their titles, badge texts (descriptions) and coin payouts | `SettingsAssets.ResourcesFolder` and `OneSdkProducts.DefaultResourceName` |

`Resources` is a magic folder in Unity: anything inside one is loaded at runtime by name through
`Resources.Load`, and it is included in the build whether or not anything references it. That is the reason
these files must stay under a folder called `Resources` rather than simply being placed wherever is tidy.

How a product travels from the store to the constants used in code is documented in
[`../OneStore/README.md`](../OneStore/README.md) §3.
