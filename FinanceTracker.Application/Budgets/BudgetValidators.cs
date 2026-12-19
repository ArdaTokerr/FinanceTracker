using FluentValidation;

namespace FinanceTracker.Application.Budgets;

public class CreateBudgetRequestValidator : AbstractValidator<CreateBudgetRequest>
{
    public CreateBudgetRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Kategori seçilmeli.");
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Yıl 2000 ile 2100 arasında olmalı.");
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("Ay 1 ile 12 arasında olmalı.");
        RuleFor(x => x.MonthlyLimit)
            .GreaterThan(0).WithMessage("Limit 0'dan büyük olmalı.")
            .LessThanOrEqualTo(1_000_000_000).WithMessage("Limit çok büyük.");
    }
}

public class UpdateBudgetRequestValidator : AbstractValidator<UpdateBudgetRequest>
{
    public UpdateBudgetRequestValidator()
    {
        RuleFor(x => x.MonthlyLimit)
            .GreaterThan(0).WithMessage("Limit 0'dan büyük olmalı.")
            .LessThanOrEqualTo(1_000_000_000).WithMessage("Limit çok büyük.");
    }
}

public class BudgetQueryValidator : AbstractValidator<BudgetQuery>
{
    public BudgetQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Yıl 2000 ile 2100 arasında olmalı.");
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("Ay 1 ile 12 arasında olmalı.");
    }
}