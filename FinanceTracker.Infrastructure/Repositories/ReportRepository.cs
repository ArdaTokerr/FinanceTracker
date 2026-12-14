using FinanceTracker.Application.Reports;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Infrastructure.Repositories;

public class ReportRepository(AppDbContext context) : IReportRepository
{
    // Üç sorgunun da ortak başlangıç noktası: kullanıcının belirli tarih aralığındaki işlemleri
    private IQueryable<Transaction> UserTransactions(Guid userId, DateOnly from, DateOnly to) =>
        context.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.Date >= from && t.Date <= to);

    public Task<List<TypeTotal>> GetTotalsByTypeAsync(Guid userId, DateOnly from, DateOnly to) =>
        UserTransactions(userId, from, to)
            .GroupBy(t => t.Type)
            .Select(g => new TypeTotal(g.Key, g.Sum(t => t.Amount), g.Count()))
            .ToListAsync();

    public Task<List<CategoryTotal>> GetTotalsByCategoryAsync(Guid userId, DateOnly from, DateOnly to, TransactionType type) =>
        UserTransactions(userId, from, to)
            .Where(t => t.Type == type)
            .GroupBy(t => new { t.CategoryId, t.Category.Name, t.Category.Color })
            .Select(g => new CategoryTotal(g.Key.CategoryId, g.Key.Name, g.Key.Color, g.Sum(t => t.Amount), g.Count()))
            .ToListAsync();

    public Task<List<MonthlyTypeTotal>> GetMonthlyTotalsAsync(Guid userId, DateOnly from, DateOnly to) =>
        UserTransactions(userId, from, to)
            .GroupBy(t => new { t.Date.Year, t.Date.Month, t.Type })
            .Select(g => new MonthlyTypeTotal(g.Key.Year, g.Key.Month, g.Key.Type, g.Sum(t => t.Amount)))
            .ToListAsync();
}