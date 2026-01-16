using RehabCenter.Application.DTOs.Patients;

namespace RehabCenter.Application.Services.Interfaces;

public interface IPatientService
{
    Task<PatientDto> GetByIdAsync(Guid id);
    Task<IEnumerable<PatientDto>> GetAllAsync();
    Task<PatientDto> CreateAsync(CreatePatientDto dto);
    Task<PatientDto> UpdateAsync(Guid id, PatientDto dto);
    Task DeleteAsync(Guid id);
}


