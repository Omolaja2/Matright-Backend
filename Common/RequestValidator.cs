using Matright.Api.Common;

namespace Matright.Api.Common;

public static class RequestValidator
{
    public static string ValidateName(string? name, string field = "name")
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length is < 2 or > 120)
            throw new ApiValidationException(field, "Name must be between 2 and 120 characters.");
        return trimmed;
    }

    public static decimal ValidatePrice(decimal price, string field = "price")
    {
        if (price < 0 || price > 9999999999.99m)
            throw new ApiValidationException(field, "Price must be between 0 and 9,999,999,999.99.");
        if (decimal.Round(price, 2) != price)
            throw new ApiValidationException(field, "Price cannot have more than 2 decimal places.");
        return price;
    }

    public static string? ValidateDescription(string? description, string field = "description")
    {
        var trimmed = description?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;
        if (trimmed.Length > 1000)
            throw new ApiValidationException(field, "Description cannot exceed 1000 characters.");
        return trimmed;
    }
}
