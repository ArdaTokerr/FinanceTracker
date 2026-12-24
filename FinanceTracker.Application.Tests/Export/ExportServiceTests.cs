using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Application.Export;
using FinanceTracker.Application.Transactions;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using Moq;

namespace FinanceTracker.Application.Tests.Export;

public class ExportServiceTests
{
    [Fact]
    public async Task ExportTransactionsCsvAsync_MapsTransactionsToRowsWithTurkishTypeNames()
    {
        var userId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(u => u.UserId).Returns(userId);

        var salary = new Category { Name = "Maaş", Type = TransactionType.Income, UserId = userId };
        var market = new Category { Name = "Market", Type = TransactionType.Expense, UserId = userId };

        var repository = new Mock<ITransactionRepository>();
        repository.Setup(r => r.GetForExportAsync(userId, null, null)).ReturnsAsync(
        [
            new Transaction { Amount = 30_000m, Date = new DateOnly(2026, 12, 1), Type = TransactionType.Income, Category = salary, CategoryId = salary.Id },
            new Transaction { Amount = 450.75m, Date = new DateOnly(2026, 12, 5), Type = TransactionType.Expense, Category = market, CategoryId = market.Id, Description = "Haftalık" }
        ]);

        List<TransactionExportRow>? writtenRows = null;
        var csvWriter = new Mock<ICsvWriter>();
        csvWriter.Setup(w => w.Write(It.IsAny<IEnumerable<TransactionExportRow>>()))
                 .Callback<IEnumerable<TransactionExportRow>>(rows => writtenRows = rows.ToList())
                 .Returns(new byte[] { 1, 2, 3 });

        var sut = new ExportService(repository.Object, csvWriter.Object, currentUser.Object, new ExportQueryValidator());

        var result = await sut.ExportTransactionsCsvAsync(new ExportQuery());

        Assert.NotNull(writtenRows);
        Assert.Equal(2, writtenRows.Count);
        Assert.Equal("Gelir", writtenRows[0].Type);
        Assert.Equal("Gider", writtenRows[1].Type);
        Assert.Equal("Market", writtenRows[1].Category);
        Assert.Equal("text/csv", result.ContentType);
        Assert.EndsWith(".csv", result.FileName);
    }
}