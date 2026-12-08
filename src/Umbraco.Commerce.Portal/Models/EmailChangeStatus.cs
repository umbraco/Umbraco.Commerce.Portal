namespace Umbraco.Commerce.Portal.Models;

/// <summary>
/// The outcome of asking to change a member's email address.
/// </summary>
public enum EmailChangeRequestStatus
{
    /// <summary>
    /// The address is the one the member already has; nothing was sent.
    /// </summary>
    Unchanged,

    /// <summary>
    /// A confirmation link was sent to the new address. The member's email changes once it's used.
    /// </summary>
    ConfirmationSent,

    /// <summary>
    /// Another member or customer of the store already uses the email address.
    /// </summary>
    EmailInUse,

    /// <summary>
    /// The confirmation email couldn't be sent.
    /// </summary>
    SendFailed,
}

/// <summary>
/// The outcome of confirming a member's new email address.
/// </summary>
public enum EmailChangeStatus
{
    /// <summary>
    /// The member and customer now use the new email address.
    /// </summary>
    Success,

    /// <summary>
    /// The link is invalid or has expired.
    /// </summary>
    InvalidOrExpiredLink,

    /// <summary>
    /// Another member or customer of the store has taken the email address in the meantime.
    /// </summary>
    EmailInUse,
}
