using System;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Commerce.Common.Validation;
using Umbraco.Commerce.Core.Api;
using Umbraco.Commerce.Core.Models;
using Umbraco.Commerce.Extensions;

namespace Umbraco.Commerce.Portal.Services;

internal static class PortalEmailTemplates
{
    /// <summary>
    /// Creates the confirm email address template in the store when it doesn't exist yet, so stores set up
    /// before the template was added get it the first time it's needed. An existing template is left as is.
    /// </summary>
    public static async Task EnsureConfirmEmailChangeTemplateAsync(IUmbracoCommerceApi commerceApi, Guid storeId, CancellationToken cancellationToken = default)
    {
        UmbracoCommercePortalConstants.EmailTemplates.EmailTemplate definition = UmbracoCommercePortalConstants.EmailTemplates.ConfirmEmailChangeEmailTemplate;

        if (await commerceApi.EmailTemplateExistsAsync(storeId, definition.Key))
        {
            return;
        }

        try
        {
            await commerceApi.Uow.ExecuteAsync(
                async uow =>
                {
                    EmailTemplate template = await EmailTemplate.CreateAsync(uow, storeId, definition.Key, definition.Name);

                    await template
                        .SetSubjectAsync("Confirm Email Address")
                        .SetSenderNameAsync("Umbraco Commerce Portal")
                        .SetSenderAddressAsync("portal@example.com")
                        .SetTemplateViewAsync(definition.TemplateView);

                    await commerceApi.SaveEmailTemplateAsync(template, cancellationToken);

                    uow.Complete();
                },
                cancellationToken);
        }
        catch (ValidationException)
        {
            // Aliases are unique per store. A parallel request can create the template between the check and
            // the save; that's fine as long as it exists now.
            if (!await commerceApi.EmailTemplateExistsAsync(storeId, definition.Key))
            {
                throw;
            }
        }
    }
}
