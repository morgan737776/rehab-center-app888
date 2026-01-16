using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Entities.Rehab;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с Мультидисциплинарной Бригадой (МДБ)
/// </summary>
public class MdtService : IMdtService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<MdtService> _logger;

    public MdtService(
        RehabCenterDbContext context,
        ILogger<MdtService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<MdtMeetingDto> CreateMeetingAsync(CreateMdtMeetingDto dto, Guid userId, CancellationToken cancellationToken = default)
    {
        // Используем транзакцию для атомарности операций
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // 1. Получаем эпизод реабилитации
            var cycle = await _context.RehabCycles
                .Include(c => c.Patient)
                .Include(c => c.RehabilitationCourse)
                .FirstOrDefaultAsync(c => c.Id == dto.RehabCycleId && !c.IsDeleted, cancellationToken);

            if (cycle == null)
                throw new KeyNotFoundException($"RehabCycle with ID {dto.RehabCycleId} not found");

            // 2. Создаем Encounter (услуга "Консилиум")
            var encounter = await CreateEncounterForMdtAsync(cycle, dto.MeetingDate, userId, cancellationToken);

            // 3. Генерируем номер протокола
            var protocolNumber = await GenerateProtocolNumberAsync(cancellationToken);

            // 4. Создаем встречу МДБ
            var meeting = new MdtMeeting
            {
                RehabCycleId = dto.RehabCycleId,
                EncounterId = encounter.Id,
                ProtocolNumber = protocolNumber,
                MeetingDate = dto.MeetingDate,
                ParticipantsJson = JsonSerializer.Serialize(dto.Participants ?? new List<MdtParticipantDto>()),
                Conclusion = dto.Conclusion,
                Recommendations = dto.Recommendations,
                Status = MdtMeetingStatus.Draft,
                CreatedByStaffId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            await _context.MdtMeetings.AddAsync(meeting, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            // 5. Связываем цели реабилитации (если указаны)
            if (dto.DiscussedGoalIds != null && dto.DiscussedGoalIds.Any())
            {
                var goals = await _context.RehabGoals
                    .Where(g => dto.DiscussedGoalIds.Contains(g.Id) && !g.IsDeleted)
                    .ToListAsync(cancellationToken);

                foreach (var goal in goals)
                {
                    // Используем явную связь через промежуточную таблицу
                    await _context.Database.ExecuteSqlRawAsync(
                        "INSERT INTO \"MdtMeetingRehabGoals\" (\"MdtMeetingId\", \"RehabGoalId\") VALUES ({0}, {1})",
                        meeting.Id, goal.Id);
                }
            }

            // 6. Бронируем слоты в расписании для участников
            await BookSlotsForParticipantsAsync(dto.Participants ?? new List<MdtParticipantDto>(), dto.MeetingDate, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("MdtMeeting {MeetingId} created with ProtocolNumber {ProtocolNumber} for RehabCycle {CycleId}",
                meeting.Id, protocolNumber, dto.RehabCycleId);

            return await GetMeetingAsync(meeting.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<MdtMeetingDto> GetMeetingAsync(Guid meetingId, CancellationToken cancellationToken = default)
    {
        var meeting = await _context.MdtMeetings
            .Include(m => m.RehabCycle)
                .ThenInclude(c => c.Patient)
            .Include(m => m.Encounter)
            .Include(m => m.CreatedByStaff)
            .Include(m => m.SignedByStaff)
            .Include(m => m.DiscussedGoals)
            .FirstOrDefaultAsync(m => m.Id == meetingId && !m.IsDeleted, cancellationToken);

        if (meeting == null)
            throw new KeyNotFoundException($"MdtMeeting with ID {meetingId} not found");

        return MapToDto(meeting);
    }

    public async Task<List<MdtMeetingDto>> GetMeetingsByCycleAsync(Guid cycleId, CancellationToken cancellationToken = default)
    {
        var meetings = await _context.MdtMeetings
            .Include(m => m.CreatedByStaff)
            .Include(m => m.SignedByStaff)
            .Include(m => m.DiscussedGoals)
            .Where(m => m.RehabCycleId == cycleId && !m.IsDeleted)
            .OrderByDescending(m => m.MeetingDate)
            .ToListAsync(cancellationToken);

        return meetings.Select(MapToDto).ToList();
    }

    public async Task<MdtMeetingDto> UpdateMeetingAsync(Guid meetingId, UpdateMdtMeetingDto dto, Guid userId, CancellationToken cancellationToken = default)
    {
        var meeting = await _context.MdtMeetings
            .FirstOrDefaultAsync(m => m.Id == meetingId && !m.IsDeleted, cancellationToken);

        if (meeting == null)
            throw new KeyNotFoundException($"MdtMeeting with ID {meetingId} not found");

        if (dto.MeetingDate.HasValue)
            meeting.MeetingDate = dto.MeetingDate.Value;

        if (dto.Participants != null)
            meeting.ParticipantsJson = JsonSerializer.Serialize(dto.Participants);

        if (dto.Conclusion != null)
            meeting.Conclusion = dto.Conclusion;

        if (dto.Recommendations != null)
            meeting.Recommendations = dto.Recommendations;

        if (dto.Status.HasValue)
            meeting.Status = dto.Status.Value;

        meeting.UpdatedAt = DateTime.UtcNow;

        // Обновляем связи с целями
        if (dto.DiscussedGoalIds != null)
        {
            // Удаляем старые связи
            await _context.Database.ExecuteSqlRawAsync(
                "DELETE FROM \"MdtMeetingRehabGoals\" WHERE \"MdtMeetingId\" = {0}",
                meetingId);

            // Добавляем новые связи
            if (dto.DiscussedGoalIds.Any())
            {
                var goals = await _context.RehabGoals
                    .Where(g => dto.DiscussedGoalIds.Contains(g.Id) && !g.IsDeleted)
                    .ToListAsync(cancellationToken);

                foreach (var goal in goals)
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        "INSERT INTO \"MdtMeetingRehabGoals\" (\"MdtMeetingId\", \"RehabGoalId\") VALUES ({0}, {1})",
                        meetingId, goal.Id);
                }
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("MdtMeeting {MeetingId} updated by User {UserId}", meetingId, userId);

        return await GetMeetingAsync(meetingId, cancellationToken);
    }

    public async Task<MdtMeetingDto> SignProtocolAsync(Guid meetingId, Guid signedByStaffId, CancellationToken cancellationToken = default)
    {
        var meeting = await _context.MdtMeetings
            .FirstOrDefaultAsync(m => m.Id == meetingId && !m.IsDeleted, cancellationToken);

        if (meeting == null)
            throw new KeyNotFoundException($"MdtMeeting with ID {meetingId} not found");

        meeting.Status = MdtMeetingStatus.Signed;
        meeting.SignedAt = DateTime.UtcNow;
        meeting.SignedByStaffId = signedByStaffId;
        meeting.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("MdtMeeting {MeetingId} signed by Staff {StaffId}", meetingId, signedByStaffId);

        return await GetMeetingAsync(meetingId, cancellationToken);
    }

    public async Task<byte[]> GenerateProtocolAsync(Guid meetingId, string format = "pdf", CancellationToken cancellationToken = default)
    {
        var meeting = await _context.MdtMeetings
            .Include(m => m.RehabCycle)
                .ThenInclude(c => c.Patient)
            .Include(m => m.CreatedByStaff)
            .Include(m => m.DiscussedGoals)
                .ThenInclude(g => g.ICFCode)
            .FirstOrDefaultAsync(m => m.Id == meetingId && !m.IsDeleted, cancellationToken);

        if (meeting == null)
            throw new KeyNotFoundException($"MdtMeeting with ID {meetingId} not found");

        // Парсим участников
        var participants = JsonSerializer.Deserialize<List<MdtParticipantDto>>(meeting.ParticipantsJson ?? "[]") ?? new List<MdtParticipantDto>();

        // TODO: В будущем можно использовать DocumentGenerationService для генерации PDF

        // Генерируем простой HTML протокол (можно заменить на PDF через библиотеку)
        var html = GenerateProtocolHtml(meeting, participants);
        
        if (format.ToLower() == "pdf")
        {
            // TODO: Конвертировать HTML в PDF (можно использовать библиотеку типа QuestPDF или iTextSharp)
            throw new NotImplementedException("PDF generation is not yet implemented. Use format='html' for now.");
        }

        return System.Text.Encoding.UTF8.GetBytes(html);
    }

    // Приватные методы

    private async Task<Encounter> CreateEncounterForMdtAsync(RehabCycle cycle, DateTime meetingDate, Guid userId, CancellationToken cancellationToken)
    {
        // Ищем или создаем услугу "Консилиум"
        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.Name.Contains("Консилиум") || s.Name.Contains("МДБ"), cancellationToken);

        if (service == null)
        {
            // Создаем услугу "Консилиум МДБ" если не существует
            service = new Service
            {
                Name = "Консилиум МДБ",
                Description = "Консилиум мультидисциплинарной бригады",
                Category = ServiceCategory.Consultation,
                ServiceType = ServiceType.Medical,
                DurationMinutes = 60, // 1 час
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };
            await _context.Services.AddAsync(service, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Создаем Encounter
        var encounter = new Encounter
        {
            PatientId = cycle.PatientId,
            StaffId = userId, // Врач, создавший встречу
            StartTime = meetingDate,
            Type = EncounterType.Consultation,
            Status = EncounterStatus.Scheduled,
            Class = EncounterClass.Ambulatory,
            ChiefComplaint = "Консилиум МДБ",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        await _context.Encounters.AddAsync(encounter, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return encounter;
    }

    private async Task<string> GenerateProtocolNumberAsync(CancellationToken cancellationToken)
    {
        var currentYear = DateTime.UtcNow.Year;
        var lastProtocol = await _context.MdtMeetings
            .Where(m => m.ProtocolNumber.StartsWith($"МДБ-{currentYear}-"))
            .OrderByDescending(m => m.ProtocolNumber)
            .Select(m => m.ProtocolNumber)
            .FirstOrDefaultAsync(cancellationToken);

        int nextNumber = 1;
        if (lastProtocol != null)
        {
            var parts = lastProtocol.Split('-');
            if (parts.Length == 3 && int.TryParse(parts[2], out int num))
            {
                nextNumber = num + 1;
            }
        }

        return $"МДБ-{currentYear}-{nextNumber:D4}";
    }

    private async Task BookSlotsForParticipantsAsync(List<MdtParticipantDto> participants, DateTime meetingDate, CancellationToken cancellationToken)
    {
        // TODO: Реализовать бронирование слотов в расписании для участников МДБ
        // Это может быть реализовано через AppointmentService или отдельный сервис расписания
        _logger.LogInformation("Booking slots for {Count} participants at {MeetingDate}", participants.Count, meetingDate);
        
        // Пока просто логируем - в реальной системе здесь будет создание Appointment для каждого участника
    }

    private string GenerateProtocolHtml(MdtMeeting meeting, List<MdtParticipantDto> participants)
    {
        var html = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Протокол МДБ {meeting.ProtocolNumber}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 20px; }}
        h1 {{ text-align: center; }}
        table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
        th, td {{ border: 1px solid #000; padding: 8px; text-align: left; }}
        th {{ background-color: #f0f0f0; }}
    </style>
</head>
<body>
    <h1>ПРОТОКОЛ МУЛЬТИДИСЦИПЛИНАРНОЙ БРИГАДЫ</h1>
    <p><strong>Номер протокола:</strong> {meeting.ProtocolNumber}</p>
    <p><strong>Дата проведения:</strong> {meeting.MeetingDate:dd.MM.yyyy HH:mm}</p>
    
    <h2>Участники МДБ</h2>
    <table>
        <tr>
            <th>ФИО</th>
            <th>Роль</th>
            <th>Присутствие</th>
        </tr>
";

        foreach (var participant in participants)
        {
            html += $@"
        <tr>
            <td>{participant.StaffName ?? "Не указано"}</td>
            <td>{participant.Role ?? "Не указано"}</td>
            <td>{(participant.IsPresent ? "Присутствовал" : "Отсутствовал")}</td>
        </tr>
";
        }

        html += $@"
    </table>
    
    <h2>Заключение МДБ</h2>
    <p>{meeting.Conclusion ?? "Не указано"}</p>
    
    <h2>Рекомендации</h2>
    <p>{meeting.Recommendations ?? "Не указано"}</p>
    
    <h2>Обсуждаемые цели реабилитации</h2>
    <ul>
";

        foreach (var goal in meeting.DiscussedGoals)
        {
            html += $@"        <li>{goal.ICFCode?.Code ?? "N/A"} - {goal.Description ?? goal.ICFCode?.Description ?? "Не указано"}</li>
";
        }

        html += $@"
    </ul>
    
    <p style='margin-top: 40px;'>
        <strong>Подпись:</strong> {meeting.SignedByStaff?.FullName ?? "Не подписано"}
        <br>
        <strong>Дата подписания:</strong> {(meeting.SignedAt?.ToString("dd.MM.yyyy HH:mm") ?? "Не подписано")}
    </p>
</body>
</html>";

        return html;
    }

    private MdtMeetingDto MapToDto(MdtMeeting meeting)
    {
        var participants = JsonSerializer.Deserialize<List<MdtParticipantDto>>(meeting.ParticipantsJson ?? "[]") ?? new List<MdtParticipantDto>();

        // Заполняем имена участников
        foreach (var participant in participants)
        {
            var staff = _context.Staff.FirstOrDefault(s => s.Id == participant.StaffId && !s.IsDeleted);
            if (staff != null)
            {
                participant.StaffName = staff.FullName;
            }
        }

        return new MdtMeetingDto
        {
            Id = meeting.Id,
            RehabCycleId = meeting.RehabCycleId,
            EncounterId = meeting.EncounterId,
            ProtocolNumber = meeting.ProtocolNumber,
            MeetingDate = meeting.MeetingDate,
            ParticipantsJson = meeting.ParticipantsJson,
            Participants = participants,
            Conclusion = meeting.Conclusion,
            Recommendations = meeting.Recommendations,
            Status = meeting.Status,
            CreatedByStaffId = meeting.CreatedByStaffId,
            CreatedByStaffName = meeting.CreatedByStaff?.FullName,
            SignedAt = meeting.SignedAt,
            SignedByStaffId = meeting.SignedByStaffId,
            SignedByStaffName = meeting.SignedByStaff?.FullName,
            ProtocolDocumentId = meeting.ProtocolDocumentId,
            DiscussedGoalIds = meeting.DiscussedGoals.Select(g => g.Id).ToList(),
            CreatedAt = meeting.CreatedAt,
            UpdatedAt = meeting.UpdatedAt,
        };
    }
}

