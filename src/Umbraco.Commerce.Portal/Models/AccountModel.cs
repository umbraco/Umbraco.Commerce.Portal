using System;
using System.ComponentModel.DataAnnotations;

namespace Umbraco.Commerce.Portal.Models;

public class AccountModel
{
    [Obsolete("No longer used; the signed-in member is used. Will be removed in v20.0.0")]
    public Guid Id { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;
}

public class BillingInformationModel
{
    [Obsolete("No longer used; the signed-in member is used. Will be removed in v20.0.0")]
    public Guid Id { get; set; }

    [Required]
    public string Country { get; set; } = string.Empty;

    [Required]
    public string Street { get; set; } = string.Empty;

    [Required]
    public string City { get; set; } = string.Empty;

    [Required]
    public string State { get; set; } = string.Empty;

    [Required]
    public string ZipCode { get; set; } = string.Empty;
}
