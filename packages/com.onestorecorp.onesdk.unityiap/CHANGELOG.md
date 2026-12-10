# Changelog

All notable changes to this package are documented in this file. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the package follows ONE SDK's version.

## [1.0.0] - 2026-12-08

First release.

### Added
- ONE store as a Unity IAP 5.4+ custom store, with ONE store's own functions in `IOneStoreExtensions`.
- Products are defined in the Unity IAP Catalog and fetched with Unity's standard `CodelessCatalogProvider`.
- Settings pages **Project Settings > ONE store** and **ONE store > In-App Purchasing**, built with UI Toolkit, with the
  description of every setting always visible.
  - **Status** card on the ONE store page: the same checks as the Android pre-build validation, including the IAP
    Catalog checks (missing or empty catalog, monthly products not in the catalog or not Subscriptions, repeated ONE
    store product IDs).
  - In-App Purchasing page: Store Options (Auto Login / Update, Test Store) and **ONE store Overrides**, which saves a
    different ONE store product ID as the catalog's `OneStore` store ID and marks legacy monthly (`auto`) products.
- Sample for the standard Unity IAP flow.
