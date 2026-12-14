using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.Reports;

public interface IReportRepository
{
    Task<List<TypeTotal>> GetTotalsByTypeAsync(Guid userId, DateOnly from, DateOnly to);
    Task<List<CategoryTotal>> GetTotalsByCategoryAsync(Guid userId, DateOnly from, DateOnly to, TransactionType type);
    Task<List<MonthlyTypeTotal>> GetMonthlyTotalsAsync(Guid userId, DateOnly from, DateOnly to);
}