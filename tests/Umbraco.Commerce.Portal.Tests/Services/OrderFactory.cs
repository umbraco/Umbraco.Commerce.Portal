using System.Reflection;
using Umbraco.Commerce.Core.Models;

namespace Umbraco.Commerce.Portal.Tests.Services;

/// <summary>
/// Builds <see cref="OrderReadOnly"/> instances, whose constructors are internal to Umbraco Commerce.
/// </summary>
internal static class OrderFactory
{
    public static OrderReadOnly Create(Guid storeId, string? customerReference, string? customerEmail, bool finalized = true)
    {
        var state = (OrderState)Activator.CreateInstance(typeof(OrderState), nonPublic: true)!;
        Set(typeof(StoreAggregateStateBase), nameof(StoreAggregateStateBase.StoreId), state, storeId);
        Set(typeof(OrderState), nameof(OrderState.CustomerReference), state, customerReference);
        Set(typeof(OrderState), nameof(OrderState.FinalizedDate), state, finalized ? DateTime.UtcNow : (DateTime?)null);
        if (customerEmail != null)
        {
            state.Properties.Add("email", new PropertyValue(customerEmail));
        }

        return (OrderReadOnly)Activator.CreateInstance(
            typeof(OrderReadOnly),
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            args: [state],
            culture: null)!;
    }

    private static void Set(Type declaringType, string name, object target, object? value)
        => declaringType.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.SetValue(target, value);
}
