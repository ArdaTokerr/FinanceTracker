using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Infrastructure.Persistence;

namespace FinanceTracker.Services;

public class CurrentUserService : ICurrentUserService
{
    // TODO: JWT eklenince kullanıcı ID'si token'dan okunacak
    public Guid UserId => SeedData.DemoUserId;
}