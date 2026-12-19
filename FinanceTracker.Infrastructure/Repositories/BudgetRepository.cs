using FinanceTracker.Application.Budgets;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Infrastructure.Repositories;

public class BudgetRepository(AppDbContext context) : IBudgetRepository
{
    public Task<List<Budget>> GetByMonthAsync(Guid userId, int year, int month) =>
        context.Budgets
            .AsNoTracking()
            .Include(b => b.Category)
            .Where(b => b.UserId == userId && b.Year == year && b.Month == month)
            .ToListAsync();

    public Task<Budget?> GetByIdAsync(Guid id, Guid userId) =>
        context.Budgets
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);

    public Task<bool> ExistsAsync(Guid userId, Guid categoryId, int year, int month) =>
        context.Budgets.AnyAsync(b =>
            b.UserId == userId && b.CategoryId == categoryId && b.Year == year && b.Month == month);

    public void Add(Budget budget) => context.Budgets.Add(budget);

    public void Remove(Budget budget) => context.Budgets.Remove(budget);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}