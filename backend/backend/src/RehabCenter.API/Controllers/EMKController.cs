using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.API.Services;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/emk")]
[Authorize]
public class EMKController : ControllerBase
{
    private readonly IEMKService _emkService;

    public EMKController(IEMKService emkService)
    {
        _emkService = emkService;
    }

    /// <summary>
    /// Поиск пациентов в ЭМК
    /// </summary>
    [HttpGet("patients/search")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> SearchPatients([FromQuery] string searchTerm)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return BadRequest(new { message = "Поисковый запрос не может быть пустым" });

            var results = await _emkService.SearchPatientsInEMKAsync(searchTerm);
            return Ok(results);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка поиска пациентов в ЭМК", error = ex.Message });
        }
    }

    /// <summary>
    /// Синхронизировать пациента из ЭМК
    /// </summary>
    [HttpPost("patients/sync")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> SyncPatientFromEMK([FromBody] SyncPatientFromEMKDto dto)
    {
        try
        {
            var patient = await _emkService.SyncPatientFromEMKAsync(dto.ExternalEMKId);
            
            if (patient == null)
                return NotFound(new { message = "Пациент не найден в ЭМК" });

            return Ok(new
            {
                patient.Id,
                patient.LastName,
                patient.FirstName,
                patient.MiddleName,
                patient.Address,
                patient.AddressLatitude,
                patient.AddressLongitude,
                patient.IsEMKSynced,
                patient.LastSyncedWithEMK
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка синхронизации пациента из ЭМК", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить полные данные пациента из ЭМК
    /// </summary>
    [HttpGet("patients/{externalEMKId}")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> GetPatientData(string externalEMKId)
    {
        try
        {
            var patientData = await _emkService.GetPatientDataFromEMKAsync(externalEMKId);
            
            if (patientData == null)
                return NotFound(new { message = "Пациент не найден в ЭМК" });

            return Ok(patientData);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка получения данных пациента из ЭМК", error = ex.Message });
        }
    }

    /// <summary>
    /// Синхронизировать визит обратно в ЭМК
    /// </summary>
    [HttpPost("visits/{visitId}/sync")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> SyncVisitToEMK(Guid visitId)
    {
        try
        {
            var success = await _emkService.SyncVisitToEMKAsync(visitId);
            
            if (!success)
                return NotFound(new { message = "Визит не найден" });

            return Ok(new { message = "Визит успешно синхронизирован с ЭМК" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка синхронизации визита с ЭМК", error = ex.Message });
        }
    }

    /// <summary>
    /// Синхронизировать отчет о визите в ЭМК
    /// </summary>
    [HttpPost("visit-reports/{reportId}/sync")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> SyncVisitReportToEMK(Guid reportId)
    {
        try
        {
            var success = await _emkService.SyncVisitReportToEMKAsync(reportId);
            
            if (!success)
                return NotFound(new { message = "Отчет не найден" });

            return Ok(new { message = "Отчет успешно синхронизирован с ЭМК" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка синхронизации отчета с ЭМК", error = ex.Message });
        }
    }
}

public class SyncPatientFromEMKDto
{
    public string ExternalEMKId { get; set; } = string.Empty;
}






