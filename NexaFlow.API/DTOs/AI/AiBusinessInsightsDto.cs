namespace NexaFlow.API.DTOs.AI;

public sealed record AiBusinessMetricDto(
    string Key,
    string Label,
    decimal Value,
    string Unit);

public sealed record AiBusinessChartPointDto(
    string Label,
    decimal Value);

public sealed record AiBusinessChartDto(
    string Key,
    string Title,
    string Unit,
    IReadOnlyList<AiBusinessChartPointDto> Points);

public sealed record AiBusinessInsightsDto(
    DateTime GeneratedAt,
    string Source,
    IReadOnlyList<AiBusinessMetricDto> Metrics,
    IReadOnlyList<AiBusinessChartDto> Charts,
    IReadOnlyList<string> Findings,
    IReadOnlyList<string> Limitations);
