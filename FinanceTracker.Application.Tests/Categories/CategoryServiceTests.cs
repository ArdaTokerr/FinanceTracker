using FinanceTracker.Application.Categories;
using FinanceTracker.Application.Common.Exceptions;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FluentValidation;
using Moq;

namespace FinanceTracker.Application.Tests.Categories;

public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _repository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly CategoryService _sut; // sut = "system under test", test edilen nesne

    public CategoryServiceTests()
    {
        _currentUser.Setup(u => u.UserId).Returns(_userId);

        _sut = new CategoryService(
            _repository.Object,
            _currentUser.Object,
            new CreateCategoryRequestValidator(),
            new UpdateCategoryRequestValidator());
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_AddsCategoryForCurrentUserAndSaves()
    {
        // Arrange
        Category? added = null;
        _repository.Setup(r => r.Add(It.IsAny<Category>()))
                   .Callback<Category>(c => added = c);   // Add'e gönderilen nesneyi yakala

        var request = new CreateCategoryRequest("  Market  ", TransactionType.Expense, "#FF5733");

        // Act
        var result = await _sut.CreateAsync(request);

        // Assert
        Assert.NotNull(added);
        Assert.Equal(_userId, added.UserId);
        Assert.Equal("Market", result.Name);            // baştaki/sondaki boşluklar temizlenmeli
        Assert.Equal(TransactionType.Expense, result.Type);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithoutColor_UsesDefaultColor()
    {
        var result = await _sut.CreateAsync(new CreateCategoryRequest("Kira", TransactionType.Expense, null));

        Assert.Equal("#808080", result.Color);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ThrowsConflictAndDoesNotSave()
    {
        _repository.Setup(r => r.NameExistsAsync(_userId, "Market", TransactionType.Expense, It.IsAny<Guid?>()))
                   .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateAsync(new CreateCategoryRequest("Market", TransactionType.Expense, null)));

        _repository.Verify(r => r.Add(It.IsAny<Category>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Theory]
    [InlineData("", "#FF5733")]          // boş isim
    [InlineData("Market", "kırmızı")]    // geçersiz renk formatı
    [InlineData("Market", "#FFF")]       // kısa hex
    public async Task CreateAsync_InvalidRequest_ThrowsValidationException(string name, string color)
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.CreateAsync(new CreateCategoryRequest(name, TransactionType.Expense, color)));

        _repository.Verify(r => r.Add(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_CategoryNotFoundOrBelongsToAnotherUser_ThrowsNotFound()
    {
        // Repository başka kullanıcının kaydı için null döner (sorguda UserId filtresi var)
        _repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _userId))
                   .ReturnsAsync((Category?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteAsync_CategoryHasTransactions_ThrowsConflictAndDoesNotRemove()
    {
        var category = new Category { Name = "Market", Type = TransactionType.Expense, UserId = _userId };
        _repository.Setup(r => r.GetByIdAsync(category.Id, _userId)).ReturnsAsync(category);
        _repository.Setup(r => r.HasTransactionsAsync(category.Id)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.DeleteAsync(category.Id));

        _repository.Verify(r => r.Remove(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_CategoryWithoutTransactions_RemovesAndSaves()
    {
        var category = new Category { Name = "Hobi", Type = TransactionType.Expense, UserId = _userId };
        _repository.Setup(r => r.GetByIdAsync(category.Id, _userId)).ReturnsAsync(category);
        _repository.Setup(r => r.HasTransactionsAsync(category.Id)).ReturnsAsync(false);

        await _sut.DeleteAsync(category.Id);

        _repository.Verify(r => r.Remove(category), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }
}