using FinanceTracker.Application.Categories;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Infrastructure.Repositories;

public class CategoryRepository(AppDbContext context) : ICategoryRepository
{
    public Task<List<Category>> GetAllAsync(Guid userId) =>
        context.Categories
            .AsNoTracking()   // sadece okuyacağız, takip etmeye gerek yok → daha hızlı
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Type).ThenBy(c => c.Name)
            .ToListAsync();

    public Task<Category?> GetByIdAsync(Guid id, Guid userId) =>
        context.Categories.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

    public Task<bool> NameExistsAsync(Guid userId, string name, TransactionType type, Guid? excludeId = null) =>
        context.Categories.AnyAsync(c =>
            c.UserId == userId &&
            c.Type == type &&
            c.Name.ToLower() == name.ToLower() &&
            c.Id != excludeId);

    public Task<bool> HasTransactionsAsync(Guid categoryId) =>
        context.Transactions.AnyAsync(t => t.CategoryId == categoryId);

    public void Add(Category category) => context.Categories.Add(category);

    public void Remove(Category category) => context.Categories.Remove(category);

    public Task SaveChangesAsync() => context.SaveChangesAsync();
}