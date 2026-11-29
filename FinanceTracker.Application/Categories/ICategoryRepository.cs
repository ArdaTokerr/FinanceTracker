using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.Categories;

public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync(Guid userId);
    Task<Category?> GetByIdAsync(Guid id, Guid userId);
    Task<bool> NameExistsAsync(Guid userId, string name, TransactionType type, Guid? excludeId = null);
    Task<bool> HasTransactionsAsync(Guid categoryId);
    void Add(Category category);
    void Remove(Category category);
    Task SaveChangesAsync();
}