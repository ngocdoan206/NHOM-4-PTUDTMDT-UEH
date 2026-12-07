using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PawCare.Web.Services;

public class DecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var modelType = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        if (modelType == typeof(decimal))
        {
            return new DecimalModelBinder();
        }

        return null;
    }
}

public class DecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var modelName = bindingContext.ModelName;
        var valueProviderResult = bindingContext.ValueProvider.GetValue(modelName);
        if (valueProviderResult == ValueProviderResult.None)
            return Task.CompletedTask;

        bindingContext.ModelState.SetModelValue(modelName, valueProviderResult);
        var rawValue = valueProviderResult.FirstValue?.Trim();

        if (string.IsNullOrEmpty(rawValue))
            return Task.CompletedTask;

        // Loại bỏ khoảng trắng; nếu chỉ có 1 dấu chấm hoặc 1 dấu phẩy thập phân (ví dụ "6.5" hoặc "6,5"), chuẩn hóa về InvariantCulture
        var normalized = rawValue.Replace(" ", string.Empty);
        int dotCount = normalized.Count(c => c == '.');
        int commaCount = normalized.Count(c => c == ',');

        if (dotCount + commaCount == 1)
        {
            normalized = normalized.Replace(',', '.');
        }
        else if (dotCount > 0 && commaCount > 0)
        {
            // Xử lý trường hợp có cả dấu phân cách hàng nghìn và dấu thập phân (VD: 1.250,50 -> 1250.50)
            int lastDot = normalized.LastIndexOf('.');
            int lastComma = normalized.LastIndexOf(',');
            normalized = lastComma > lastDot
                ? normalized.Replace(".", string.Empty).Replace(',', '.')
                : normalized.Replace(",", string.Empty);
        }

        if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
        {
            bindingContext.Result = ModelBindingResult.Success(parsed);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(modelName, "Giá trị số không hợp lệ (ví dụ hợp lệ: 6.5 hoặc 6,5).");
        }

        return Task.CompletedTask;
    }
}