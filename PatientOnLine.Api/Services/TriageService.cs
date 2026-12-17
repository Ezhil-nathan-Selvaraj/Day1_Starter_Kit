using PatientOnLine.Api.Models;

namespace PatientOnLine.Api.Services;

public class TriageService
{
    public TriageResultDto Triage(SupportTicketDto ticket)
    {
        var text = (ticket.Title + " " + ticket.Description).ToLowerInvariant();
        var result = new TriageResultDto { TicketId = ticket.TicketId ?? "" };

        if (text.Contains("sync") || text.Contains("offline"))
        {
            result.Category = "Data Sync"; result.Severity = "High"; result.PriorityScore = 85;
            result.SuggestedOwner = "L3 Engineering";
            result.DraftRca = "Possible network interruption or Service Bus failure. Check App Insights logs.";
            result.RecommendedAction = "Check Service Bus dead-letter queue + device connectivity logs.";
        }
        else if (text.Contains("prescription") || text.Contains("dose") || text.Contains("dialysate"))
        {
            result.Category = "Prescription"; result.Severity = "Critical"; result.PriorityScore = 95;
            result.SuggestedOwner = "L3 Engineering + Clinical";
            result.DraftRca = "Prescription mismatch may impact therapy. Requires clinical validation.";
            result.RecommendedAction = "Escalate to L3 + Clinical immediately. Do NOT auto-correct. Human approval mandatory.";
        }
        else if (text.Contains("crash") || text.Contains("freeze") || text.Contains("slow"))
        {
            result.Category = "Performance"; result.Severity = "Medium"; result.PriorityScore = 60;
            result.SuggestedOwner = "L2 Support";
            result.DraftRca = "Performance degradation - check CPU, EF query, SQL blocking.";
            result.RecommendedAction = "Collect App Insights telemetry, check slow queries.";
        }
        else
        {
            result.Category = "General"; result.Severity = "Low"; result.PriorityScore = 30;
            result.SuggestedOwner = "L1 Support";
            result.DraftRca = "General inquiry - needs manual review.";
            result.RecommendedAction = "Route to L1 for initial triage.";
        }
        result.RequiresHumanApproval = true;
        return result;
    }
}
