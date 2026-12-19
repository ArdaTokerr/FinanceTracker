using FinanceTracker.Application.Auth;
using FinanceTracker.Application.Categories;
using FinanceTracker.Application.Common.Exceptions;
using FinanceTracker.Application.Common.Interfaces;
using FinanceTracker.Domain.Entities;
using FluentValidation;
using Moq;

namespace FinanceTracker.Application.Tests.Auth;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<ICategoryRepository> _categoryRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("HASHED");
        _tokenService.Setup(t => t.CreateToken(It.IsAny<User>()))
                     .Returns(new AuthToken("fake-token", DateTime.UtcNow.AddHours(1)));

        _sut = new AuthService(
            _userRepository.Object,
            _categoryRepository.Object,
            _passwordHasher.Object,
            _tokenService.Object,
            _currentUser.Object,
            new RegisterRequestValidator(),
            new LoginRequestValidator());
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_StoresHashNotPasswordAndCreatesDefaultCategories()
    {
        User? added = null;
        _userRepository.Setup(r => r.Add(It.IsAny<User>())).Callback<User>(u => added = u);

        var result = await _sut.RegisterAsync(new RegisterRequest("  Test@Example.com ", "Sifre1234", "Test Kullanıcı"));

        Assert.NotNull(added);
        Assert.Equal("HASHED", added.PasswordHash);         // şifrenin kendisi değil, hash'i
        Assert.Equal("test@example.com", added.Email);      // küçük harfe çevrilmiş ve kırpılmış
        Assert.Equal("fake-token", result.AccessToken);
        _categoryRepository.Verify(r => r.Add(It.Is<Category>(c => c.UserId == added.Id)), Times.Exactly(7));
        _userRepository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_EmailAlreadyExists_ThrowsConflict()
    {
        _userRepository.Setup(r => r.EmailExistsAsync("test@example.com")).ReturnsAsync(true);

        // Farklı yazım, aynı e-posta: normalize edildiği için yakalanmalı
        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.RegisterAsync(new RegisterRequest("TEST@example.com", "Sifre1234", "Test")));

        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [Theory]
    [InlineData("Kisa1")]        // 8 karakterden kısa
    [InlineData("sifre1234")]    // büyük harf yok
    [InlineData("SifreSifre")]   // rakam yok
    public async Task RegisterAsync_WeakPassword_ThrowsValidationException(string password)
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.RegisterAsync(new RegisterRequest("test@example.com", password, "Test")));
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorized()
    {
        var user = new User { Email = "test@example.com", PasswordHash = "HASHED", FullName = "Test" };
        _userRepository.Setup(r => r.GetByEmailAsync("test@example.com")).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify("HASHED", "YanlisSifre1")).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.LoginAsync(new LoginRequest("test@example.com", "YanlisSifre1")));

        _tokenService.Verify(t => t.CreateToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsSameUnauthorizedError()
    {
        _userRepository.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.LoginAsync(new LoginRequest("yok@example.com", "Sifre1234")));

        Assert.Equal("E-posta veya şifre hatalı.", ex.Message);   // kullanıcı yok mu, şifre mi yanlış belli olmamalı
    }

    [Fact]
    public async Task LoginAsync_CorrectCredentials_ReturnsToken()
    {
        var user = new User { Email = "test@example.com", PasswordHash = "HASHED", FullName = "Test" };
        _userRepository.Setup(r => r.GetByEmailAsync("test@example.com")).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify("HASHED", "Sifre1234")).Returns(true);

        var result = await _sut.LoginAsync(new LoginRequest("Test@Example.com", "Sifre1234"));

        Assert.Equal("fake-token", result.AccessToken);
        Assert.Equal(user.Id, result.User.Id);
    }
}