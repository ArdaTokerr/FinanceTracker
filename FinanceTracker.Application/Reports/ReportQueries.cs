using FinanceTracker.Domain.Enums;
using FluentValidation;

namespace FinanceTracker.Application.Reports;

public class MonthlySummaryQuery
{
    public int Year { get; set; } = DateTime.Today.Year;
    public int Month { get; set; } = DateTime.Today.Month;
}

public class CategoryBreakdownQuery
{
    public DateOnly? From { get; set; }   // boşsa: bu ayın ilk günü
    public DateOnly? To { get; set; }     // boşsa: bugün
    public TransactionType Type { get; set; } = TransactionType.Expense;
}

public class TrendQuery
{
    public int Months { get; set; } = 6;
}

public class MonthlySummaryQueryValidator : AbstractValidator<MonthlySummaryQuery>
{
    public MonthlySummaryQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Yıl 2000 ile 2100 arasında olmalı.");
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("Ay 1 ile 12 arasında olmalı.");
    }
}

public class CategoryBreakdownQueryValidator : AbstractValidator<CategoryBreakdownQuery>
{
    public CategoryBreakdownQueryValidator()
    {
        RuleFor(x => x)
            .Must(x => x.From is null || x.To is null || x.From <= x.To)
            .WithName("From")
            .WithMessage("Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        RuleFor(x => x.Type).IsInEnum().WithMessage("Tür 'Income' veya 'Expense' olmalı.");
    }
}

public class TrendQueryValidator : AbstractValidator<TrendQuery>
{
    public TrendQueryValidator()
    {
        RuleFor(x => x.Months).InclusiveBetween(1, 24).WithMessage("Ay sayısı 1 ile 24 arasında olmalı.");
    }
}