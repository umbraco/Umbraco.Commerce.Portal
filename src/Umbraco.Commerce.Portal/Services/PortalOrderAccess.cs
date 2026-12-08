using System;
using Umbraco.Commerce.Core.Models;

namespace Umbraco.Commerce.Portal.Services;

internal static class PortalOrderAccess
{
    /// <summary>
    /// Whether the order is one of the member's finalized orders in the store. This mirrors how
    /// Order History selects orders: the customer reference or the customer email matches the
    /// member's email, and the member's key is accepted as a customer reference too.
    /// </summary>
    public static bool IsOrderOfMember(OrderReadOnly order, Guid storeId, Guid memberKey, string? memberEmail)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.StoreId != storeId || !order.IsFinalized)
        {
            return false;
        }

        var reference = order.CustomerInfo.CustomerReference;
        if (!string.IsNullOrWhiteSpace(reference)
            && string.Equals(reference, memberKey.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(memberEmail))
        {
            return false;
        }

        return string.Equals(reference, memberEmail, StringComparison.OrdinalIgnoreCase)
            || string.Equals(order.CustomerInfo.Email, memberEmail, StringComparison.OrdinalIgnoreCase);
    }
}
