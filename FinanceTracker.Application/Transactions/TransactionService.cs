using FinanceTracker.Application.Categories;
using FinanceTracker.Application.Common.Exceptions;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Application.Common.Models;
using FinanceTracker.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;

namespace FinanceTracker.Application.Transactions;

public class TransactionService(
    ITransactionRepository transactionRepository,
    ICategoryRepository categoryRepository,
    ICurrentUserService currentUser,
    IValidator<TransactionRequest> requestValidator,
    IValidator<TransactionFilter> filterValidator) : ITransactionService
{
    public async Task<PagedResult<TransactionDto>> GetPagedAsync(TransactionFilter filter)
    {
        await filterValidator.ValidateAndThrowAsync(filter);
        var result = await transactionRepository.GetPagedAsync(currentUser.UserId, filter);
        return result.Map(ToDto);
    }

    public async Task<TransactionDto> GetByIdAsync(Guid id) =>
        ToDto(await GetOwnTransactionAsync(id));

    public async Task<TransactionDto> CreateAsync(TransactionRequest request)
    {
        await requestValidator.ValidateAndThrowAsync(request);
        var category = await GetOwnCategoryAsync(request.CategoryId);

        var transaction = new Transaction
        {
            Amount = request.Amount,
            Date = request.Date,
            Description = Clean(request.Description),
            Type = category.Type,          // tür kategoriden gelir, kullanıcıdan değil
            CategoryId = category.Id,
            Category = category,
            UserId = currentUser.UserId
        };

        transactionRepository.Add(transaction);
        await transactionRepository.SaveChangesAsync();
        return ToDto(transaction);
    }

    public async Task<TransactionDto> UpdateAsync(Guid id, TransactionRequest request)
    {
        await requestValidator.ValidateAndThrowAsync(request);
        var transaction = await GetOwnTransactionAsync(id);

        if (transaction.CategoryId != request.CategoryId)
        {
            var category = await GetOwnCategoryAsync(request.CategoryId);
            transaction.CategoryId = category.Id;
            transaction.Category = category;
            transaction.Type = category.Type;
        }

        transaction.Amount = request.Amount;
        transaction.Date = request.Date;
        transaction.Description = Clean(request.Description);

        await transactionRepository.SaveChangesAsync();
        return ToDto(transaction);
    }

    public async Task DeleteAsync(Guid id)
    {
        var transaction = await GetOwnTransactionAsync(id);
        transactionRepository.Remove(transaction);
        await transactionRepository.SaveChangesAsync();
    }

    private async Task<Transaction> GetOwnTransactionAsync(Guid id) =>
        await transactionRepository.GetByIdAsync(id, currentUser.UserId)
        ?? throw new NotFoundException("İşlem", id);

    // Geçersiz kategori, istek gövdesindeki bir hata → 404 değil 400 dönmeli
    private async Task<Category> GetOwnCategoryAsync(Guid categoryId) =>
        await categoryRepository.GetByIdAsync(categoryId, currentUser.UserId)
        ?? throw new ValidationException(new[]
        {
            new ValidationFailure(nameof(TransactionRequest.CategoryId), "Seçilen kategori bulunamadı.")
        });

    private static string? Clean(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static TransactionDto ToDto(Transaction t) => new(
        t.Id, t.Amount, t.Date, t.Description, t.Type,
        t.CategoryId, t.Category.Name, t.Category.Color);
}