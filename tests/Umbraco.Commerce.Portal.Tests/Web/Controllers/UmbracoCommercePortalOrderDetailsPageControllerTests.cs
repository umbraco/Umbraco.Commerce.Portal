using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Logging;
using Moq;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Commerce.Core.Api;
using Umbraco.Commerce.Core.Models;
using Umbraco.Commerce.Portal.Tests.Services;
using Umbraco.Commerce.Portal.Web.Controllers;

namespace Umbraco.Commerce.Portal.Tests.Web.Controllers;

public class UmbracoCommercePortalOrderDetailsPageControllerTests
{
    private static readonly Guid StoreId = Guid.NewGuid();
    private static readonly Guid MemberKey = Guid.NewGuid();
    private const string MemberEmail = "member@example.com";

    private readonly Guid _orderId = Guid.NewGuid();
    private readonly Mock<IUmbracoCommerceApi> _commerceApi = new();
    private readonly Mock<IMemberManager> _memberManager = new();

    [Fact]
    public async Task Index_NoSignedInMember_DoesNotLoadTheOrder()
    {
        _memberManager.Setup(x => x.GetCurrentMemberAsync()).ReturnsAsync((MemberIdentityUser?)null);

        IActionResult result = await CreateController().Index();

        Assert.IsType<ForbidResult>(result);
        _commerceApi.Verify(x => x.GetOrderAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task Index_OrderOfAnotherMember_IsNotFound()
    {
        SignIn();
        _commerceApi.Setup(x => x.GetOrderAsync(_orderId)).ReturnsAsync(OrderFactory.Create(StoreId, Guid.NewGuid().ToString(), "other@example.com"));

        Assert.IsType<NotFoundObjectResult>(await CreateController().Index());
    }

    [Fact]
    public async Task Index_OrderOfAnotherStore_IsNotFound()
    {
        SignIn();
        _commerceApi.Setup(x => x.GetOrderAsync(_orderId)).ReturnsAsync(OrderFactory.Create(Guid.NewGuid(), MemberKey.ToString(), MemberEmail));

        Assert.IsType<NotFoundObjectResult>(await CreateController().Index());
    }

    [Fact]
    public async Task Index_UnknownOrder_IsNotFound()
    {
        SignIn();
        _commerceApi.Setup(x => x.GetOrderAsync(_orderId)).ReturnsAsync((OrderReadOnly?)null);

        Assert.IsType<NotFoundObjectResult>(await CreateController().Index());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Index_OwnOrder_IsNotRefused(bool byReference)
    {
        SignIn();
        OrderReadOnly order = byReference
            ? OrderFactory.Create(StoreId, MemberKey.ToString(), null)
            : OrderFactory.Create(StoreId, Guid.NewGuid().ToString(), MemberEmail);
        _commerceApi.Setup(x => x.GetOrderAsync(_orderId)).ReturnsAsync(order);
        TestController controller = CreateController();

        // Rendering the page needs a routed Umbraco request; getting that far means the order was accepted
        await Assert.ThrowsAnyAsync<Exception>(controller.Index);

        Assert.Same(order, controller.ViewData[UcpPortalOrderDetailsPageController.OrderViewDataKey]);
    }

    private void SignIn()
    {
        var member = MemberIdentityUser.CreateNew(MemberEmail, MemberEmail, "portalMember", true, "Member");
        member.Key = MemberKey;
        _memberManager.Setup(x => x.GetCurrentMemberAsync()).ReturnsAsync(member);
    }

    private TestController CreateController()
    {
        var controller = new TestController(_commerceApi.Object, _memberManager.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        controller.HttpContext.Request.QueryString = new QueryString($"?orderId={_orderId}");
        return controller;
    }

    private sealed class TestController(IUmbracoCommerceApi commerceApi, IMemberManager memberManager)
        : UcpPortalOrderDetailsPageController(
            Mock.Of<ILogger<UmbracoPageController>>(),
            Mock.Of<ICompositeViewEngine>(),
            commerceApi,
            memberManager)
    {
        internal override Guid GetCurrentStoreId() => StoreId;
    }
}
