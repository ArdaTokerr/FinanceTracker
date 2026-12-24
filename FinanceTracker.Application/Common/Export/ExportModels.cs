using FluentValidation;

namespace FinanceTracker.Application.Export;

public record ExportFile(byte[] Content, string ContentType, string FileName);

// CSV'nin her satırı. Sütun başlıkları bu property isimlerinden gelir
public record TransactionExportRow(DateOnly Date, string Type, string Category, decimal Amount, string? Description);

public class ExportQuery
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public class ExportQueryValidator : AbstractValidator<ExportQuery>
{
    public ExportQueryValidator()
    {
        RuleFor(x => x)
            .Must(x => x.From is null || x.To is null || x.From <= x.To)
            .WithName("From")
            .WithMessage("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
    }
}