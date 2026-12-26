namespace NexaFlow.API.DTOs.Search;

public sealed record GlobalSearchResultDto(
    string Category,
    int Id,
    string Title,
    string Description,
    int Score);
