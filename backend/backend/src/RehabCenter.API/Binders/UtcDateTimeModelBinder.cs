using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace RehabCenter.API.Binders;

/// <summary>
/// ModelBinder для автоматического преобразования DateTime из query параметров в UTC
/// </summary>
public class UtcDateTimeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.FieldName);
        
        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.FieldName, valueProviderResult);

        var value = valueProviderResult.FirstValue;

        if (string.IsNullOrEmpty(value))
        {
            return Task.CompletedTask;
        }

        if (DateTime.TryParse(value, out var dateTime))
        {
            // Преобразуем в UTC
            var utcDateTime = dateTime.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
                : dateTime.ToUniversalTime();
            
            bindingContext.Result = ModelBindingResult.Success(utcDateTime);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.FieldName,
                $"Неверный формат даты: {value}");
        }

        return Task.CompletedTask;
    }
}






