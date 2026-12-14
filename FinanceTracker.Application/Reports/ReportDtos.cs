using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.Reports;

public record MonthlySummaryDto(
    int Year,
    int Month,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal Net,
    int TransactionCount,
    decimal? SavingsRate,            // gelirin yüzde kaçı biriktirildi (gelir yoksa null)
    decimal PreviousMonthExpense,
    decimal? ExpenseChangePercent);  // önceki aya göre gider değişimi (önceki ay 0 ise null)

public record CategoryBreakdownItemDto(
    Guid CategoryId,
    string CategoryName,
    string CategoryColor,
    decimal Total,
    int Count,
    decimal Percentage);

public record CategoryBreakdownDto(
    DateOnly From,
    DateOnly To,
    TransactionType Type,
    decimal GrandTotal,
    List<CategoryBreakdownItemDto> Items);

public record MonthlyTrendItemDto(int Year, int Month, decimal Income, decimal Expense, decimal Net);