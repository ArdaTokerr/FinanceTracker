using FinanceTracker.Application.Common.Models;
using FinanceTracker.Application.Transactions;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController(ITransactionService transactionService) : ControllerBase
{
    // Örnek: GET /api/transactions?type=Expense&from=2026-11-01&page=1&pageSize=10
    [HttpGet]
    public async Task<ActionResult<PagedResult<TransactionDto>>> GetAll([FromQuery] TransactionFilter filter) =>
        Ok(await transactionService.GetPagedAsync(filter));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TransactionDto>> GetById(Guid id) =>
        Ok(await transactionService.GetByIdAsync(id));

    [HttpPost]
    public async Task<ActionResult<TransactionDto>> Create(TransactionRequest request)
    {
        var created = await transactionService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TransactionDto>> Update(Guid id, TransactionRequest request) =>
        Ok(await transactionService.UpdateAsync(id, request));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await transactionService.DeleteAsync(id);
        return NoContent();
    }
}