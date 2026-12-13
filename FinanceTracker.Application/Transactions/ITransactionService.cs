using FinanceTracker.Application.Common.Models;

namespace FinanceTracker.Application.Transactions;

public interface ITransactionService
{
    Task<PagedResult<TransactionDto>> GetPagedAsync(TransactionFilter filter);
    Task<TransactionDto> GetByIdAsync(Guid id);
    Task<TransactionDto> CreateAsync(TransactionRequest request);
    Task<TransactionDto> UpdateAsync(Guid id, TransactionRequest request);
    Task DeleteAsync(Guid id);
}