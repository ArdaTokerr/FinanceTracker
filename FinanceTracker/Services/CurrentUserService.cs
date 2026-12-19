using System.Security.Claims;
using FinanceTracker.Application.Common.Exceptions;
using FinanceTracker.Application.Common.Interfaces;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FinanceTracker.Services;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid UserId
    {
        get
        {
            var sub = httpContextAccessor.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return Guid.TryParse(sub, out var userId)
                ? userId
                : throw new UnauthorizedException("Kullanıcı kimliği doğrulanamadı.");
        }
    }
}