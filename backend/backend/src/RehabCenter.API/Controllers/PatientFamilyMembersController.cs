using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления членами семьи пациента
/// </summary>
[ApiController]
[Route("api/patients/{patientId}/family-members")]
[Authorize]
public class PatientFamilyMembersController : BaseController
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientFamilyMembersController> _logger;

    public PatientFamilyMembersController(
        RehabCenterDbContext context,
        ILogger<PatientFamilyMembersController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить всех членов семьи пациента
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PatientFamilyMemberDto>>> GetFamilyMembers(Guid patientId)
    {
        try
        {
            var members = await _context.PatientFamilyMembers
                .Where(m => m.PatientId == patientId && !m.IsDeleted)
                .OrderBy(m => m.Priority)
                .ThenBy(m => m.FullName)
                .Select(m => new PatientFamilyMemberDto
                {
                    Id = m.Id,
                    PatientId = m.PatientId,
                    FullName = m.FullName,
                    Relation = m.Relation,
                    DateOfBirth = m.DateOfBirth,
                    Phone = m.Phone,
                    Email = m.Email,
                    Address = m.Address,
                    Priority = m.Priority,
                    HealthStatus = m.HealthStatus,
                    Notes = m.Notes,
                    CreatedAt = m.CreatedAt
                })
                .ToListAsync();

            return Ok(members);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении членов семьи пациента {PatientId}", patientId);
            return StatusCode(500, "Ошибка при получении членов семьи");
        }
    }

    /// <summary>
    /// Получить члена семьи по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<PatientFamilyMemberDto>> GetFamilyMember(Guid patientId, Guid id)
    {
        try
        {
            var member = await _context.PatientFamilyMembers
                .Where(m => m.Id == id && m.PatientId == patientId && !m.IsDeleted)
                .Select(m => new PatientFamilyMemberDto
                {
                    Id = m.Id,
                    PatientId = m.PatientId,
                    FullName = m.FullName,
                    Relation = m.Relation,
                    DateOfBirth = m.DateOfBirth,
                    Phone = m.Phone,
                    Email = m.Email,
                    Address = m.Address,
                    Priority = m.Priority,
                    HealthStatus = m.HealthStatus,
                    Notes = m.Notes,
                    CreatedAt = m.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (member == null)
                return NotFound();

            return Ok(member);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении члена семьи {Id}", id);
            return StatusCode(500, "Ошибка при получении члена семьи");
        }
    }

    /// <summary>
    /// Добавить члена семьи
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<PatientFamilyMemberDto>> CreateFamilyMember(
        Guid patientId,
        [FromBody] CreatePatientFamilyMemberDto dto)
    {
        try
        {
            // Проверка существования пациента
            var patientExists = await _context.Patients
                .AnyAsync(p => p.Id == patientId && !p.IsDeleted);

            if (!patientExists)
                return NotFound("Пациент не найден");

            var member = new Core.Entities.PatientFamilyMember
            {
                PatientId = patientId,
                FullName = dto.FullName,
                Relation = dto.Relation,
                DateOfBirth = dto.DateOfBirth,
                Phone = dto.Phone,
                Email = dto.Email,
                Address = dto.Address,
                Priority = dto.Priority,
                HealthStatus = dto.HealthStatus,
                Notes = dto.Notes
            };

            _context.PatientFamilyMembers.Add(member);
            await _context.SaveChangesAsync();

            var result = new PatientFamilyMemberDto
            {
                Id = member.Id,
                PatientId = member.PatientId,
                FullName = member.FullName,
                Relation = member.Relation,
                DateOfBirth = member.DateOfBirth,
                Phone = member.Phone,
                Email = member.Email,
                Address = member.Address,
                Priority = member.Priority,
                HealthStatus = member.HealthStatus,
                Notes = member.Notes,
                CreatedAt = member.CreatedAt
            };

            return CreatedAtAction(nameof(GetFamilyMember), new { patientId, id = member.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании члена семьи");
            return StatusCode(500, "Ошибка при создании члена семьи");
        }
    }

    /// <summary>
    /// Обновить члена семьи
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<PatientFamilyMemberDto>> UpdateFamilyMember(
        Guid patientId,
        Guid id,
        [FromBody] UpdatePatientFamilyMemberDto dto)
    {
        try
        {
            var member = await _context.PatientFamilyMembers
                .FirstOrDefaultAsync(m => m.Id == id && m.PatientId == patientId && !m.IsDeleted);

            if (member == null)
                return NotFound();

            member.FullName = dto.FullName;
            member.Relation = dto.Relation;
            member.DateOfBirth = dto.DateOfBirth;
            member.Phone = dto.Phone;
            member.Email = dto.Email;
            member.Address = dto.Address;
            member.Priority = dto.Priority;
            member.HealthStatus = dto.HealthStatus;
            member.Notes = dto.Notes;
            member.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = new PatientFamilyMemberDto
            {
                Id = member.Id,
                PatientId = member.PatientId,
                FullName = member.FullName,
                Relation = member.Relation,
                DateOfBirth = member.DateOfBirth,
                Phone = member.Phone,
                Email = member.Email,
                Address = member.Address,
                Priority = member.Priority,
                HealthStatus = member.HealthStatus,
                Notes = member.Notes,
                CreatedAt = member.CreatedAt
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении члена семьи {Id}", id);
            return StatusCode(500, "Ошибка при обновлении члена семьи");
        }
    }

    /// <summary>
    /// Удалить члена семьи
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteFamilyMember(Guid patientId, Guid id)
    {
        try
        {
            var member = await _context.PatientFamilyMembers
                .FirstOrDefaultAsync(m => m.Id == id && m.PatientId == patientId && !m.IsDeleted);

            if (member == null)
                return NotFound();

            member.IsDeleted = true;
            member.DeletedAt = DateTime.UtcNow;
            member.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении члена семьи {Id}", id);
            return StatusCode(500, "Ошибка при удалении члена семьи");
        }
    }
}



