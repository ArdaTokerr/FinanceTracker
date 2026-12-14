using FinanceTracker.Application.Reports;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController(IReportService reportService) : ControllerBase
{
    // GET /api/reports/monthly-summary?year=2026&month=11
    [HttpGet("monthly-summary")]
    public async Task<ActionResult<MonthlySummaryDto>> GetMonthlySummary([FromQuery] MonthlySummaryQuery query) =>
        Ok(await reportService.GetMonthlySummaryAsync(query));

    // GET /api/reports/by-category?from=2026-11-01&to=2026-11-30&type=Expense
    [HttpGet("by-category")]
    public async Task<ActionResult<CategoryBreakdownDto>> GetByCategory([FromQuery] CategoryBreakdownQuery query) =>
        Ok(await reportService.GetCategoryBreakdownAsync(query));

    // GET /api/reports/trend?months=6
    [HttpGet("trend")]
    public async Task<ActionResult<List<MonthlyTrendItemDto>>> GetTrend([FromQuery] TrendQuery query) =>
        Ok(await reportService.GetTrendAsync(query));
}