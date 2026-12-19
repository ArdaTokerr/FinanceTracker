using FinanceTracker.Domain.Entities;

namespace FinanceTracker.Application.Auth;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(Guid id);
    Task<bool> EmailExistsAsync(string email);
    void Add(User user);
    Task SaveChangesAsync();
}