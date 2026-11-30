using System;
using Umbraco.Cms.Core.Models;
using Umbraco.Commerce.Portal.Models;

namespace Umbraco.Commerce.Portal.Extensions;

public static class PortalMemberExtensions
{
    public static AccountModel ToAccountModel(this IMember member)
    {
        ArgumentNullException.ThrowIfNull(member, nameof(member));
        return new AccountModel
        {
#pragma warning disable CS0618 // Still filled in for consumers that read the obsolete property
            Id = member.Key,
#pragma warning restore CS0618
            Email = member.Email,
            FirstName = member.GetValue<string>(UmbracoCommercePortalConstants.ContentTypes.MemberTypeAliases.FirstName) ?? string.Empty,
            LastName = member.GetValue<string>(UmbracoCommercePortalConstants.ContentTypes.MemberTypeAliases.LastName) ?? string.Empty,
        };
    }

    public static BillingInformationModel ToBillingInformationModel(this IMember member)
    {
        ArgumentNullException.ThrowIfNull(member, nameof(member));
        return new BillingInformationModel
        {
#pragma warning disable CS0618 // Still filled in for consumers that read the obsolete property
            Id = member.Key,
#pragma warning restore CS0618
            Country = member.GetValue<string>(UmbracoCommercePortalConstants.ContentTypes.MemberTypeAliases.Country) ?? string.Empty,
            Street = member.GetValue<string>(UmbracoCommercePortalConstants.ContentTypes.MemberTypeAliases.Street) ?? string.Empty,
            City = member.GetValue<string>(UmbracoCommercePortalConstants.ContentTypes.MemberTypeAliases.City) ?? string.Empty,
            State = member.GetValue<string>(UmbracoCommercePortalConstants.ContentTypes.MemberTypeAliases.State) ?? string.Empty,
            ZipCode = member.GetValue<string>(UmbracoCommercePortalConstants.ContentTypes.MemberTypeAliases.ZipCode) ?? string.Empty,
        };
    }
}
