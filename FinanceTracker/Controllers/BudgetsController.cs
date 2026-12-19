using FinanceTracker.Application.Budgets;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BudgetsController(IBudgetService budgetService) : ControllerBase
{
    // GET /api/budgets?year=2026&month=12  (parametresiz: bu ay)
    [HttpGet]
    public async Task<ActionResult<List<BudgetDto>>> GetByMonth([FromQuery] BudgetQuery query) =>
        Ok(await budgetService.GetByMonthAsync(query));

    // GET /api/budgets/alerts  → bu ay %80'i geçen bütçeler
    [HttpGet("alerts")]
    public async Task<ActionResult<List<BudgetDto>>> GetAlerts() =>
        Ok(await budgetService.GetAlertsAsync());

    [HttpPost]
    public async Task<ActionResult<BudgetDto>> Create(CreateBudgetRequest request) =>
        Ok(await budgetService.CreateAsync(request));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BudgetDto>> Update(Guid id, UpdateBudgetRequest request) =>
        Ok(await budgetService.UpdateAsync(id, request));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await budgetService.DeleteAsync(id);
        return NoContent();
    }
}