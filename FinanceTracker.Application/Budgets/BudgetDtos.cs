namespace FinanceTracker.Application.Budgets;

public enum BudgetStatus
{
    OnTrack,    // %80 altı
    Warning,    // %80 – %100
    Exceeded    // %100 üstü
}

public record BudgetDto(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string CategoryColor,
    int Year,
    int Month,
    decimal MonthlyLimit,
    decimal Spent,
    decimal Remaining,        // limiti aşınca eksiye düşer, ne kadar aşıldığını gösterir
    decimal PercentUsed,
    BudgetStatus Status);

public record CreateBudgetRequest(Guid CategoryId, int Year, int Month, decimal MonthlyLimit);

public record UpdateBudgetRequest(decimal MonthlyLimit);

public class BudgetQuery
{
    public int Year { get; set; } = DateTime.Today.Year;
    public int Month { get; set; } = DateTime.Today.Month;
}