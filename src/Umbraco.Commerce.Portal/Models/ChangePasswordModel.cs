using System;
using System.ComponentModel.DataAnnotations;

namespace Umbraco.Commerce.Portal.Models;

public class ChangePasswordModel
{
    [Obsolete("No longer used; the signed-in member is used. Will be removed in v20.0.0")]
    public Guid MemberKey { get; set; }

    [Required]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;
}
