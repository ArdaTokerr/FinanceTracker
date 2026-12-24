using FinanceTracker.Application.Export;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExportController(IExportService exportService) : ControllerBase
{
    // GET /api/export/transactions?from=2026-11-01&to=2026-12-31
    [HttpGet("transactions")]
    public async Task<IActionResult> ExportTransactions([FromQuery] ExportQuery query)
    {
        var file = await exportService.ExportTransactionsCsvAsync(query);
        return File(file.Content, file.ContentType, file.FileName);
    }
}