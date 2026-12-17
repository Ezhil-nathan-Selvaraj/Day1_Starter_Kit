using PatientOnLine.Api.Models;
using PatientOnLine.Api.Services;
using Xunit;

namespace PatientOnLine.Api.Tests;

public class TriageEvalTests
{
    private readonly TriageService _svc = new();

    [Theory]
    [InlineData("sync fails", "PatientOnLine not syncing therapy data, offline", "Data Sync", "High", 85)]
    [InlineData("sync delayed", "sync delayed 6 hours", "Data Sync", "High", 85)]
    [InlineData("dose mismatch", "Prescription dialysate volume mismatch", "Prescription", "Critical", 95)]
    [InlineData("dose issue", "dose mismatch between monitor and PatientOnLine", "Prescription", "Critical", 95)]
    [InlineData("volume issue", "dialysate volume issue", "Prescription", "Critical", 95)]
    [InlineData("crash", "app crash on startup", "Performance", "Medium", 60)]
    [InlineData("freeze", "screen freeze, slow response", "Performance", "Medium", 60)]
    [InlineData("login fails", "login fails on mobile", "General", "Low", 30)]
    [InlineData("report", "report download inquiry", "General", "Low", 30)]
    [InlineData("sync and prescription", "sync issue with prescription", "Data Sync", "High", 85)]
    public void GoldenCase(string title, string description, string category, string severity, int score)
    {
        var result = _svc.Triage(new SupportTicketDto
        {
            TicketId = "T-EVAL", PatientId = "P-1001",
            Title = title, Description = description, Product = "PatientOnLine"
        });
        Assert.Equal(category, result.Category);
        Assert.Equal(severity, result.Severity);
        Assert.Equal(score, result.PriorityScore);
        Assert.True(result.RequiresHumanApproval);
    }
}
