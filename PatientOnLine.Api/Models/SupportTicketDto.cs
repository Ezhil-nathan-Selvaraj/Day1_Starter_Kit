
namespace PatientOnLine.Api.Models;

public class SupportTicketDto
{
    public string? TicketId { get; set; }
    public string? PatientId { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Product { get; set; }
    public DateTime ReportedAt { get; set; }
    public string? Category { get; set; }
    public string? Severity { get; set; }  
}

public class TriageResultDto
{
    public string TicketId { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public int PriorityScore { get; set; }
    public string SuggestedOwner { get; set; } = string.Empty;
    public string DraftRca { get; set; } = string.Empty;
    public string RecommendedAction { get; set; } = string.Empty;
    public bool RequiresHumanApproval { get; set; } = true;
    public string TriageSource { get; set; } = "Rules";    public string AiModel { get; set; } = "Local-Rule-Based-Triage v1 (Simulates Azure OpenAI)";
    public string ResponsibleAiNote { get; set; } = "AI suggestion only - L3 human must approve before clinical action. IEC 62304 compliance.";
}
