using Moq;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Core.Templates;
using Umbraco.Cms.Web.Common;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Infrastructure.PublishedCache;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common;

namespace Umbraco.Commerce.Portal.Tests.Web.Controllers;

internal static class ControllerTestHelpers
{
    public static UmbracoHelper CreateUmbracoHelper()
    {
        var dictionaryFactory = new Mock<ICultureDictionaryFactory>();
        dictionaryFactory.Setup(x => x.CreateDictionary(It.IsAny<System.Globalization.CultureInfo>())).Returns(Mock.Of<ICultureDictionary>());
        return new UmbracoHelper(
            dictionaryFactory.Object,
            Mock.Of<IUmbracoComponentRenderer>(),
            Mock.Of<IPublishedContentQuery>());
    }

    public static IUmbracoContextAccessor ContextAccessor => Mock.Of<IUmbracoContextAccessor>();

    public static IUmbracoDatabaseFactory DatabaseFactory => Mock.Of<IUmbracoDatabaseFactory>();

    public static ServiceContext ServiceCtx => null!;

    public static AppCaches Caches => AppCaches.Disabled;

    public static IProfilingLogger Logger => Mock.Of<IProfilingLogger>();

    public static IPublishedUrlProvider UrlProvider => Mock.Of<IPublishedUrlProvider>();
}
