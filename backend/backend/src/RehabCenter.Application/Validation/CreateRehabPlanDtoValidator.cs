using FluentValidation;
using RehabCenter.Application.DTOs.Rehab;

namespace RehabCenter.Application.Validation;

/// <summary>
/// Валидатор для CreateRehabPlanDto
/// </summary>
public class CreateRehabPlanDtoValidator : AbstractValidator<CreateRehabPlanDto>
{
    public CreateRehabPlanDtoValidator()
    {
        RuleFor(x => x.RehabilitationCourseId)
            .NotEmpty().WithMessage("ID курса реабилитации обязателен");

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Дата начала плана обязательна");

        RuleFor(x => x.PlannedEndDate)
            .GreaterThan(x => x.StartDate)
            .When(x => x.PlannedEndDate.HasValue)
            .WithMessage("Планируемая дата окончания должна быть позже даты начала");

        RuleFor(x => x.Prognosis)
            .MaximumLength(2000)
            .WithMessage("Прогноз не может превышать 2000 символов");
    }
}



