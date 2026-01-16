using MediatR;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.Queries;

/// <summary>
/// CQRS Query: Получить пациента по ID
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class GetPatientByIdQuery : IRequest<PatientDto>
{
    public Guid PatientId { get; }

    public GetPatientByIdQuery(Guid patientId)
    {
        PatientId = patientId;
    }
}

/// <summary>
/// CQRS Query Handler: Обработчик запроса получения пациента
/// </summary>
public class GetPatientByIdQueryHandler : IRequestHandler<GetPatientByIdQuery, PatientDto>
{
    private readonly IPatientService _patientService;

    public GetPatientByIdQueryHandler(IPatientService patientService)
    {
        _patientService = patientService;
    }

    public async Task<PatientDto> Handle(GetPatientByIdQuery request, CancellationToken cancellationToken)
    {
        return await _patientService.GetByIdAsync(request.PatientId);
    }
}

