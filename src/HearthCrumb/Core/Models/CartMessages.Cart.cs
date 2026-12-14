namespace HearthCrumb.Models;

/// <summary>
/// Published through <c>IMessenger</c> by <c>ICartService.AddLineAsync</c> after every add attempt (accepted or rejected),
/// so the global CartBadge can show the non-blocking "Added" confirmation or the limit reason. US-CART-01 S1, S4.
/// Accepted adds also publish <c>EntityMessage&lt;Cart&gt;</c> / <c>EntityMessage&lt;CartLine&gt;</c>.
/// </summary>
public sealed record CartAddAttemptedMessage(AddToCartRequest Request, CartMutationResult Result, CartLimits Limits);
