using Microsoft.AspNetCore.Mvc;
using PatientOnLine.Api.Models;
using PatientOnLine.Api.Services;
namespace PatientOnLine.Api.Controllers;

[ApiController]
[Route("api/support")]
public class SupportController : ControllerBase
{
    private readonly TriageService _triage = new();

    [HttpPost("triage")]
    public ActionResult<TriageResultDto> Triage([FromBody] SupportTicketDto ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket.Description))
            return BadRequest("Description required");
        if (string.IsNullOrWhiteSpace(ticket.TicketId))
            ticket.TicketId = $"T-{Random.Shared.Next(1000, 9999)}";
        return Ok(_triage.Triage(ticket));
    }

    [HttpGet("triage/examples")]
    public ActionResult<IEnumerable<SupportTicketDto>> Examples()
    {
        return Ok(new[]
        {
            new SupportTicketDto { TicketId="T-1001", PatientId="P-1001", Title="PatientOnLine not syncing", Description="PatientOnLine not syncing therapy data for last 6 hours, offline", Product="PatientOnLine" },
            new SupportTicketDto { TicketId="T-1002", PatientId="P-1002", Title="Prescription dose mismatch", Description="Prescription dialysate volume mismatch between Therapy Monitor and PatientOnLine", Product="Therapy Monitor" },
        });
    }
}