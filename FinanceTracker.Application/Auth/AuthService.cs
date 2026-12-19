using FinanceTracker.Application.Categories;
using FinanceTracker.Application.Common.Exceptions;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FluentValidation;

namespace FinanceTracker.Application.Auth;

public class AuthService(
    IUserRepository userRepository,
    ICategoryRepository categoryRepository,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ICurrentUserService currentUser,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : IAuthService
{
    // Yeni kullanıcı boş bir ekranla karşılaşmasın
    private static readonly (string Name, TransactionType Type, string Color)[] DefaultCategories =
    [
        ("Maaş",        TransactionType.Income,  "#2E7D32"),
        ("Diğer Gelir", TransactionType.Income,  "#66BB6A"),
        ("Market",      TransactionType.Expense, "#EF6C00"),
        ("Kira",        TransactionType.Expense, "#C62828"),
        ("Faturalar",   TransactionType.Expense, "#6A1B9A"),
        ("Ulaşım",      TransactionType.Expense, "#1565C0"),
        ("Eğlence",     TransactionType.Expense, "#AD1457")
    ];

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        await registerValidator.ValidateAndThrowAsync(request);

        var email = NormalizeEmail(request.Email);
        if (await userRepository.EmailExistsAsync(email))
            throw new ConflictException("Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var.");

        var user = new User
        {
            Email = email,
            FullName = request.FullName.Trim(),
            PasswordHash = passwordHasher.Hash(request.Password)   // şifrenin kendisi asla saklanmaz
        };
        userRepository.Add(user);

        foreach (var (name, type, color) in DefaultCategories)
            categoryRepository.Add(new Category { Name = name, Type = type, Color = color, UserId = user.Id });

        // Kullanıcı ve kategorileri tek SaveChanges ile, tek transaction'da kaydedilir:
        // ya hepsi kaydolur ya hiçbiri
        await userRepository.SaveChangesAsync();

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        await loginValidator.ValidateAndThrowAsync(request);

        var user = await userRepository.GetByEmailAsync(NormalizeEmail(request.Email));

        // "Kullanıcı yok" ve "şifre yanlış" için AYNI mesaj: saldırgan hangi
        // e-postaların sistemde kayıtlı olduğunu deneme yoluyla öğrenemesin
        if (user is null || !passwordHasher.Verify(user.PasswordHash, request.Password))
            throw new UnauthorizedException("E-posta veya şifre hatalı.");

        return CreateResponse(user);
    }

    public async Task<UserDto> GetCurrentUserAsync()
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId)
                   ?? throw new NotFoundException("Kullanıcı", currentUser.UserId);

        return ToDto(user);
    }

    private AuthResponse CreateResponse(User user)
    {
        var token = tokenService.CreateToken(user);
        return new AuthResponse(token.AccessToken, token.ExpiresAt, ToDto(user));
    }

    private static UserDto ToDto(User user) => new(user.Id, user.Email, user.FullName);

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}