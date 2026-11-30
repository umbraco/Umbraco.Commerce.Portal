using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Commerce.Core.Api;
using Umbraco.Commerce.Core.Models;
using Umbraco.Commerce.Portal.Extensions;
using Umbraco.Commerce.Portal.Services;

namespace Umbraco.Commerce.Portal.Web.Controllers;

public class UcpPortalOrderDetailsPageController
    : UmbracoCommercePortalBaseController
{
    /// <summary>
    /// The key the loaded order is passed to the view under.
    /// </summary>
    internal const string OrderViewDataKey = "UmbracoCommercePortal.Order";

    private readonly IMemberManager _memberManager;

    [ActivatorUtilitiesConstructor]
    public UcpPortalOrderDetailsPageController(
        ILogger<UmbracoPageController> logger,
        ICompositeViewEngine compositeViewEngine,
        IUmbracoCommerceApi commerceApi,
        IMemberManager memberManager)
        : base(logger, compositeViewEngine, commerceApi)
    {
        _memberManager = memberManager;
    }

    [Obsolete("Use the constructor that takes IMemberManager. Will be removed in v20.0.0")]
    public UcpPortalOrderDetailsPageController(ILogger<UmbracoPageController> logger, ICompositeViewEngine compositeViewEngine, IUmbracoCommerceApi commerceApi)
        : this(logger, compositeViewEngine, commerceApi, StaticServiceProvider.Instance.GetRequiredService<IMemberManager>())
    {
    }

    public override async Task<IActionResult> Index()
    {
        if (!HttpContext.Request.Query.TryGetValue("orderId", out var orderId)
            || !Guid.TryParse(orderId.ToString(), out var orderGuid))
        {
            return BadRequest("Missing Order ID");
        }

        MemberIdentityUser? member = await _memberManager.GetCurrentMemberAsync();
        if (member is null)
        {
            return Forbid();
        }

        OrderReadOnly? order = await CommerceApi.GetOrderAsync(orderGuid);
        if (order == null || !PortalOrderAccess.IsOrderOfMember(order, GetCurrentStoreId(), member.Key, member.Email))
        {
            return NotFound("Order not found");
        }

        ViewData[OrderViewDataKey] = order;

        return await base.Index();
    }

    internal virtual Guid GetCurrentStoreId() => CurrentPage!.GetStore().Id;
}
