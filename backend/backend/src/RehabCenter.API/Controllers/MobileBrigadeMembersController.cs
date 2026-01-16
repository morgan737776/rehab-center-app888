using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Entities;
using RehabCenter.API.Helpers;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/mobile-brigade-members")]
[Authorize]
public class MobileBrigadeMembersController : ControllerBase
{
    private readonly RehabCenterDbContext _context;

    public MobileBrigadeMembersController(RehabCenterDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Получить всех участников всех бригад
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAllMembers([FromQuery] Guid? brigadeId)
    {
        try
        {
            var query = _context.MobileBrigadeMembers
                .Where(mbm => !mbm.IsDeleted && mbm.IsActive)
                .Include(mbm => mbm.Staff)
                .Include(mbm => mbm.MobileBrigade)
                .AsQueryable();

            if (brigadeId.HasValue)
                query = query.Where(mbm => mbm.MobileBrigadeId == brigadeId.Value);

            var members = await query
                .OrderBy(mbm => mbm.MobileBrigade.Name)
                .ThenBy(mbm => mbm.Role)
                .Select(mbm => new
                {
                    mbm.Id,
                    mbm.MobileBrigadeId,
                    BrigadeName = mbm.MobileBrigade.Name,
                    StaffId = mbm.StaffId,
                    StaffName = $"{mbm.Staff.LastName} {mbm.Staff.FirstName} {mbm.Staff.MiddleName}".Trim(),
                    StaffPosition = mbm.Staff.Position,
                    mbm.Role,
                    mbm.IsActive,
                    mbm.StartDate,
                    mbm.EndDate,
                    mbm.Notes
                })
                .ToListAsync();

            return Ok(members);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении участников бригад", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить участников конкретной бригады
    /// </summary>
    [HttpGet("brigade/{brigadeId}")]
    public async Task<IActionResult> GetBrigadeMembers(Guid brigadeId)
    {
        try
        {
            var members = await _context.MobileBrigadeMembers
                .Where(mbm => mbm.MobileBrigadeId == brigadeId && !mbm.IsDeleted && mbm.IsActive)
                .Include(mbm => mbm.Staff)
                .OrderBy(mbm => mbm.Role)
                .Select(mbm => new
                {
                    mbm.Id,
                    mbm.MobileBrigadeId,
                    StaffId = mbm.StaffId,
                    StaffName = $"{mbm.Staff.LastName} {mbm.Staff.FirstName} {mbm.Staff.MiddleName}".Trim(),
                    StaffPosition = mbm.Staff.Position,
                    mbm.Role,
                    mbm.IsActive,
                    mbm.StartDate,
                    mbm.EndDate,
                    mbm.Notes
                })
                .ToListAsync();

            return Ok(members);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении участников бригады", error = ex.Message });
        }
    }

    /// <summary>
    /// Добавить участника в бригаду (комплектование)
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AddMember([FromBody] AddBrigadeMemberDto dto)
    {
        try
        {
            var brigade = await _context.MobileBrigades
                .FirstOrDefaultAsync(b => b.Id == dto.MobileBrigadeId && !b.IsDeleted);

            if (brigade == null)
                return NotFound(new { message = "Мобильная бригада не найдена" });

            var staff = await _context.Staff
                .FirstOrDefaultAsync(s => s.Id == dto.StaffId && !s.IsDeleted && s.IsActive);

            if (staff == null)
                return BadRequest(new { message = "Сотрудник не найден или неактивен" });

            // Проверяем, не состоит ли уже сотрудник в этой бригаде
            var existingMember = await _context.MobileBrigadeMembers
                .FirstOrDefaultAsync(mbm => 
                    mbm.MobileBrigadeId == dto.MobileBrigadeId && 
                    mbm.StaffId == dto.StaffId && 
                    !mbm.IsDeleted && 
                    mbm.IsActive);

            if (existingMember != null)
                return BadRequest(new { message = "Сотрудник уже является участником этой бригады" });

            var member = new MobileBrigadeMember
            {
                MobileBrigadeId = dto.MobileBrigadeId,
                StaffId = dto.StaffId,
                Role = dto.Role,
                IsActive = true,
                StartDate = DateTimeHelper.ToUtc(dto.StartDate ?? DateTime.UtcNow),
                EndDate = dto.EndDate.HasValue ? DateTimeHelper.ToUtc(dto.EndDate.Value) : null,
                Notes = dto.Notes
            };

            _context.MobileBrigadeMembers.Add(member);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetBrigadeMembers), new { brigadeId = dto.MobileBrigadeId }, new
            {
                member.Id,
                member.MobileBrigadeId,
                member.StaffId,
                member.Role,
                member.IsActive
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при добавлении участника в бригаду", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить участника из бригады
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> RemoveMember(Guid id)
    {
        try
        {
            var member = await _context.MobileBrigadeMembers
                .FirstOrDefaultAsync(mbm => mbm.Id == id && !mbm.IsDeleted);

            if (member == null)
                return NotFound(new { message = "Участник бригады не найден" });

            member.IsActive = false;
            member.EndDate = DateTime.UtcNow;
            member.IsDeleted = true;
            member.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Участник успешно удален из бригады" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при удалении участника из бригады", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить информацию об участнике
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateMember(Guid id, [FromBody] UpdateBrigadeMemberDto dto)
    {
        try
        {
            var member = await _context.MobileBrigadeMembers
                .FirstOrDefaultAsync(mbm => mbm.Id == id && !mbm.IsDeleted);

            if (member == null)
                return NotFound(new { message = "Участник бригады не найден" });

            if (!string.IsNullOrEmpty(dto.Role))
                member.Role = dto.Role;

            if (dto.IsActive.HasValue)
                member.IsActive = dto.IsActive.Value;

            if (dto.StartDate.HasValue)
                member.StartDate = DateTimeHelper.ToUtc(dto.StartDate.Value);

            if (dto.EndDate.HasValue)
                member.EndDate = DateTimeHelper.ToUtc(dto.EndDate.Value);

            if (dto.Notes != null)
                member.Notes = dto.Notes;

            member.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(member);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при обновлении участника бригады", error = ex.Message });
        }
    }
}

public class AddBrigadeMemberDto
{
    public Guid MobileBrigadeId { get; set; }
    public Guid StaffId { get; set; }
    public string Role { get; set; } = string.Empty; // "Врач", "Медсестра", "Водитель", "Реабилитолог"
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Notes { get; set; }
}

public class UpdateBrigadeMemberDto
{
    public string? Role { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Notes { get; set; }
}



