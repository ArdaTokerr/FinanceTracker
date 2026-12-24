namespace FinanceTracker.Application.Export;

public interface IExportService
{
    Task<ExportFile> ExportTransactionsCsvAsync(ExportQuery query);
}