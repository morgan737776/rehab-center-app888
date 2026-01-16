using FluentValidation;
using RehabCenter.Application.DTOs.Patients;

namespace RehabCenter.Application.Validation;

public class CreatePatientValidator : AbstractValidator<CreatePatientDto>
{
    public CreatePatientValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Имя обязательно для заполнения")
            .MaximumLength(100).WithMessage("Имя не должно превышать 100 символов");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Фамилия обязательна для заполнения")
            .MaximumLength(100).WithMessage("Фамилия не должна превышать 100 символов");

        RuleFor(x => x.DateOfBirth)
            .NotEmpty().WithMessage("Дата рождения обязательна")
            .LessThan(DateTime.Today).WithMessage("Дата рождения должна быть в прошлом")
            .GreaterThan(DateTime.Today.AddYears(-120)).WithMessage("Некорректная дата рождения");

        RuleFor(x => x.Gender)
            .IsInEnum().WithMessage("Некорректное значение пола");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Телефон обязателен для заполнения")
            .Matches(@"^\+?\d{10,15}$").WithMessage("Некорректный формат телефона");

        RuleFor(x => x.Email)
            .EmailAddress().When(x => !string.IsNullOrEmpty(x.Email))
            .WithMessage("Некорректный формат email");

        RuleFor(x => x.SNILS)
            .Matches(@"^\d{11}$").When(x => !string.IsNullOrEmpty(x.SNILS))
            .WithMessage("СНИЛС должен содержать 11 цифр");
    }
}

public class UpdatePatientValidator : AbstractValidator<PatientDto>
{
    public UpdatePatientValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Имя обязательно для заполнения")
            .MaximumLength(100).WithMessage("Имя не должно превышать 100 символов");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Фамилия обязательна для заполнения")
            .MaximumLength(100).WithMessage("Фамилия не должна превышать 100 символов");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Телефон обязателен для заполнения")
            .Matches(@"^\+?\d{10,15}$").WithMessage("Некорректный формат телефона");

        RuleFor(x => x.Email)
            .EmailAddress().When(x => !string.IsNullOrEmpty(x.Email))
            .WithMessage("Некорректный формат email");
    }
}

public class CreateAppointmentValidator : AbstractValidator<object>
{
    public CreateAppointmentValidator()
    {
        // Пример валидатора для назначений
        // Полная реализация аналогична
    }
}















