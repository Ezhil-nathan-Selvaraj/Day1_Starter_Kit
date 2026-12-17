using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatientOnLine.Api.Data;
using PatientOnLine.Api.Models;
using PatientOnLine.Api.Services;
using Microsoft.AspNetCore.RateLimiting;
namespace PatientOnLine.Api.Controllers;
using Microsoft.AspNetCore.Authorization;

[ApiController]
[Route("api/support")]
public class SupportController : ControllerBase
{
    private readonly PatientOnLineDbContext _context;
    private readonly TriageService _triage;
    private readonly ILogger<SupportController> _logger;
    private readonly RunbookService _runbooks;    private readonly ILlmTriageService _llm;

    public SupportController(PatientOnLineDbContext context, TriageService triage, ILogger<SupportController> logger, RunbookService runbooks, ILlmTriageService llm)
    {
        _context = context;
        _triage = triage;
        _logger = logger;
        _runbooks = runbooks;        _llm = llm;
    }
    [Authorize(Roles = "SupportAgent")]
    [HttpPost("triage")]
    [EnableRateLimiting("triage")]
    public async Task<ActionResult<TriageResultDto>> Triage([FromBody] SupportTicketDto ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket.Description))
            return ValidationProblem("Description is required");

        // Day 8: Validation — put it here
        if (string.IsNullOrWhiteSpace(ticket.PatientId))
            return BadRequest(new { error = "PatientId is required" });

        var allowed = new[] { "Low", "Medium", "High", "Critical" };
        if (!allowed.Contains(ticket.Severity, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = "Severity must be Low, Medium, High or Critical" });

        if (string.IsNullOrWhiteSpace(ticket.TicketId))
            ticket.TicketId = $"T-{Random.Shared.Next(1000, 9999)}";
        
        var sw = System.Diagnostics.Stopwatch.StartNew();
        // Idempotency: same TicketId -> return stored result, don't re-triage
        var existing = await _context.SupportTickets.FindAsync(ticket.TicketId);
        if (existing != null)
        {
            _logger.LogInformation("Triage duplicate TicketId={TicketId} Outcome=Duplicate", ticket.TicketId);
            return Ok(ToResult(existing));
        }

        var result = _triage.Triage(ticket);
        result.TriageSource = "Rules";
        if (result.Category == "General")
        {
            try
            {
                var llm = await _llm.TryTriageAsync(ticket.Title + " " + ticket.Description, HttpContext.RequestAborted);
                if (llm != null)
                {
                    var keyword = llm.Category == "Data Sync" ? "sync" : llm.Category == "Prescription" ? "prescription" : "slow";
                    result = _triage.Triage(new SupportTicketDto { TicketId = ticket.TicketId, Title = keyword, Description = keyword });
                    result.TriageSource = "Llm";
                    result.AiModel = "Mock-LLM v1 (Azure OpenAI interface)";
                }
            }
            catch (Exception ex)
            {
                result.TriageSource = "Fallback";
                _logger.LogWarning(ex, "LLM triage failed TicketId={TicketId} TriageSource=Fallback", ticket.TicketId);
            }
        }
        _logger.LogInformation("TriageSource={TriageSource} TicketId={TicketId} Category={Category}", result.TriageSource, ticket.TicketId, result.Category);

        var record = new SupportTicketRecord
        {
            TicketId = ticket.TicketId,
            PatientId = ticket.PatientId,
            Title = ticket.Title ?? "",
            Description = ticket.Description,
            Product = ticket.Product ?? "",
            ReportedAt = ticket.ReportedAt,
            Category = result.Category,
            Severity = result.Severity,
            PriorityScore = result.PriorityScore,
            SuggestedOwner = result.SuggestedOwner,
            DraftRca = result.DraftRca,
            RecommendedAction = result.RecommendedAction,
            RequiresHumanApproval = result.RequiresHumanApproval
        };

        _context.SupportTickets.Add(record);
        await _context.SaveChangesAsync();
        
        sw.Stop();
        _logger.LogInformation("Triage completed TicketId={TicketId} PatientId={PatientId} Severity={Severity} Category={Category} Priority={Priority} DurationMs={DurationMs} Outcome=Created",
            record.TicketId, record.PatientId, record.Severity, record.Category, record.PriorityScore, sw.ElapsedMilliseconds);
        return CreatedAtAction(nameof(GetTicket), new { ticketId = record.TicketId }, result);
    }

    [Authorize(Roles = "SupportAgent")]
    [HttpGet("triage/{ticketId}")]
    public async Task<ActionResult<TriageResultDto>> GetTicket(string ticketId)
    {
        var existing = await _context.SupportTickets.FindAsync(ticketId);
        if (existing == null) return NotFound(new { message = $"Ticket {ticketId} not found" });
        return Ok(ToResult(existing));
    }

    [Authorize(Roles = "SupportAgent")]
    [HttpGet("triage")]
    public async Task<IActionResult> GetAll([FromQuery] string? severity = null, [FromQuery] string? category = null)
    {
        var query = _context.SupportTickets.AsQueryable();

        if (!string.IsNullOrWhiteSpace(severity))
            query = query.Where(t => t.Severity == severity);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(t => t.Category == category);

        var tickets = await query
            .OrderByDescending(t => t.PriorityScore)
            .ThenByDescending(t => t.ReportedAt)
            .ToListAsync();

        return Ok(tickets);
    }
    [Authorize(Roles = "SupportAgent")]
    [HttpGet("runbooks/search")]
    public IActionResult SearchRunbook([FromQuery] string q)
    {
        var match = _runbooks.Search(q ?? "");
        if (match == null)
            return Ok(new { found = false, fallback = "General inquiry - needs manual review.", query = q });
        _logger.LogInformation("Runbook matched Title={Title} File={File} Score={Score}", match.Title, match.File, match.Score);
        return Ok(new { found = true, match.Title, match.File, match.Score, match.Excerpt });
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

    private static TriageResultDto ToResult(SupportTicketRecord r) => new()
    {
        TicketId = r.TicketId,
        Category = r.Category,
        Severity = r.Severity,
        PriorityScore = r.PriorityScore,
        SuggestedOwner = r.SuggestedOwner,
        DraftRca = r.DraftRca,
        RecommendedAction = r.RecommendedAction,
        RequiresHumanApproval = r.RequiresHumanApproval
    };
}


