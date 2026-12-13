using FluentValidation;

namespace FinanceTracker.Application.Transactions;

public class TransactionRequestValidator : AbstractValidator<TransactionRequest>
{
    public TransactionRequestValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Tutar 0'dan büyük olmalı.")
            .LessThanOrEqualTo(1_000_000_000).WithMessage("Tutar çok büyük.");

        RuleFor(x => x.Date)
            .LessThanOrEqualTo(_ => DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("İleri tarihli işlem girilemez.");

        RuleFor(x => x.Description)
            .MaximumLength(250).WithMessage("Açıklama en fazla 250 karakter olabilir.");

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Kategori seçilmeli.");
    }
}

public class TransactionFilterValidator : AbstractValidator<TransactionFilter>
{
    private static readonly string[] AllowedSortFields = ["date", "amount"];

    public TransactionFilterValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Sayfa numarası 1 veya daha büyük olmalı.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Sayfa boyutu 1 ile 100 arasında olmalı.");

        RuleFor(x => x)
            .Must(x => x.From is null || x.To is null || x.From <= x.To)
            .WithName("From")
            .WithMessage("Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        RuleFor(x => x.Type)
            .IsInEnum().When(x => x.Type is not null)
            .WithMessage("Tür 'Income' veya 'Expense' olmalı.");

        RuleFor(x => x.SortBy)
            .Must(s => AllowedSortFields.Contains(s.ToLower()))
            .WithMessage("Sıralama alanı 'date' veya 'amount' olmalı.");
    }
}