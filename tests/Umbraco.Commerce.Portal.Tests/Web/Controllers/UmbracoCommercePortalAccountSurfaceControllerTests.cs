using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Commerce.Portal.Models;
using Umbraco.Commerce.Portal.Web.Controllers;
using static Umbraco.Commerce.Portal.Tests.Web.Controllers.ControllerTestHelpers;

#pragma warning disable CS0618 // The obsolete member ids are exercised on purpose

namespace Umbraco.Commerce.Portal.Tests.Web.Controllers;

public class UmbracoCommercePortalAccountSurfaceControllerTests
{
    private static readonly Guid SignedInKey = Guid.NewGuid();
    private static readonly Guid PostedKey = Guid.NewGuid();

    private readonly Mock<IMemberService> _memberService = new();
    private readonly Mock<IMemberManager> _memberManager = new();
    private readonly Mock<IMember> _signedInMember = new();
    private readonly Mock<IMember> _postedMember = new();

    public UmbracoCommercePortalAccountSurfaceControllerTests()
    {
        _signedInMember.SetupAllProperties();
        _signedInMember.Object.Email = "signed.in@example.com";
        _signedInMember.SetupGet(x => x.Key).Returns(SignedInKey);
        _postedMember.SetupAllProperties();
        _postedMember.Object.Email = "posted@example.com";

        _memberService.Setup(x => x.GetById(SignedInKey)).Returns(_signedInMember.Object);
        _memberService.Setup(x => x.GetById(PostedKey)).Returns(_postedMember.Object);

        var identity = MemberIdentityUser.CreateNew("signed.in@example.com", "signed.in@example.com", "portalMember", true, "Signed In");
        identity.Key = SignedInKey;
        _memberManager.Setup(x => x.GetCurrentMemberAsync()).ReturnsAsync(identity);
    }

    [Fact]
    public void Controller_WhenInspected_RequiresASignedInMember()
        => Assert.NotNull(typeof(UmbracoCommercePortalAccountSurfaceController).GetCustomAttribute<UmbracoMemberAuthorizeAttribute>());

    [Theory]
    [InlineData(nameof(UmbracoCommercePortalAccountSurfaceController.UpdateAccount))]
    [InlineData(nameof(UmbracoCommercePortalAccountSurfaceController.UpdateBillingInformation))]
    [InlineData(nameof(UmbracoCommercePortalAccountSurfaceController.ChangePassword))]
    public void Action_WhenInspected_IsAnAntiForgeryPostWithAFormRouteString(string actionName)
    {
        MethodInfo action = typeof(UmbracoCommercePortalAccountSurfaceController).GetMethod(actionName)!;

        Assert.NotNull(action.GetCustomAttribute<HttpPostAttribute>());
        Assert.NotNull(action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
        Assert.NotNull(action.GetCustomAttribute<ValidateUmbracoFormRouteStringAttribute>());
    }

    [Theory]
    [InlineData(typeof(AccountModel), "Id")]
    [InlineData(typeof(BillingInformationModel), "Id")]
    [InlineData(typeof(ChangePasswordModel), "MemberKey")]
    public void FormModel_WhenInspected_HasNoUsableMemberId(Type model, string property)
        => Assert.NotNull(model.GetProperty(property)!.GetCustomAttribute<ObsoleteAttribute>());

    [Fact]
    public async Task UpdateAccount_ChangesTheSignedInMember_NotThePostedId()
    {
        var controller = CreateController();

        await controller.UpdateAccount(new AccountModel { Id = PostedKey, FirstName = "First", LastName = "Last" });

        _memberService.Verify(x => x.Save(_signedInMember.Object, It.IsAny<int>()), Times.Once);
        _memberService.Verify(x => x.Save(_postedMember.Object, It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAccount_PostedEmail_DoesNotChangeTheMembersEmail()
    {
        var controller = CreateController();

        await controller.UpdateAccount(new AccountModel { Email = "changed@example.com", FirstName = "First", LastName = "Last" });

        Assert.Equal("signed.in@example.com", _signedInMember.Object.Email);
        _memberService.Verify(x => x.Save(_signedInMember.Object, It.IsAny<int>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAccount_NoEmailPosted_StillSaves()
    {
        var controller = CreateController();
        controller.ModelState.AddModelError("accountModel.Email", "The Email field is required.");

        await controller.UpdateAccount(new AccountModel { FirstName = "First", LastName = "Last" });

        _memberService.Verify(x => x.Save(_signedInMember.Object, It.IsAny<int>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAccount_NoSignedInMember_ChangesNothing()
    {
        _memberManager.Setup(x => x.GetCurrentMemberAsync()).ReturnsAsync((MemberIdentityUser?)null);
        var controller = CreateController();

        IActionResult result = await controller.UpdateAccount(new AccountModel { Id = PostedKey, FirstName = "First", LastName = "Last" });

        Assert.IsType<ForbidResult>(result);
        _memberService.Verify(x => x.Save(It.IsAny<IMember>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task UpdateBillingInformation_ChangesTheSignedInMember_NotThePostedId()
    {
        var controller = CreateController();

        await controller.UpdateBillingInformation(new BillingInformationModel
        {
            Id = PostedKey,
            Country = "DK",
            Street = "Street",
            City = "City",
            State = "State",
            ZipCode = "1000",
        });

        _memberService.Verify(x => x.Save(_signedInMember.Object, It.IsAny<int>()), Times.Once);
        _memberService.Verify(x => x.Save(_postedMember.Object, It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ChangePassword_ChangesThePasswordOfTheCurrentMember_WithoutSeparateCredentialCheck()
    {
        _memberManager.Setup(x => x.ValidatePasswordAsync("new")).ReturnsAsync(IdentityResult.Success);
        _memberManager
            .Setup(x => x.ChangePasswordAsync(It.Is<MemberIdentityUser>(u => u.Key == SignedInKey), "current", "new"))
            .ReturnsAsync(IdentityResult.Success);
        var controller = CreateController();

        await controller.ChangePassword(new ChangePasswordModel { MemberKey = PostedKey, CurrentPassword = "current", NewPassword = "new" });

        _memberManager.Verify(x => x.ChangePasswordAsync(It.Is<MemberIdentityUser>(u => u.Key == SignedInKey), "current", "new"), Times.Once);
        _memberManager.Verify(x => x.ValidateCredentialsAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _memberService.Verify(x => x.GetById(PostedKey), Times.Never);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_ReportsTheCurrentPasswordAsIncorrect()
    {
        _memberManager.Setup(x => x.ValidatePasswordAsync("new")).ReturnsAsync(IdentityResult.Success);
        _memberManager
            .Setup(x => x.ChangePasswordAsync(It.IsAny<MemberIdentityUser>(), "wrong", "new"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "PasswordMismatch", Description = "Incorrect password." }));
        var controller = CreateController();

        await controller.ChangePassword(new ChangePasswordModel { CurrentPassword = "wrong", NewPassword = "new" });

        Assert.True(controller.ModelState.ContainsKey("CurrentPassword"));
        Assert.False(controller.ModelState.ContainsKey("NewPassword"));
    }

    [Fact]
    public async Task ChangePassword_OtherFailure_ShowsTheErrorsOnTheNewPassword()
    {
        _memberManager.Setup(x => x.ValidatePasswordAsync("new")).ReturnsAsync(IdentityResult.Success);
        _memberManager
            .Setup(x => x.ChangePasswordAsync(It.IsAny<MemberIdentityUser>(), "current", "new"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "Other", Description = "Something else." }));
        var controller = CreateController();

        await controller.ChangePassword(new ChangePasswordModel { CurrentPassword = "current", NewPassword = "new" });

        Assert.Equal("Something else.", controller.ModelState["NewPassword"]!.Errors.Single().ErrorMessage);
        Assert.False(controller.ModelState.ContainsKey("CurrentPassword"));
    }

    private UmbracoCommercePortalAccountSurfaceController CreateController()
        => new(
            ContextAccessor,
            DatabaseFactory,
            ServiceCtx,
            Caches,
            Logger,
            UrlProvider,
            _memberService.Object,
            _memberManager.Object,
            CreateUmbracoHelper())
        {
            ControllerContext = new ControllerContext(new ActionContext(new DefaultHttpContext(), new Microsoft.AspNetCore.Routing.RouteData(), new ControllerActionDescriptor())),
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>()),
        };
}
