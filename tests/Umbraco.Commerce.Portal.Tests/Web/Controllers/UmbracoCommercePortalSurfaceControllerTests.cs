using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Moq;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Commerce.Core.Api;
using Umbraco.Commerce.Portal.Services;
using Umbraco.Commerce.Portal.Web.Controllers;

namespace Umbraco.Commerce.Portal.Tests.Web.Controllers;

public sealed class UmbracoCommercePortalSurfaceControllerTests : IDisposable
{
    private readonly UmbracoCommercePortalSurfaceController _controller;

    public UmbracoCommercePortalSurfaceControllerTests()
    {
        _controller = new UmbracoCommercePortalSurfaceController(
            Mock.Of<IUmbracoContextAccessor>(),
            Mock.Of<IUmbracoDatabaseFactory>(),
            null!,
            AppCaches.NoCache,
            Mock.Of<IProfilingLogger>(),
            Mock.Of<IPublishedUrlProvider>(),
            Mock.Of<IMemberSignInManager>(),
            Mock.Of<IMemberManager>(),
            Mock.Of<IMemberService>(),
            Mock.Of<IUmbracoCommerceApi>(),
            null!,
            null!);

        // A real URL helper, so the local URL check is the framework's own.
        _controller.Url = new UrlHelper(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()));
    }

    public void Dispose() => _controller.Dispose();

    [Theory]
    [InlineData("/")]
    [InlineData("/shop/")]
    [InlineData("/shop/my-account?tab=1")]
    public void RedirectToLocalUrl_WhenTheUrlIsLocal_RedirectsToIt(string url)
    {
        var result = Assert.IsType<LocalRedirectResult>(_controller.RedirectToLocalUrl(url));

        Assert.Equal(url, result.Url);
    }

    [Theory]
    [InlineData("https://example.org/")]
    [InlineData("http://example.org/shop")]
    [InlineData("//example.org/shop")]
    [InlineData("/\\example.org")]
    [InlineData("javascript:alert(1)")]
    [InlineData("shop/my-account")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void RedirectToLocalUrl_WhenTheUrlIsNotLocal_DoesNotRedirect(string? url)
        => Assert.Null(_controller.RedirectToLocalUrl(url));
}
