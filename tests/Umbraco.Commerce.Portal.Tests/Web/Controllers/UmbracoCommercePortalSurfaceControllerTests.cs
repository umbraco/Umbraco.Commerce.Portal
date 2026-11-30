using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Moq;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Models;
using Umbraco.Cms.Web.Website.ActionResults;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Commerce.Core.Api;
using Umbraco.Commerce.Portal.Web.Controllers;
using static Umbraco.Commerce.Portal.Tests.Web.Controllers.ControllerTestHelpers;

namespace Umbraco.Commerce.Portal.Tests.Web.Controllers;

public class UmbracoCommercePortalSurfaceControllerTests
{
    [Fact]
    public async Task Logout_LocalRedirectUrl_RedirectsThere()
    {
        IActionResult result = await CreateController().Logout(new PostRedirectModel { RedirectUrl = "/shop/" });

        Assert.Equal("/shop/", Assert.IsType<LocalRedirectResult>(result).Url);
    }

    [Theory]
    [InlineData("https://other.example/path")]
    [InlineData("//other.example/path")]
    [InlineData("/\\other.example")]
    public async Task Logout_RedirectUrlOutsideTheSite_DoesNotRedirectThere(string redirectUrl)
    {
        IActionResult result = await CreateController().Logout(new PostRedirectModel { RedirectUrl = redirectUrl });

        Assert.IsType<RedirectToUmbracoPageResult>(result);
    }

    private TestController CreateController()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "member@example.com")])),
        };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ControllerActionDescriptor());
        return new TestController(
            Mock.Of<IMemberSignInManager>(),
            Mock.Of<IMemberManager>(),
            Mock.Of<IMemberService>(),
            Mock.Of<IUmbracoCommerceApi>(),
            CreateUmbracoHelper())
        {
            ControllerContext = new ControllerContext(actionContext),
            Url = new UrlHelper(actionContext),
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()),
        };
    }

    private sealed class TestController(
        IMemberSignInManager signInManager,
        IMemberManager memberManager,
        IMemberService memberService,
        IUmbracoCommerceApi commerceApi,
        Umbraco.Cms.Web.Common.UmbracoHelper umbracoHelper)
        : UmbracoCommercePortalSurfaceController(
            ControllerTestHelpers.ContextAccessor,
            ControllerTestHelpers.DatabaseFactory,
            ControllerTestHelpers.ServiceCtx,
            ControllerTestHelpers.Caches,
            ControllerTestHelpers.Logger,
            ControllerTestHelpers.UrlProvider,
            signInManager,
            memberManager,
            memberService,
            commerceApi,
            umbracoHelper)
    {
        protected override Umbraco.Cms.Core.Models.PublishedContent.IPublishedContent? CurrentPage { get; } = Mock.Of<Umbraco.Cms.Core.Models.PublishedContent.IPublishedContent>();

        internal override Task DispatchLogoutNotificationAsync(Umbraco.Cms.Core.Models.IMember? member) => Task.CompletedTask;
    }
}
