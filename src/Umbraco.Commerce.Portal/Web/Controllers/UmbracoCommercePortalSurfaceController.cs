using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common;
using Umbraco.Cms.Web.Common.Models;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Cms.Web.Website.Controllers;
using Umbraco.Commerce.Common.Events;
using Umbraco.Commerce.Core.Api;
using Umbraco.Commerce.Portal.Events;
using Umbraco.Commerce.Portal.Extensions;
using Umbraco.Commerce.Portal.Models;
using Umbraco.Commerce.Portal.Services;
using Umbraco.Extensions;

namespace Umbraco.Commerce.Portal.Web.Controllers;

public class UmbracoCommercePortalSurfaceController : SurfaceController
{
    private readonly IMemberSignInManager _signInManager;
    private readonly IMemberManager _memberManager;
    private readonly IMemberService _memberService;
    private readonly IUmbracoCommerceApi _commerceApi;
    private readonly PortalCustomerService _portalCustomerService;
    private readonly UmbracoHelper _umbracoHelper;

    [ActivatorUtilitiesConstructor]
    public UmbracoCommercePortalSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberSignInManager signInManager,
        IMemberManager memberManager,
        IMemberService memberService,
        IUmbracoCommerceApi commerceApi,
        PortalCustomerService portalCustomerService,
        UmbracoHelper umbracoHelper)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _signInManager = signInManager;
        _memberManager = memberManager;
        _memberService = memberService;
        _commerceApi = commerceApi;
        _portalCustomerService = portalCustomerService;
        _umbracoHelper = umbracoHelper;
    }

    [Obsolete("Use the constructor that takes PortalCustomerService. Will be removed in v21.0.0")]
    public UmbracoCommercePortalSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberSignInManager signInManager,
        IMemberManager memberManager,
        IMemberService memberService,
        IUmbracoCommerceApi commerceApi,
        UmbracoHelper umbracoHelper)
        : this(
            umbracoContextAccessor,
            databaseFactory,
            services,
            appCaches,
            profilingLogger,
            publishedUrlProvider,
            signInManager,
            memberManager,
            memberService,
            commerceApi,
            StaticServiceProvider.Instance.GetRequiredService<PortalCustomerService>(),
            umbracoHelper)
    {
    }

    [HttpPost]
    public async Task<IActionResult> Login(Models.LoginModel loginModel)
    {
        ArgumentNullException.ThrowIfNull(loginModel);

        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        var member = _memberService.GetByEmail(loginModel.Email);

        Microsoft.AspNetCore.Identity.SignInResult signInResult = await _signInManager.PasswordSignInAsync(
            member != null ? member.Username : loginModel.Email,
            loginModel.Password,
            loginModel.RememberMe,
            lockoutOnFailure: true);

        if (signInResult.Succeeded)
        {
            var store = CurrentPage.GetStore();
            var myAccountPage = CurrentPage.GetPortalContainerPage(UmbracoCommercePortalConstants.ContentTypes.Aliases.PortalMyAccountPage, null);

            await EventBus.DispatchAsync(new OnLoginNotification(member, store.Id));

            TempData["LoginSuccess"] = true;

            return Redirect(myAccountPage.Url());
        }

        if (signInResult.IsLockedOut)
        {
            ModelState.AddModelError(
                "loginModel",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.MemberLockedOut.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.MemberLockedOut.DefaultValue));
        }
        else if (signInResult.IsNotAllowed)
        {
            ModelState.AddModelError(
                "loginModel",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.MemberNotAllowed.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.MemberNotAllowed.DefaultValue));
        }
        else
        {
            ModelState.AddModelError(
                "loginModel",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidUsernameOrPassword.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidUsernameOrPassword.DefaultValue));
        }

        return CurrentUmbracoPage();
    }

    [HttpPost]
    public async Task<IActionResult> Logout(PostRedirectModel logoutModel)
    {
        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        var member = await _portalCustomerService.GetCurrentMemberAsync();
        if (HttpContext.User.Identity?.IsAuthenticated ?? false)
        {
            await _signInManager.SignOutAsync();
        }

        var store = CurrentPage.GetStore();
        await EventBus.DispatchAsync(new OnLogoutNotification(member, store.Id));

        TempData["LogoutSuccess"] = true;

        return RedirectToLocalUrl(logoutModel.RedirectUrl) ?? RedirectToCurrentUmbracoPage();
    }

    /// <summary>
    /// Redirects to the given URL only when it's a local URL of this site; otherwise returns <c>null</c>.
    /// </summary>
    internal IActionResult? RedirectToLocalUrl(string? url)
        => !string.IsNullOrWhiteSpace(url) && Url.IsLocalUrl(url) ? LocalRedirect(url) : null;

    [HttpPost]
    public async Task<IActionResult> ResetPassword(ResetPasswordModel resetPasswordModel)
    {
        ArgumentNullException.ThrowIfNull(resetPasswordModel);

        if (string.IsNullOrEmpty(resetPasswordModel.Email))
        {
            ModelState.AddModelError(
                "memberData",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.NotAMember.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.NotAMember.DefaultValue));
            return CurrentUmbracoPage();
        }

        // Always show success regardless of whether the email exists to prevent email enumeration
        var user = await _memberManager.FindByEmailAsync(resetPasswordModel.Email);
        if (user != null)
        {
            var member = _memberService.GetByEmail(resetPasswordModel.Email);
            var store = CurrentPage.GetStore();

            var resetToken = await _memberManager.GeneratePasswordResetTokenAsync(user);

            var template = await _commerceApi.GetEmailTemplateAsync(
                CurrentPage.GetStore().Id,
                UmbracoCommercePortalConstants.EmailTemplates.ResetPasswordEmailTemplate.Key);
            await _commerceApi.SendEmailAsync(
                template,
                new EmailModel(member.Name, $"{CurrentPage.Url(mode: Umbraco.Cms.Core.Models.PublishedContent.UrlMode.Absolute)}?memberId={member.Key}&token={Uri.EscapeDataString(resetToken)}", store.Id),
                member.Email,
                "en-US");
        }

        TempData["Success"] = _umbracoHelper.GetDictionaryValueOrDefault(
            UmbracoCommercePortalConstants.Localization.AuthEntries.ResetPasswordEmailSent.Key,
            UmbracoCommercePortalConstants.Localization.AuthEntries.ResetPasswordEmailSent.DefaultValue);

        return CurrentUmbracoPage();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePassword(UpdatePasswordModel updatePasswordModel)
    {
        ArgumentNullException.ThrowIfNull(updatePasswordModel);

        if (updatePasswordModel.MemberId == Guid.Empty || string.IsNullOrEmpty(updatePasswordModel.Token))
        {
            ModelState.AddModelError(
                "memberReference",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.DefaultValue));
            return CurrentUmbracoPage();
        }

        var member = _memberService.GetById(updatePasswordModel.MemberId);
        if (member == null)
        {
            ModelState.AddModelError(
                "memberReference",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.DefaultValue));
            return CurrentUmbracoPage();
        }

        var user = await _memberManager.FindByEmailAsync(member.Email);
        if (user == null)
        {
            ModelState.AddModelError(
                "memberReference",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.DefaultValue));
            return CurrentUmbracoPage();
        }

        var result = await _memberManager.ResetPasswordAsync(user, updatePasswordModel.Token, updatePasswordModel.Password);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                "memberReference",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.DefaultValue));
            return CurrentUmbracoPage();
        }

        TempData["UpdatePasswordSuccess"] = _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.PasswordUpdated.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.PasswordUpdated.DefaultValue);

        return CurrentUmbracoPage();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterMember(RegisterMemberModel registerModel)
    {
        ArgumentNullException.ThrowIfNull(registerModel);

        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        var name = $"{registerModel.FirstName} {registerModel.LastName}";
        MemberIdentityUser identityUser = MemberIdentityUser.CreateNew(
            registerModel.Email,
            registerModel.Email,
            UmbracoCommercePortalConstants.ContentTypes.Aliases.PortalMemberType,
            false,
            name);
        IdentityResult identityResult = await _memberManager.CreateAsync(
            identityUser,
            registerModel.Password);
        if (identityResult.Succeeded)
        {
            var member = _memberService.GetByEmail(registerModel.Email);

            // Assign portal member role
            _memberService.AssignRole(member.Username, UmbracoCommercePortalConstants.ContentTypes.Aliases.PortalMemberGroup);

            var store = CurrentPage.GetStore();

            // The member's profile lives on the store's customer, created or linked here.
            await _portalCustomerService.GetOrCreateCustomerAsync(store.Id, member, registerModel.FirstName, registerModel.LastName);

            var createdUser = await _memberManager.FindByEmailAsync(registerModel.Email);
            var confirmToken = await _memberManager.GenerateEmailConfirmationTokenAsync(createdUser);

            var template = await _commerceApi.GetEmailTemplateAsync(
                CurrentPage.GetStore().Id,
                UmbracoCommercePortalConstants.EmailTemplates.ConfirmMemberEmailTemplate.Key);
            var result = await _commerceApi.SendEmailAsync(
                template,
                new EmailModel(name, $"{CurrentPage.Url(mode: Umbraco.Cms.Core.Models.PublishedContent.UrlMode.Absolute)}?memberId={member.Key}&token={Uri.EscapeDataString(confirmToken)}", store.Id),
                registerModel.Email,
                "en-US");
            if (!result)
            {
                ModelState.AddModelError(
                    "memberEmail",
                    _umbracoHelper.GetDictionaryValueOrDefault(
                        UmbracoCommercePortalConstants.Localization.AuthEntries.FailedToSendConfirmationEmail.Key,
                        UmbracoCommercePortalConstants.Localization.AuthEntries.FailedToSendConfirmationEmail.DefaultValue));
                return CurrentUmbracoPage();
            }

            TempData["Success"] = _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.MemberAccountCreated.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.MemberAccountCreated.DefaultValue);
        }
        else
        {
            foreach (var error in identityResult.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return CurrentUmbracoPage();
        }

        return CurrentUmbracoPage();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmMember(ConfirmMemberModel confirmMemberModel)
    {
        if (confirmMemberModel.MemberId == Guid.Empty || string.IsNullOrEmpty(confirmMemberModel.Token))
        {
            ModelState.AddModelError(
                "memberReference",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.DefaultValue));
            return CurrentUmbracoPage();
        }

        var member = _memberService.GetById(confirmMemberModel.MemberId);
        if (member == null)
        {
            ModelState.AddModelError(
                "memberReference",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.DefaultValue));
            return CurrentUmbracoPage();
        }

        var user = await _memberManager.FindByEmailAsync(member.Email);
        if (user == null)
        {
            ModelState.AddModelError(
                "memberReference",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.DefaultValue));
            return CurrentUmbracoPage();
        }

        var result = await _memberManager.ConfirmEmailAsync(user, confirmMemberModel.Token);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                "memberReference",
                _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.InvalidOrExpiredLink.DefaultValue));
            return CurrentUmbracoPage();
        }

        member.IsApproved = true;
        _memberService.Save(member);

        TempData["ConfirmMemberSuccess"] = _umbracoHelper.GetDictionaryValueOrDefault(
                    UmbracoCommercePortalConstants.Localization.AuthEntries.MemberConfirmed.Key,
                    UmbracoCommercePortalConstants.Localization.AuthEntries.MemberConfirmed.DefaultValue);

        return CurrentUmbracoPage();
    }
}
