using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Options;

public sealed class AiConversationOptions
{
    public const string SectionName = "AiConversations";

    public bool Enabled { get; set; }

    [Range(1, 10000)]
    public int MaximumConversationsPerWorkspaceAccount
    { get; set; } = 500;

    [Range(2, 5000)]
    public int MaximumMessagesPerConversation
    { get; set; } = 500;

    [Range(1, 3650)]
    public int RetentionDays
    { get; set; } = 365;

    [Range(5, 300)]
    public int GenerationTimeoutSeconds
    { get; set; } = 90;

    public bool StreamingEnabled { get; set; } = false;

    public bool BusinessContextEnabled { get; set; } = false;

    [Range(1, 100000)]
    public int MaximumDailyGenerationsPerAccount
    { get; set; } = 100;

    [Range(1, 1000000)]
    public int MaximumDailyGenerationsPerWorkspace
    { get; set; } = 500;


    public bool UsageMaintenanceEnabled { get; set; } = false;
}
