using FinanceTracker.Application.Categories;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Application.Transactions;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FluentValidation;
using Moq;

namespace FinanceTracker.Application.Tests.Transactions;

public class TransactionServiceTests
{
    private readonly Mock<ITransactionRepository> _transactionRepository = new();
    private readonly Mock<ICategoryRepository> _categoryRepository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly TransactionService _sut;

    private static readonly DateOnly Yesterday = DateOnly.FromDateTime(DateTime.Today.AddDays(-1));

    public TransactionServiceTests()
    {
        _currentUser.Setup(u => u.UserId).Returns(_userId);

        _sut = new TransactionService(
            _transactionRepository.Object,
            _categoryRepository.Object,
            _currentUser.Object,
            new TransactionRequestValidator(),
            new TransactionFilterValidator());
    }

    // Yardımcı: kullanıcıya ait bir kategori oluştur ve repository'nin onu döndürmesini sağla
    private Category GivenCategory(TransactionType type, string name = "Test")
    {
        var category = new Category { Name = name, Type = type, UserId = _userId };
        _categoryRepository.Setup(r => r.GetByIdAsync(category.Id, _userId)).ReturnsAsync(category);
        return category;
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public async Task CreateAsync_TypeIsTakenFromCategory(TransactionType categoryType)
    {
        var category = GivenCategory(categoryType, "Kategori");

        var result = await _sut.CreateAsync(new TransactionRequest(100m, Yesterday, "Test", category.Id));

        Assert.Equal(categoryType, result.Type);
        Assert.Equal("Kategori", result.CategoryName);
        _transactionRepository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_CategoryNotFound_ThrowsValidationExceptionOnCategoryId()
    {
        _categoryRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _userId))
                           .ReturnsAsync((Category?)null);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.CreateAsync(new TransactionRequest(100m, Yesterday, null, Guid.NewGuid())));

        Assert.Contains(ex.Errors, e => e.PropertyName == "CategoryId");
        _transactionRepository.Verify(r => r.Add(It.IsAny<Transaction>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CreateAsync_NonPositiveAmount_ThrowsValidationException(int amount)
    {
        var category = GivenCategory(TransactionType.Expense);

        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.CreateAsync(new TransactionRequest(amount, Yesterday, null, category.Id)));
    }

    [Fact]
    public async Task CreateAsync_FutureDate_ThrowsValidationException()
    {
        var category = GivenCategory(TransactionType.Expense);
        var tomorrow = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.CreateAsync(new TransactionRequest(100m, tomorrow, null, category.Id)));
    }

    [Fact]
    public async Task UpdateAsync_CategoryChanged_TypeFollowsNewCategory()
    {
        // Arrange: Market (gider) kategorisinde bir işlem var
        var oldCategory = GivenCategory(TransactionType.Expense, "Market");
        var newCategory = GivenCategory(TransactionType.Income, "Maaş");

        var transaction = new Transaction
        {
            Amount = 50m,
            Date = Yesterday,
            Type = TransactionType.Expense,
            CategoryId = oldCategory.Id,
            Category = oldCategory,
            UserId = _userId
        };
        _transactionRepository.Setup(r => r.GetByIdAsync(transaction.Id, _userId)).ReturnsAsync(transaction);

        // Act: işlemi Maaş (gelir) kategorisine taşı
        var result = await _sut.UpdateAsync(transaction.Id, new TransactionRequest(75m, Yesterday, null, newCategory.Id));

        // Assert: tür de otomatik olarak Income olmalı
        Assert.Equal(TransactionType.Income, result.Type);
        Assert.Equal("Maaş", result.CategoryName);
        Assert.Equal(75m, result.Amount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(500)]
    public async Task GetPagedAsync_InvalidPageSize_ThrowsAndDoesNotQueryDatabase(int pageSize)
    {
        var filter = new TransactionFilter { PageSize = pageSize };

        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetPagedAsync(filter));

        _transactionRepository.Verify(
            r => r.GetPagedAsync(It.IsAny<Guid>(), It.IsAny<TransactionFilter>()), Times.Never);
    }
}