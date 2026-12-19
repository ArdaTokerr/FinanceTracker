using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace FinanceTracker.Infrastructure.Auth;

public class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password)
    {
        try
        {
            var result = _hasher.VerifyHashedPassword(null!, passwordHash, password);
            return result != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            // Geçersiz formattaki hash (ör. demo kullanıcının "not-set" değeri) → giriş başarısız
            return false;
        }
    }
}