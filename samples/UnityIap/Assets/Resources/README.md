# `Assets/Resources/` — files the tooling owns

*English · [한국어](README.ko.md) — the two say the same thing. Change one and change the other in the same commit.*

Nothing in this folder is hand-written. Every file is created by an editor window or a settings page, and the
paths are **hard-coded inside those tools**, which is why these files do not live next to the code that uses
them in `Assets/OneStore/`. Move one and the tool will recreate it here anyway.

All of them are committed.

| File | What creates it | Path fixed by |
|---|---|---|
| `OneStoreSettings.asset` | Project Settings > ONE store, on first open | `SettingsAssets.ResourcesFolder` (falls back to a project-wide search, so this one could in principle move) |
| `OneStorePurchasingSettings.asset` | Project Settings > ONE store > In-App Purchasing. Holds automatic sign-in / update handling, the Test Store and the monthly product IDs; no products | same as above |
| `IAPProductCatalog.json` | Services > In-App Purchasing > IAP Catalog. The origin of coin amounts (payouts) and badge text | `ProductCatalog.kCatalogPath` — fixed |
| `BillingMode.json` | The Unity IAP package | `UnityPurchasingEditor.ModePath` — fixed |
| `XboxCloudSettings.asset` | The Unity IAP package. Unused here; deleting it brings it back | `XboxSettingsLoader.k_AssetPath` — fixed |

`Resources` is a magic folder in Unity: anything inside one is loaded at runtime by name through
`Resources.Load`, and it is included in the build whether or not anything references it. That is the reason
these files must stay under a folder called `Resources` rather than simply being placed wherever is tidy.

How a product travels from the catalog to the constants used in code is documented in
[`../OneStore/README.md`](../OneStore/README.md) §3.
