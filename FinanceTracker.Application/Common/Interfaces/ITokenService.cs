using FinanceTracker.Domain.Entities;

namespace FinanceTracker.Application.Common.Interfaces;

public record AuthToken(string AccessToken, DateTime ExpiresAt);

public interface ITokenService
{
    AuthToken CreateToken(User user);
}