using System.Text.Json;

namespace NexaFlow.API.DTOs.Passkeys;

public sealed record AccountPasskeyEnrollmentOptionsResponse(
    Guid CeremonyId,
    JsonElement PublicKey);
