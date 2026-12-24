using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Application.Transactions;
using FinanceTracker.Domain.Enums;
using FluentValidation;

namespace FinanceTracker.Application.Export;

public class ExportService(
    ITransactionRepository transactionRepository,
    ICsvWriter csvWriter,
    ICurrentUserService currentUser,
    IValidator<ExportQuery> validator) : IExportService
{
    public async Task<ExportFile> ExportTransactionsCsvAsync(ExportQuery query)
    {
        await validator.ValidateAndThrowAsync(query);

        var transactions = await transactionRepository.GetForExportAsync(currentUser.UserId, query.From, query.To);

        var rows = transactions.Select(t => new TransactionExportRow(
            t.Date,
            t.Type == TransactionType.Income ? "Gelir" : "Gider",
            t.Category.Name,
            t.Amount,
            t.Description));

        var content = csvWriter.Write(rows);
        var fileName = $"islemler_{DateTime.Today:yyyyMMdd}.csv";

        return new ExportFile(content, "text/csv", fileName);
    }
}