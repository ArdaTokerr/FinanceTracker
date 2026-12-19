using FinanceTracker.Domain.Entities;

namespace FinanceTracker.Application.Budgets;

public interface IBudgetRepository
{
    Task<List<Budget>> GetByMonthAsync(Guid userId, int year, int month);
    Task<Budget?> GetByIdAsync(Guid id, Guid userId);
    Task<bool> ExistsAsync(Guid userId, Guid categoryId, int year, int month);
    void Add(Budget budget);
    void Remove(Budget budget);
    Task SaveChangesAsync();
}