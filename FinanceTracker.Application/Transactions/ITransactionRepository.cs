using FinanceTracker.Application.Common.Models;
using FinanceTracker.Domain.Entities;

namespace FinanceTracker.Application.Transactions;

public interface ITransactionRepository
{
    Task<PagedResult<Transaction>> GetPagedAsync(Guid userId, TransactionFilter filter);
    Task<Transaction?> GetByIdAsync(Guid id, Guid userId);
    Task<List<Transaction>> GetForExportAsync(Guid userId, DateOnly? from, DateOnly? to);
    void Add(Transaction transaction);
    void Remove(Transaction transaction);
    Task SaveChangesAsync();
}