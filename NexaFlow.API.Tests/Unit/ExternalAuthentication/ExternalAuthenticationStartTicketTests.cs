using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationStartTicketTests
{
    private static ExternalAuthenticationStartTicketService CreateService()
    {
        var protector = new EphemeralDataProtectionProvider()
            .CreateProtector("NexaFlow.ExternalAuthentication.StartTicket.v1")
            .ToTimeLimitedDataProtector();

        return new ExternalAuthenticationStartTicketService(
            protector,
            new ExternalAuthenticationTokenService());
    }

    private static ExternalAuthenticationStartTicket CreateTicket()
    {
        return new ExternalAuthenticationStartTicket(
            Guid.NewGuid(),
            ExternalAuthenticationProviders.Google,
            new ExternalAuthenticationTokenService().Generate(),
            ExternalAuthenticationPurpose.SignIn,
            false,
            "/dashboard");
    }

    [Fact]
    public void Protect_ValidTicket_RoundTrips()
    {
        var service = CreateService();
        var ticket = CreateTicket();

        var protectedTicket = service.Protect(ticket);

        Assert.True(service.TryUnprotect(protectedTicket, out var restored));
        Assert.Equal(ticket, restored);
    }

    [Fact]
    public void TryUnprotect_TamperedTicket_ReturnsFalse()
    {
        var service = CreateService();
        var protectedTicket = service.Protect(CreateTicket());

        Assert.False(
            service.TryUnprotect(protectedTicket + "tampered", out _));
    }

    [Fact]
    public void TryUnprotect_EmptyTicket_ReturnsFalse()
    {
        Assert.False(CreateService().TryUnprotect("", out _));
    }

    [Fact]
    public void TryUnprotect_OversizedTicket_ReturnsFalse()
    {
        Assert.False(
            CreateService().TryUnprotect(new string('A', 9000), out _));
    }

    [Fact]
    public void Protect_InvalidProvider_Throws()
    {
        var ticket = CreateTicket() with { Provider = "Unknown" };

        Assert.Throws<ArgumentException>(
            () => CreateService().Protect(ticket));
    }

    [Fact]
    public void Protect_InvalidReturnPath_Throws()
    {
        var ticket = CreateTicket() with { ReturnPath = "//evil.example" };

        Assert.Throws<ArgumentException>(
            () => CreateService().Protect(ticket));
    }

    [Fact]
    public void Protect_LinkAccountWithRememberMe_Throws()
    {
        var ticket = CreateTicket() with
        {
            Purpose = ExternalAuthenticationPurpose.LinkAccount,
            RememberMe = true
        };

        Assert.Throws<ArgumentException>(
            () => CreateService().Protect(ticket));
    }
}
