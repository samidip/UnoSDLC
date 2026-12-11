Services that behave the same in Mock and Api modes (for example `PickupStoreService`, which persists the
choice in `IOfflineCache`). Register them in `ServiceCollectionExtensions.<Area>.cs` → `Add<Area>Shared`.
