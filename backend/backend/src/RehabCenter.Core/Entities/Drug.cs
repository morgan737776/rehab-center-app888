namespace RehabCenter.Core.Entities;

/// <summary>
/// Справочник лекарственных препаратов
/// </summary>
public class Drug : BaseEntity
{
    public string Name { get; set; } = string.Empty; // Название препарата
    public string? InternationalName { get; set; } // Международное непатентованное название (МНН)
    public string? TradeName { get; set; } // Торговое название
    public string? Manufacturer { get; set; } // Производитель
    public string? ActiveIngredient { get; set; } // Действующее вещество
    public string? DrugClass { get; set; } // Фармакологическая группа
    public string? ATC { get; set; } // Анатомо-терапевтически-химическая классификация (ATC код)
    public string? Description { get; set; } // Описание препарата
    public string? Indications { get; set; } // Показания к применению
    public string? Contraindications { get; set; } // Противопоказания
    public string? SideEffects { get; set; } // Побочные эффекты
    public string? DosageForm { get; set; } // Форма выпуска (таблетки, капсулы, инъекции и т.д.)
    public bool IsPrescriptionRequired { get; set; } // Требуется ли рецепт
    public bool IsActive { get; set; } = true; // Активен ли препарат в справочнике
}





