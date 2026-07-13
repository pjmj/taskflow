using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Auth;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

/// <summary>
/// Read-only analytics for the dashboard, served from the ETL-built analytics store. Restricted to
/// Manager and Admin (<see cref="AuthPolicies.ViewAnalytics"/>) — these are the roles the personas
/// doc says need throughput/bottleneck insight. Numbers reflect the last ETL run (see each response's
/// <c>asOf</c>), not the live second.
/// </summary>
[ApiController]
[Route("api/analytics")]
[Authorize(Policy = AuthPolicies.ViewAnalytics)]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;
    public AnalyticsController(IAnalyticsService analytics) => _analytics = analytics;

    /// <summary>Daily tasks created vs. completed over the last <paramref name="days"/> days.</summary>
    [HttpGet("throughput")]
    public async Task<ActionResult<ThroughputResponse>> Throughput([FromQuery] int days = 30, CancellationToken ct = default) =>
        Ok(await _analytics.GetThroughputAsync(days, ct));

    /// <summary>Cycle-time summary: overall and per-project average hours, plus reopened count.</summary>
    [HttpGet("cycle-time")]
    public async Task<ActionResult<CycleTimeResponse>> CycleTime(CancellationToken ct = default) =>
        Ok(await _analytics.GetCycleTimeAsync(ct));

    /// <summary>Open vs. completed task counts per assignee (current snapshot).</summary>
    [HttpGet("workload")]
    public async Task<ActionResult<WorkloadResponse>> Workload(CancellationToken ct = default) =>
        Ok(await _analytics.GetWorkloadAsync(ct));
}
