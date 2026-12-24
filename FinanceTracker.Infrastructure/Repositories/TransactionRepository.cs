using FinanceTracker.Application.Common.Models;
using FinanceTracker.Application.Transactions;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Infrastructure.Repositories;

public class TransactionRepository(AppDbContext context) : ITransactionRepository
{
    public async Task<PagedResult<Transaction>> GetPagedAsync(Guid userId, TransactionFilter filter)
    {
        // Sorgu adım adım inşa edilir; veritabanına henüz gitmedi
        IQueryable<Transaction> query = context.Transactions
            .AsNoTracking()
            .Include(t => t.Category)
            .Where(t => t.UserId == userId);

        if (filter.From is not null)
            query = query.Where(t => t.Date >= filter.From);

        if (filter.To is not null)
            query = query.Where(t => t.Date <= filter.To);

        if (filter.CategoryId is not null)
            query = query.Where(t => t.CategoryId == filter.CategoryId);

        if (filter.Type is not null)
            query = query.Where(t => t.Type == filter.Type);

        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(t => t.Description != null &&
                                     EF.Functions.ILike(t.Description, $"%{filter.Search.Trim()}%"));

        // İkinci sıralama (CreatedAt) önemli: aynı tarihli kayıtlar sayfalar arasında kaymasın
        query = (filter.SortBy.ToLower(), filter.Descending) switch
        {
            ("amount", true) => query.OrderByDescending(t => t.Amount).ThenByDescending(t => t.CreatedAt),
            ("amount", false) => query.OrderBy(t => t.Amount).ThenBy(t => t.CreatedAt),
            (_, true) => query.OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt),
            _ => query.OrderBy(t => t.Date).ThenBy(t => t.CreatedAt)
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();   // sorgu SADECE burada ve CountAsync'te çalışır

        return new PagedResult<Transaction>(items, filter.Page, filter.PageSize, totalCount);
    }

    public Task<Transaction?> GetByIdAsync(Guid id, Guid userId) =>
        context.Transactions
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

    public void Add(Transaction transaction) => context.Transactions.Add(transaction);

    public void Remove(Transaction transaction) => context.Transactions.Remove(transaction);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
    public Task<List<Transaction>> GetForExportAsync(Guid userId, DateOnly? from, DateOnly? to)
    {
        IQueryable<Transaction> query = context.Transactions
            .AsNoTracking()
            .Include(t => t.Category)
            .Where(t => t.UserId == userId);

        if (from is not null)
            query = query.Where(t => t.Date >= from);

        if (to is not null)
            query = query.Where(t => t.Date <= to);

        return query.OrderBy(t => t.Date).ThenBy(t => t.CreatedAt).ToListAsync();
    }
}