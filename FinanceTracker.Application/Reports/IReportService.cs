namespace FinanceTracker.Application.Reports;

public interface IReportService
{
    Task<MonthlySummaryDto> GetMonthlySummaryAsync(MonthlySummaryQuery query);
    Task<CategoryBreakdownDto> GetCategoryBreakdownAsync(CategoryBreakdownQuery query);
    Task<List<MonthlyTrendItemDto>> GetTrendAsync(TrendQuery query);
}