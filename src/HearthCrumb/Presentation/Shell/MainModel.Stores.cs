using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Services;

namespace HearthCrumb.Presentation;

/// <summary>
/// Stores (003) part of the shell model: <see cref="StoreName"/> feeds the header StoreChip (<c>Main.StoreChip</c>) and
/// updates whenever the Pickup Store changes (<see cref="PickupStoreChangedMessage"/>). US-STORE-02.
/// </summary>
/// <remarks>
/// MainModel is shared by Stores and Cart, so this part declares no constructor (a second primary constructor would
/// collide). The services come from <see cref="AttachStoreServices"/>, called by <c>PickupStoreStartupTask</c> before
/// Main is shown.
/// </remarks>
public partial record MainModel
{
    private static IServiceProvider? s_storeServices;

    private readonly Signal _pickupStoreChanged = new();
    private IFeed<string>? _storeName;
    private bool _storeMessagesSubscribed;

    /// <summary>The Pickup Store name; None (chip shows "Choose store") when there is none. STORE-FR-005.</summary>
    public IFeed<string> StoreName => _storeName ??= Feed.Async(LoadStoreNameAsync, _pickupStoreChanged);

    internal static void AttachStoreServices(IServiceProvider services) => s_storeServices = services;

    private async ValueTask<string> LoadStoreNameAsync(CancellationToken ct)
    {
        if (s_storeServices is not { } services) return null!;
        if (!_storeMessagesSubscribed)
        {
            _storeMessagesSubscribed = true;
            services.GetRequiredService<IMessenger>()
                .Register<MainModel, PickupStoreChangedMessage>(this, static (model, _) => model._pickupStoreChanged.Raise());
        }

        var store = await services.GetRequiredService<IPickupStoreService>().GetPickupStoreAsync(ct);
        return store?.Name!;
    }
}
