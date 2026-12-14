using System.ComponentModel.DataAnnotations;

namespace PatientOnLine.Api.Models;

public class SupportTicketRecord
{
    [Key]
    [MaxLength(20)]
    public string TicketId { get; set; } = string.Empty;

    [MaxLength(20)]
    public string PatientId { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Product { get; set; } = string.Empty;

    public DateTime ReportedAt { get; set; } = DateTime.UtcNow;

    // Triage result - stored so re-POST returns same result
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Severity { get; set; } = string.Empty;

    public int PriorityScore { get; set; }

    [MaxLength(100)]
    public string SuggestedOwner { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string DraftRca { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string RecommendedAction { get; set; } = string.Empty;

    public bool RequiresHumanApproval { get; set; } = true;
}
