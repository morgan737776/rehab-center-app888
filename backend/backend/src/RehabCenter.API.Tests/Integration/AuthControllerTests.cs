using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using Xunit;

namespace RehabCenter.API.Tests.Integration;

/// <summary>
/// Integration тесты для AuthController
/// </summary>
public class AuthControllerTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly RehabCenterDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IServiceScope _scope;

    public AuthControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _scope = _factory.Services.CreateScope();
        _context = _scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
        _userManager = _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    }

    [Fact]
    public async Task POST_Auth_Login_ValidCredentials_ReturnsOk()
    {
        // Arrange
        var user = new ApplicationUser
        {
            UserName = "test@example.com",
            Email = "test@example.com",
            FirstName = "Тест",
            LastName = "Пользователь",
            IsActive = true,
        };
        await _userManager.CreateAsync(user, "Test123!");
        
        var loginRequest = new
        {
            Email = "test@example.com",
            Password = "Test123!",
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<object>();
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task POST_Auth_Login_InvalidCredentials_ReturnsUnauthorized()
    {
        // Arrange
        var loginRequest = new
        {
            Email = "invalid@example.com",
            Password = "WrongPassword",
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GET_Auth_Profile_WithValidToken_ReturnsOk()
    {
        // Arrange - создаем пользователя и логинимся
        var user = new ApplicationUser
        {
            UserName = "profiletest@example.com",
            Email = "profiletest@example.com",
            FirstName = "Профиль",
            LastName = "Тест",
            IsActive = true,
        };
        await _userManager.CreateAsync(user, "Test123!");

        var loginRequest = new { Email = "profiletest@example.com", Password = "Test123!" };
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<dynamic>();
        
        // Получаем токен из ответа
        var token = loginResult?.GetType().GetProperty("accessToken")?.GetValue(loginResult)?.ToString();
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/auth/profile");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var profile = await response.Content.ReadFromJsonAsync<object>();
        profile.Should().NotBeNull();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _scope.Dispose();
        _client.Dispose();
    }
}


