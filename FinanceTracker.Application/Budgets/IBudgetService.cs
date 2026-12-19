namespace FinanceTracker.Application.Budgets;

public interface IBudgetService
{
    Task<List<BudgetDto>> GetByMonthAsync(BudgetQuery query);
    Task<List<BudgetDto>> GetAlertsAsync();
    Task<BudgetDto> CreateAsync(CreateBudgetRequest request);
    Task<BudgetDto> UpdateAsync(Guid id, UpdateBudgetRequest request);
    Task DeleteAsync(Guid id);
}