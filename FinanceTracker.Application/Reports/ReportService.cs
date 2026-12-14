using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Domain.Enums;
using FluentValidation;

namespace FinanceTracker.Application.Reports;

public class ReportService(
    IReportRepository repository,
    ICurrentUserService currentUser,
    IValidator<MonthlySummaryQuery> summaryValidator,
    IValidator<CategoryBreakdownQuery> breakdownValidator,
    IValidator<TrendQuery> trendValidator) : IReportService
{
    public async Task<MonthlySummaryDto> GetMonthlySummaryAsync(MonthlySummaryQuery query)
    {
        await summaryValidator.ValidateAndThrowAsync(query);

        var monthStart = new DateOnly(query.Year, query.Month, 1);
        var previousMonthStart = monthStart.AddMonths(-1);

        var current = await repository.GetTotalsByTypeAsync(currentUser.UserId, monthStart, EndOfMonth(monthStart));
        var previous = await repository.GetTotalsByTypeAsync(currentUser.UserId, previousMonthStart, EndOfMonth(previousMonthStart));

        var income = TotalOf(current, TransactionType.Income);
        var expense = TotalOf(current, TransactionType.Expense);
        var previousExpense = TotalOf(previous, TransactionType.Expense);
        var net = income - expense;

        decimal? savingsRate = income > 0
            ? Math.Round(net / income * 100, 2)
            : null;

        decimal? expenseChange = previousExpense > 0
            ? Math.Round((expense - previousExpense) / previousExpense * 100, 2)
            : null;

        return new MonthlySummaryDto(
            query.Year, query.Month, income, expense, net,
            current.Sum(t => t.Count), savingsRate, previousExpense, expenseChange);
    }

    public async Task<CategoryBreakdownDto> GetCategoryBreakdownAsync(CategoryBreakdownQuery query)
    {
        await breakdownValidator.ValidateAndThrowAsync(query);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var from = query.From ?? new DateOnly(today.Year, today.Month, 1);
        var to = query.To ?? today;

        var totals = await repository.GetTotalsByCategoryAsync(currentUser.UserId, from, to, query.Type);
        var grandTotal = totals.Sum(t => t.Total);

        var items = totals
            .OrderByDescending(t => t.Total)
            .Select(t => new CategoryBreakdownItemDto(
                t.CategoryId, t.CategoryName, t.CategoryColor, t.Total, t.Count,
                grandTotal == 0 ? 0 : Math.Round(t.Total / grandTotal * 100, 2)))
            .ToList();

        return new CategoryBreakdownDto(from, to, query.Type, grandTotal, items);
    }

    public async Task<List<MonthlyTrendItemDto>> GetTrendAsync(TrendQuery query)
    {
        await trendValidator.ValidateAndThrowAsync(query);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var firstMonth = thisMonth.AddMonths(-(query.Months - 1));

        var totals = await repository.GetMonthlyTotalsAsync(currentUser.UserId, firstMonth, EndOfMonth(thisMonth));

        // Veritabanı sadece işlem olan ayları döndürür.
        // Grafikte boşluk olmasın diye işlem olmayan ayları 0 ile dolduruyoruz.
        var result = new List<MonthlyTrendItemDto>();
        for (var month = firstMonth; month <= thisMonth; month = month.AddMonths(1))
        {
            var inMonth = totals.Where(t => t.Year == month.Year && t.Month == month.Month).ToList();
            var income = inMonth.Where(t => t.Type == TransactionType.Income).Sum(t => t.Total);
            var expense = inMonth.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Total);

            result.Add(new MonthlyTrendItemDto(month.Year, month.Month, income, expense, income - expense));
        }

        return result;
    }

    private static DateOnly EndOfMonth(DateOnly monthStart) => monthStart.AddMonths(1).AddDays(-1);

    private static decimal TotalOf(List<TypeTotal> totals, TransactionType type) =>
        totals.Where(t => t.Type == type).Sum(t => t.Total);
}