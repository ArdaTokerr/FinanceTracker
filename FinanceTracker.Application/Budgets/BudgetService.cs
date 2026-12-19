using FinanceTracker.Application.Categories;
using FinanceTracker.Application.Common.Exceptions;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Application.Reports;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace FinanceTracker.Application.Budgets;

public class BudgetService(
    IBudgetRepository budgetRepository,
    ICategoryRepository categoryRepository,
    IReportRepository reportRepository,
    ICurrentUserService currentUser,
    IValidator<CreateBudgetRequest> createValidator,
    IValidator<UpdateBudgetRequest> updateValidator,
    IValidator<BudgetQuery> queryValidator) : IBudgetService
{
    private const decimal WarningThreshold = 80m;

    public async Task<List<BudgetDto>> GetByMonthAsync(BudgetQuery query)
    {
        await queryValidator.ValidateAndThrowAsync(query);

        var budgets = await budgetRepository.GetByMonthAsync(currentUser.UserId, query.Year, query.Month);
        if (budgets.Count == 0)
            return [];

        var spentByCategory = await GetSpentByCategoryAsync(query.Year, query.Month);

        return budgets
            .Select(b => ToDto(b, spentByCategory.GetValueOrDefault(b.CategoryId)))
            .OrderByDescending(b => b.PercentUsed)   // en riskli bütçe en üstte
            .ToList();
    }

    public async Task<List<BudgetDto>> GetAlertsAsync()
    {
        var budgets = await GetByMonthAsync(new BudgetQuery());   // varsayılan: bu ay
        return budgets.Where(b => b.Status != BudgetStatus.OnTrack).ToList();
    }

    public async Task<BudgetDto> CreateAsync(CreateBudgetRequest request)
    {
        await createValidator.ValidateAndThrowAsync(request);

        var category = await categoryRepository.GetByIdAsync(request.CategoryId, currentUser.UserId)
                       ?? throw Invalid("Seçilen kategori bulunamadı.");

        if (category.Type != TransactionType.Expense)
            throw Invalid("Bütçe sadece gider kategorilerine tanımlanabilir.");

        if (await budgetRepository.ExistsAsync(currentUser.UserId, category.Id, request.Year, request.Month))
            throw new ConflictException($"'{category.Name}' için {request.Month}/{request.Year} bütçesi zaten var. Güncellemeyi dene.");

        var budget = new Budget
        {
            CategoryId = category.Id,
            Category = category,
            Year = request.Year,
            Month = request.Month,
            MonthlyLimit = request.MonthlyLimit,
            UserId = currentUser.UserId
        };

        budgetRepository.Add(budget);
        await budgetRepository.SaveChangesAsync();

        var spent = await GetSpentByCategoryAsync(budget.Year, budget.Month);
        return ToDto(budget, spent.GetValueOrDefault(budget.CategoryId));
    }

    public async Task<BudgetDto> UpdateAsync(Guid id, UpdateBudgetRequest request)
    {
        await updateValidator.ValidateAndThrowAsync(request);

        var budget = await GetOwnBudgetAsync(id);
        budget.MonthlyLimit = request.MonthlyLimit;
        await budgetRepository.SaveChangesAsync();

        var spent = await GetSpentByCategoryAsync(budget.Year, budget.Month);
        return ToDto(budget, spent.GetValueOrDefault(budget.CategoryId));
    }

    public async Task DeleteAsync(Guid id)
    {
        var budget = await GetOwnBudgetAsync(id);
        budgetRepository.Remove(budget);
        await budgetRepository.SaveChangesAsync();
    }

    // Rapor adımındaki kategori toplamı sorgusunu yeniden kullanıyoruz
    private async Task<Dictionary<Guid, decimal>> GetSpentByCategoryAsync(int year, int month)
    {
        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);

        var totals = await reportRepository.GetTotalsByCategoryAsync(currentUser.UserId, from, to, TransactionType.Expense);
        return totals.ToDictionary(t => t.CategoryId, t => t.Total);
    }

    private async Task<Budget> GetOwnBudgetAsync(Guid id) =>
        await budgetRepository.GetByIdAsync(id, currentUser.UserId)
        ?? throw new NotFoundException("Bütçe", id);

    private static ValidationException Invalid(string message) =>
        new(new[] { new ValidationFailure(nameof(CreateBudgetRequest.CategoryId), message) });

    private static BudgetDto ToDto(Budget budget, decimal spent)
    {
        var percentUsed = Math.Round(spent / budget.MonthlyLimit * 100, 2);

        var status = percentUsed > 100 ? BudgetStatus.Exceeded
                   : percentUsed >= WarningThreshold ? BudgetStatus.Warning
                   : BudgetStatus.OnTrack;

        return new BudgetDto(
            budget.Id, budget.CategoryId, budget.Category.Name, budget.Category.Color,
            budget.Year, budget.Month, budget.MonthlyLimit,
            spent, budget.MonthlyLimit - spent, percentUsed, status);
    }
}