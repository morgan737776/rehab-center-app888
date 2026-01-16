using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace RehabCenter.API.Binders;

/// <summary>
/// Provider для автоматической регистрации UtcDateTimeModelBinder
/// </summary>
public class UtcDateTimeModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context == null)
            throw new ArgumentNullException(nameof(context));

        if (context.Metadata.ModelType == typeof(DateTime) || 
            context.Metadata.ModelType == typeof(DateTime?))
        {
            return new UtcDateTimeModelBinder();
        }

        return null;
    }
}






