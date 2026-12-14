using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Application.Reports;
using FinanceTracker.Domain.Enums;
using FluentValidation;
using Moq;

namespace FinanceTracker.Application.Tests.Reports;

public class ReportServiceTests
{
    private readonly Mock<IReportRepository> _repository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly ReportService _sut;

    public ReportServiceTests()
    {
        _currentUser.Setup(u => u.UserId).Returns(_userId);

        _sut = new ReportService(
            _repository.Object,
            _currentUser.Object,
            new MonthlySummaryQueryValidator(),
            new CategoryBreakdownQueryValidator(),
            new TrendQueryValidator());
    }

    [Fact]
    public async Task GetMonthlySummaryAsync_CalculatesNetSavingsRateAndChangeVsPreviousMonth()
    {
        // Kasım: 10.000 gelir, 7.500 gider | Ekim: 5.000 gider
        _repository.Setup(r => r.GetTotalsByTypeAsync(_userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)))
            .ReturnsAsync([
                new TypeTotal(TransactionType.Income, 10_000m, 1),
                new TypeTotal(TransactionType.Expense, 7_500m, 4)
            ]);
        _repository.Setup(r => r.GetTotalsByTypeAsync(_userId, new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31)))
            .ReturnsAsync([new TypeTotal(TransactionType.Expense, 5_000m, 3)]);

        var result = await _sut.GetMonthlySummaryAsync(new MonthlySummaryQuery { Year = 2026, Month = 11 });

        Assert.Equal(2_500m, result.Net);
        Assert.Equal(25m, result.SavingsRate);            // 2.500 / 10.000
        Assert.Equal(50m, result.ExpenseChangePercent);   // 5.000 → 7.500 = %50 artış
        Assert.Equal(5, result.TransactionCount);
    }

    [Fact]
    public async Task GetMonthlySummaryAsync_NoIncomeAndNoPreviousExpense_ReturnsNullRates()
    {
        _repository.Setup(r => r.GetTotalsByTypeAsync(_userId, It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .ReturnsAsync([]);

        var result = await _sut.GetMonthlySummaryAsync(new MonthlySummaryQuery { Year = 2026, Month = 1 });

        Assert.Null(result.SavingsRate);           // sıfıra bölme hatası yerine null
        Assert.Null(result.ExpenseChangePercent);
        Assert.Equal(0m, result.Net);
    }

    [Fact]
    public async Task GetCategoryBreakdownAsync_CalculatesPercentagesAndOrdersByTotalDescending()
    {
        _repository.Setup(r => r.GetTotalsByCategoryAsync(_userId, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), TransactionType.Expense))
            .ReturnsAsync([
                new CategoryTotal(Guid.NewGuid(), "Market", "#FF0000", 300m, 3),
                new CategoryTotal(Guid.NewGuid(), "Kira", "#00FF00", 700m, 1)
            ]);

        var result = await _sut.GetCategoryBreakdownAsync(new CategoryBreakdownQuery());

        Assert.Equal(1_000m, result.GrandTotal);
        Assert.Equal("Kira", result.Items[0].CategoryName);   // büyükten küçüğe
        Assert.Equal(70m, result.Items[0].Percentage);
        Assert.Equal(30m, result.Items[1].Percentage);
    }

    [Fact]
    public async Task GetTrendAsync_FillsMonthsWithoutTransactionsWithZero()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        // Veritabanında sadece bu aya ait gider var
        _repository.Setup(r => r.GetMonthlyTotalsAsync(_userId, It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
            .ReturnsAsync([new MonthlyTypeTotal(today.Year, today.Month, TransactionType.Expense, 500m)]);

        var result = await _sut.GetTrendAsync(new TrendQuery { Months = 3 });

        Assert.Equal(3, result.Count);
        Assert.Equal(0m, result[0].Expense);       // 2 ay önce: boş
        Assert.Equal(0m, result[1].Expense);       // geçen ay: boş
        Assert.Equal(500m, result[2].Expense);     // bu ay
        Assert.Equal(-500m, result[2].Net);
        Assert.Equal(today.Month, result[2].Month); // eskiden yeniye sıralı
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public async Task GetTrendAsync_InvalidMonthCount_ThrowsValidationException(int months)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetTrendAsync(new TrendQuery { Months = months }));
    }
}