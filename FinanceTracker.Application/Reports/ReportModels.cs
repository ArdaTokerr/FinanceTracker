using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.Reports;

public record TypeTotal(TransactionType Type, decimal Total, int Count);

public record CategoryTotal(Guid CategoryId, string CategoryName, string CategoryColor, decimal Total, int Count);

public record MonthlyTypeTotal(int Year, int Month, TransactionType Type, decimal Total);