using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.DTOs.Account;

public sealed class AccountDeactivationRequest
{
    [Required]
    [StringLength(256)]
    public string Password { get; set; } = string.Empty;

    [StringLength(64)]
    public string? Code { get; set; }

    public bool UseRecoveryCode { get; set; }

    public Guid? PasskeyCeremonyId { get; set; }

    public Fido2NetLib.AuthenticatorAssertionRawResponse?
        PasskeyAssertion
    { get; set; }

    public bool ConfirmDeactivation { get; set; }
}
