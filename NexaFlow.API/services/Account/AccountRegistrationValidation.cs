using System.ComponentModel.DataAnnotations;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Services.Account;

public static class AccountRegistrationValidation
{
    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var value = email.Trim();

        return value.Length <= 254 &&
            !value.Any(character =>
                char.IsWhiteSpace(character) ||
                char.IsControl(character)) &&
            new EmailAddressAttribute().IsValid(value);
    }

    public static bool IsValidPassword(string? password)
    {
        return password is not null &&
            password.Length is >= 14 and <= 128 &&
            password.Distinct().Count() >= 4 &&
            !string.IsNullOrWhiteSpace(password) &&
            !password.Any(char.IsControl);
    }

    public static bool IsValidDisplayName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name) &&
            name.Trim().Length <= 100 &&
            !name.Any(char.IsControl);
    }

    public const string DefaultWorkspaceName = "My Workspace";

    public static bool IsValidWorkspaceName(string? name)
    {
        return name is null ||
            (name.Length <= 120 &&
             !name.Any(char.IsControl));
    }

    public static string NormalizeWorkspaceName(string? name)
    {
        if (!IsValidWorkspaceName(name))
        {
            throw new ArgumentException(
                "Invalid workspace name.",
                nameof(name));
        }

        return string.IsNullOrWhiteSpace(name)
            ? DefaultWorkspaceName
            : name.Trim();
    }

    public static bool IsValidRequest(RegisterRequestDto? request)
    {
        return request is not null &&
            IsValidEmail(request.Email) &&
            IsValidPassword(request.Password) &&
            IsValidDisplayName(request.DisplayName) &&
            string.Equals(
                request.Password,
                request.ConfirmPassword,
                StringComparison.Ordinal) &&
            IsValidWorkspaceName(request.WorkspaceName);
    }
}
