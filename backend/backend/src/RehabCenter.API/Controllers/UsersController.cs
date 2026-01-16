using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RehabCenterDbContext _context;

    public UsersController(UserManager<ApplicationUser> userManager, RehabCenterDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    /// <summary>
    /// Получить список всех активных пользователей (для создания бесед)
    /// </summary>
    [HttpGet("active")]
    public async Task<IActionResult> GetActiveUsers()
    {
        try
        {
            var users = await _context.Users
                .Where(u => u.IsActive)
                .Include(u => u.Staff)
                .ToListAsync();

            var result = users.Select(u => new
            {
                id = u.Id,
                userId = u.Id, // Для совместимости с messenger service
                firstName = u.FirstName ?? string.Empty,
                lastName = u.LastName ?? string.Empty,
                middleName = u.MiddleName ?? string.Empty,
                email = u.Email ?? string.Empty,
                position = u.Staff?.Position ?? string.Empty,
                fullName = $"{u.LastName} {u.FirstName} {u.MiddleName ?? ""}".Trim(),
            })
            .OrderBy(u => u.lastName)
            .ThenBy(u => u.firstName)
            .ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении пользователей", error = ex.Message });
        }
    }
}





