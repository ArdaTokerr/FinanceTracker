using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.Transactions;

public record TransactionDto(
    Guid Id,
    decimal Amount,
    DateOnly Date,
    string? Description,
    TransactionType Type,
    Guid CategoryId,
    string CategoryName,
    string CategoryColor);

public record TransactionRequest(decimal Amount, DateOnly Date, string? Description, Guid CategoryId);

public class TransactionFilter
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public Guid? CategoryId { get; set; }
    public TransactionType? Type { get; set; }
    public string? Search { get; set; }
    public string SortBy { get; set; } = "date";   // "date" veya "amount"
    public bool Descending { get; set; } = true;
}