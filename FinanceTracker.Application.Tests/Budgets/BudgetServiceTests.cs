using FinanceTracker.Application.Budgets;
using FinanceTracker.Application.Categories;
using FinanceTracker.Application.Common.Exceptions;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Application.Reports;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FluentValidation;
using Moq;

namespace FinanceTracker.Application.Tests.Budgets;

public class BudgetServiceTests
{
    private readonly Mock<IBudgetRepository> _budgetRepository = new();
    private readonly Mock<ICategoryRepository> _categoryRepository = new();
    private readonly Mock<IReportRepository> _reportRepository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly BudgetService _sut;

    public BudgetServiceTests()
    {
        _currentUser.Setup(u => u.UserId).Returns(_userId);

        _sut = new BudgetService(
            _budgetRepository.Object,
            _categoryRepository.Object,
            _reportRepository.Object,
            _currentUser.Object,
            new CreateBudgetRequestValidator(),
            new UpdateBudgetRequestValidator(),
            new BudgetQueryValidator());
    }

    private Category GivenCategory(TransactionType type, string name = "Market")
    {
        var category = new Category { Name = name, Type = type, Color = "#EF6C00", UserId = _userId };
        _categoryRepository.Setup(r => r.GetByIdAsync(category.Id, _userId)).ReturnsAsync(category);
        return category;
    }

    [Theory]
    [InlineData(500, BudgetStatus.OnTrack)]     // %50
    [InlineData(800, BudgetStatus.Warning)]     // %80 → sınır değer, uyarı başlar
    [InlineData(1000, BudgetStatus.Warning)]    // %100 → limit doldu ama aşılmadı
    [InlineData(1200, BudgetStatus.Exceeded)]   // %120
    public async Task GetByMonthAsync_CalculatesStatusFromSpending(int spent, BudgetStatus expected)
    {
        var category = GivenCategory(TransactionType.Expense);
        var budget = new Budget
        {
            CategoryId = category.Id,
            Category = category,
            UserId = _userId,
            Year = 2026,
            Month = 12,
            MonthlyLimit = 1000m
        };

        _budgetRepository.Setup(r => r.GetByMonthAsync(_userId, 2026, 12)).ReturnsAsync([budget]);
        _reportRepository
            .Setup(r => r.GetTotalsByCategoryAsync(_userId, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), TransactionType.Expense))
            .ReturnsAsync([new CategoryTotal(category.Id, "Market", "#EF6C00", spent, 1)]);

        var result = await _sut.GetByMonthAsync(new BudgetQuery { Year = 2026, Month = 12 });

        Assert.Single(result);
        Assert.Equal(expected, result[0].Status);
        Assert.Equal(1000m - spent, result[0].Remaining);
    }

    [Fact]
    public async Task GetByMonthAsync_NoSpendingInCategory_ShowsZeroAndOnTrack()
    {
        var category = GivenCategory(TransactionType.Expense);
        var budget = new Budget
        {
            CategoryId = category.Id,
            Category = category,
            UserId = _userId,
            Year = 2026,
            Month = 12,
            MonthlyLimit = 1000m
        };

        _budgetRepository.Setup(r => r.GetByMonthAsync(_userId, 2026, 12)).ReturnsAsync([budget]);
        _reportRepository
            .Setup(r => r.GetTotalsByCategoryAsync(_userId, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), TransactionType.Expense))
            .ReturnsAsync([]);   // bu kategoriye hiç harcama yok

        var result = await _sut.GetByMonthAsync(new BudgetQuery { Year = 2026, Month = 12 });

        Assert.Equal(0m, result[0].Spent);
        Assert.Equal(BudgetStatus.OnTrack, result[0].Status);
    }

    [Fact]
    public async Task CreateAsync_IncomeCategory_ThrowsValidationException()
    {
        var salary = GivenCategory(TransactionType.Income, "Maaş");

        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.CreateAsync(new CreateBudgetRequest(salary.Id, 2026, 12, 1000m)));

        _budgetRepository.Verify(r => r.Add(It.IsAny<Budget>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_BudgetAlreadyExistsForMonth_ThrowsConflict()
    {
        var category = GivenCategory(TransactionType.Expense);
        _budgetRepository.Setup(r => r.ExistsAsync(_userId, category.Id, 2026, 12)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateAsync(new CreateBudgetRequest(category.Id, 2026, 12, 1000m)));

        _budgetRepository.Verify(r => r.Add(It.IsAny<Budget>()), Times.Never);
    }
}