using MediatR;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.Commands;

/// <summary>
/// CQRS Command: Создать пациента
/// Разделяет операции чтения и записи для лучшей масштабируемости
/// </summary>
public class CreatePatientCommand : IRequest<PatientDto>
{
    public CreatePatientDto Dto { get; }

    public CreatePatientCommand(CreatePatientDto dto)
    {
        Dto = dto;
    }
}

/// <summary>
/// CQRS Command Handler: Обработчик команды создания пациента
/// </summary>
public class CreatePatientCommandHandler : IRequestHandler<CreatePatientCommand, PatientDto>
{
    private readonly IPatientService _patientService;

    public CreatePatientCommandHandler(IPatientService patientService)
    {
        _patientService = patientService;
    }

    public async Task<PatientDto> Handle(CreatePatientCommand request, CancellationToken cancellationToken)
    {
        return await _patientService.CreateAsync(request.Dto);
    }
}

