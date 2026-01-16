using FluentValidation;
using RehabCenter.Application.DTOs.Rehab;

namespace RehabCenter.Application.Validation;

/// <summary>
/// Валидатор для CreateRehabGoalDto
/// </summary>
public class CreateRehabGoalDtoValidator : AbstractValidator<CreateRehabGoalDto>
{
    public CreateRehabGoalDtoValidator()
    {
        RuleFor(x => x.ICFCodeId)
            .NotEmpty().WithMessage("ID кода МКФ обязателен");

        RuleFor(x => x.InitialValue)
            .InclusiveBetween(0, 4)
            .WithMessage("Начальное значение должно быть от 0 до 4");

        RuleFor(x => x.TargetValue)
            .InclusiveBetween(0, 4)
            .WithMessage("Целевое значение должно быть от 0 до 4");

        RuleFor(x => x.TargetValue)
            .GreaterThanOrEqualTo(x => x.InitialValue)
            .WithMessage("Целевое значение должно быть больше или равно начальному значению");

        RuleFor(x => x.Deadline)
            .GreaterThan(DateTime.UtcNow)
            .When(x => x.Deadline.HasValue)
            .WithMessage("Срок достижения цели должен быть в будущем");

        RuleFor(x => x.Description)
            .MaximumLength(1000)
            .WithMessage("Описание цели не может превышать 1000 символов");
    }
}



