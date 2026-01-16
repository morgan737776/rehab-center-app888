using FluentValidation;
using RehabCenter.Application.DTOs.Rehab;

namespace RehabCenter.Application.Validation;

/// <summary>
/// Валидатор для CreateSocialRequestDto
/// </summary>
public class CreateSocialRequestDtoValidator : AbstractValidator<CreateSocialRequestDto>
{
    public CreateSocialRequestDtoValidator()
    {
        RuleFor(x => x.PatientId)
            .NotEmpty().WithMessage("ID пациента обязателен");

        RuleFor(x => x.RequestType)
            .IsInEnum()
            .WithMessage("Некорректный тип заявки");

        RuleFor(x => x.Priority)
            .IsInEnum()
            .WithMessage("Некорректный приоритет");

        RuleFor(x => x.Description)
            .MaximumLength(2000)
            .WithMessage("Описание не может превышать 2000 символов");

        RuleFor(x => x.Justification)
            .MaximumLength(2000)
            .WithMessage("Обоснование не может превышать 2000 символов");

        RuleFor(x => x.Notes)
            .MaximumLength(1000)
            .WithMessage("Заметки не могут превышать 1000 символов");
    }
}



