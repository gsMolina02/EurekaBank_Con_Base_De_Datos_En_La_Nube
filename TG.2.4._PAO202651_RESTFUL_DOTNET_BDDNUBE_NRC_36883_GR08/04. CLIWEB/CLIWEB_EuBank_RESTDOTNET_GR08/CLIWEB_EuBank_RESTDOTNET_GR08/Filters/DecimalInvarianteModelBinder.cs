using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CLIWEB_EuBank_RESTDOTNET_GR08.Filters
{
    /// <summary>
    /// Los &lt;input type="number"&gt; envían siempre el punto decimal ("25.50"). Con la cultura es-ES del
    /// servidor el binder por defecto lo leería como 2550. Este binder interpreta los decimales de
    /// formularios y query string con cultura invariante (acepta también la coma: "25,50").
    /// No afecta a los cuerpos JSON ([FromBody]) que usa el panel existente.
    /// </summary>
    public class DecimalInvarianteModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var valor = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (valor == ValueProviderResult.None)
                return Task.CompletedTask;

            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valor);
            string texto = (valor.FirstValue ?? "").Trim();

            if (texto.Length == 0)
            {
                if (Nullable.GetUnderlyingType(bindingContext.ModelType) != null)
                    bindingContext.Result = ModelBindingResult.Success(null);
                return Task.CompletedTask;
            }

            // "25,50" -> "25.50"; no se aceptan separadores de miles.
            if (!texto.Contains('.') && texto.Count(c => c == ',') == 1)
                texto = texto.Replace(',', '.');

            if (decimal.TryParse(texto, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var numero))
            {
                bindingContext.Result = ModelBindingResult.Success(numero);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "El valor numérico no es válido.");
            }
            return Task.CompletedTask;
        }
    }

    public class DecimalInvarianteModelBinderProvider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            var tipo = context.Metadata.ModelType;
            return tipo == typeof(decimal) || tipo == typeof(decimal?) ? new DecimalInvarianteModelBinder() : null;
        }
    }
}
